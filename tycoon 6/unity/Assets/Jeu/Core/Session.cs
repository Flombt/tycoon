// Port de js/core/session.js : dans cette usine, ce sont les cuvettes qui circulent.
// Tout avance ici à 30 pas par seconde, écran allumé ou non.
//  - une pièce sur le tapis n'est jamais bloquée par une autre ; un atelier plein est contourné, avec une issue définie ;
//  - une place réservée appartient toujours à une pièce vivante ;
//  - la simulation décide, l'image suit : Where() donne la position, le rendu n'en invente aucune.
using System;
using System.Collections.Generic;

namespace Trone
{
    public struct Where { public double x, z, y, grow; public bool hidden; }
    public struct Porteur { public double x, z, dx, dz; public bool busy, loaded; }
    public sealed class Port { public double entree, sortie; }

    public sealed partial class Session
    {
        public const int HZ = 30, BUCKETS = 12, BUCKET = 10 * HZ, SCHEMA = 1;
        public const double STEP = 1.0 / HZ;
        const int LOAD = 21, UNLOAD = 18, STAGGER = 6, STORE = 24, PLACES = 12, PORTEURS = 5;
        const double GAP = 1.32;
        static readonly double[] CoinStock = { 3, 9 };

        public readonly SiteSpec site;
        public bool unlimited, showcase;
        public readonly Frame[] frames;
        public readonly int gate, source;
        public readonly Port[][] ports;
        public State state;
        public List<Item> belt, stock;
        public Item[] held;
        public List<Item>[] lines, outs;
        public Item[][] slotsOf;
        int bucket;
        readonly List<Action<string, Signal>> listeners = new List<Action<string, Signal>>();
        readonly HashSet<int> used = new HashSet<int>();

        public Session(SiteSpec site, State saved = null, bool unlimited = false)
        {
            this.site = site; this.unlimited = unlimited;
            frames = Array.ConvertAll(site.facilities, Frame.Of);
            gate = Array.FindIndex(site.facilities, f => f.role == "gate");
            source = Array.FindIndex(site.facilities, f => f.role == "source");
            // Entrée et sortie de chaque atelier, mesurées sur chaque version du tapis.
            ports = new Port[Geo.Belts.Length][];
            for (int e = 0; e < ports.Length; e++)
            {
                ports[e] = new Port[site.facilities.Length];
                for (int i = 0; i < site.facilities.Length; i++)
                {
                    var f = site.facilities[i]; if (f.zone > e || f.role == "gate") continue;
                    Pt a = frames[i].World(-Geo.SpurU, 0), b = frames[i].World(Geo.SpurU, 0);
                    ports[e][i] = new Port { entree = f.role == "source" ? -1 : Geo.Belts[e].Near(a.x, a.z), sortie = Geo.Belts[e].Near(b.x, b.z) };
                }
            }
            state = saved ?? Fresh(site);
            Restore();
            if (saved == null) Warm();
        }

        public static State Fresh(SiteSpec site) => new State
        {
            schema = SCHEMA, site = site.id, coins = site.startingCoins, zones = 1, parking = 1,
            nextVanAt = (int)(Math.Max(1, site.trafic.ouverture) * HZ), nextItem = 1, nextVan = 1, ticket = 1, seed = 2463534242, rating = 0.45, name = site.title,
            income = new double[BUCKETS], wallet = Wallet.Fresh(), items = new List<Item>(), vans = new List<Van>(), carriers = new List<Carrier>(),
            facilities = Array.ConvertAll(site.facilities, f => new FacilityState { id = f.id, level = f.openLevel, speed = 1, fare = 1, sales = new double[BUCKETS], miss = new double[BUCKETS] }),
        };

        void Warm()      // réservé au calcul du barème : une vraie partie ouvre vide (warmSeconds vaut 0)
        {
            if (site.warmSeconds == 0) return;
            for (int k = (int)(site.warmSeconds * HZ); k > 0; k--) Step();
            var s = state;
            s.coins = site.startingCoins; s.earned = 0; s.served = s.goal = 0; Array.Clear(s.income, 0, BUCKETS);
            foreach (var f in s.facilities) { f.served = 0; Array.Clear(f.sales, 0, BUCKETS); Array.Clear(f.miss, 0, BUCKETS); }
        }

        // « Tout au maximum » : l'usine terminée, à regarder. Jamais enregistrée.
        public static Session Complete(SiteSpec site)
        {
            var s = Fresh(site);
            s.zones = site.zones.Length; s.parking = site.parking.levels.Length; s.goal = site.goals.Length; s.hintSeen = true;
            for (int i = 0; i < s.facilities.Length; i++) { var f = s.facilities[i]; f.level = site.facilities[i].levels.Length; f.speed = f.fare = 5; }
            var full = new Session(site, s, true) { showcase = true };
            for (int k = 200 * HZ; k > 0; k--) full.Step();
            return full;
        }

        public int Tick => state.tick;
        public double Coins => state.coins;
        public void On(Action<string, Signal> fn) { if (!listeners.Contains(fn)) listeners.Add(fn); }      // reliée deux fois, entendue une seule
        public void Taire() => listeners.Clear();
        void Raise(string kind, Signal data = null) { for (int k = 0; k < listeners.Count; k++) listeners[k](kind, data ?? new Signal()); }
        double Random()
        {
            uint x = state.seed;
            x ^= x << 13; x ^= x >> 17; x ^= x << 5;
            state.seed = x;
            return (x & 0xffffff) / (double)0x1000000;
        }
        public static int Ticks(double s) => (int)Math.Max(1, Js.Round(s * HZ));

        // ------------------------------------------------------------------ un pas de simulation
        public void Step()
        {
            var s = state;
            s.tick++;
            if (s.tick % BUCKET == 0)
            {
                int b = s.tick / BUCKET % BUCKETS;
                s.income[b] = 0;
                foreach (var f in s.facilities) { f.sales[b] = 0; f.miss[b] = 0; }
            }
            bucket = s.tick / BUCKET % BUCKETS;
            Works();
            MoveBelt();
            for (int i = 0; i < s.facilities.Length; i++) if (s.facilities[i].level > 0 && i != gate) Serve(i);
            Carry();
            Traffic();
            Goals();
            if (s.tick % (120 * HZ) == 0) Wallet.SampleIncome(s.wallet, Js.Round(IncomePerMinute), MinuteFloor);
        }

        void Works()
        {
            var s = state;
            for (int i = 0; i < s.facilities.Length; i++)
            {
                var f = s.facilities[i];
                if (f.finishAt == 0 || s.tick < f.finishAt) continue;
                f.finishAt = 0; f.level++;
                Raise("opened", new Signal { index = i, first = f.level == 1 });
            }
            if (s.parkingAt != 0 && s.tick >= s.parkingAt) { s.parkingAt = 0; s.parking++; Raise("opened", new Signal { parking = true }); }
        }

        void MoveBelt()
        {
            var s = state; int now = s.zones - 1; double v = site.beltSpeed * STEP;
            for (int n = belt.Count - 1; n >= 0; n--)
            {
                var it = belt[n];
                it.along += v;
                if (it.side > 0) it.side = Math.Max(0, it.side - v);
                // Le tapis s'est allongé : la pièce garde son ancien tracé jusqu'au raccord, sans saut.
                while (it.epoch < now)
                {
                    var j = Geo.Joints[it.epoch];
                    if (it.along <= j.before) it.epoch++;
                    else if (it.along >= j.after) { it.along += j.shift; it.epoch++; } else break;
                }
                if (it.along >= Geo.Belts[it.epoch].length) { belt.RemoveAt(n); Shelve(it); continue; }
                var ps = ports[it.epoch];
                for (int i = 0; i < ps.Length; i++)
                {
                    var p = ps[i]; var f = s.facilities[i];
                    if (p == null || f.level == 0 || p.entree < 0 || !(p.entree <= it.along && p.entree > it.along - v - 1e-9) || (it.mask & 1 << i) != 0 || it.seen == i) continue;
                    it.seen = i;
                    if (lines[i].Count < QueuePlaces(i))
                    {
                        belt.RemoveAt(n);
                        it.Phase = Phase.Line; it.at = i; it.along = 0; it.side = 0; it.ticket = s.ticket++;
                        lines[i].Add(it);
                    }
                    else { it.missed++; it.frown = s.tick; f.miss[bucket]++; }
                    break;
                }
            }
        }

        void Serve(int i)
        {
            var s = state; var f = s.facilities[i]; var spec = site.facilities[i]; var slots = slotsOf[i]; var line = lines[i]; var o = outs[i];
            double v = site.beltSpeed * STEP; int limit = Slots(i); bool batch = spec.batch;
            for (int k = 0; k < line.Count; k++) line[k].along = Math.Min(line[k].along + v, Geo.SpurFar - k * Geo.SpurPitch);
            for (int k = 0; k < o.Count; k++) if (o[k].Phase == Phase.Out) o[k].along = Math.Max(o[k].along - v, Geo.SpurNear + k * Geo.SpurPitch);

            // La sortie s'insère entre deux pièces du tapis, jamais dessus.
            var head = o.Count > 0 ? o[0] : null;
            if (head != null && head.Phase == Phase.Out && head.along <= Geo.SpurNear + 1e-6)
            {
                int e = s.zones - 1; double at = ports[e][i].sortie;
                bool clear = true;
                foreach (var it in belt) if (it.epoch == e && Math.Abs(it.along - at) < GAP) { clear = false; break; }
                if (clear) { o.RemoveAt(0); head.Phase = Phase.Belt; head.epoch = e; head.along = at; head.side = Geo.SpurNear; head.at = -1; belt.Add(head); }
            }

            int seated = 0, loading = 0;
            for (int k = 0; k < slots.Length; k++)
            {
                var it = slots[k];
                if (it == null) continue;
                if (it.Phase == Phase.Load && s.tick >= it.until)
                {
                    if (batch) { it.Phase = Phase.Seated; f.boardAt = s.tick; }
                    else { it.Phase = Phase.Work; it.since = s.tick; it.until = s.tick + Ticks(Seconds(i, f.level, f.speed)); }
                }
                if (it.Phase == Phase.Load) loading++;
                if (it.Phase == Phase.Seated) seated++;
                if (it.Phase == Phase.Work && !batch && s.tick >= it.until) Finish(it, i);
                if (it.Phase == Phase.Done && s.tick >= f.outAt && o.Count < 7)
                {
                    f.outAt = s.tick + STAGGER; slots[k] = null;
                    it.Phase = Phase.Unload; it.since = s.tick; it.until = s.tick + UNLOAD; it.ticket = s.ticket++; it.from = k;
                    o.Add(it);
                }
            }
            foreach (var it in o) if (it.Phase == Phase.Unload && s.tick >= it.until) { it.Phase = Phase.Out; it.along = Geo.SpurFar; }

            if (batch)      // départ : complet, ou deux secondes après le dernier embarquement
            {
                if (f.runUntil != 0 && s.tick >= f.runUntil) { f.runUntil = 0; f.draining = true; foreach (var it in slots) if (it != null) Finish(it, i); }
                if (f.draining && !Array.Exists(slots, it => it != null && it.Phase == Phase.Done)) f.draining = false;   // la place vidée se remplit aussitôt
                if (f.runUntil == 0 && !f.draining && seated > 0 && loading == 0 && (seated >= limit || s.tick - f.boardAt >= 2 * HZ))
                {
                    f.runUntil = s.tick + Ticks(Seconds(i, f.level, f.speed));
                    foreach (var it in slots) if (it != null) { it.Phase = Phase.Work; it.since = s.tick; it.until = f.runUntil; }
                    Raise("cycle", new Signal { index = i });
                }
                if (f.runUntil != 0) return;
            }
            if (i == source)
            {
                if (stock.Count >= QueuePlaces(gate) || s.tick < site.trafic.ouverture * HZ) return;       // entrepôt plein, ou usine qui ouvre : les presses attendent
                for (int k = 0; k < limit; k++) if (slots[k] == null)
                {
                    var it = new Item { id = s.nextItem++, look = (int)Math.Floor(Random() * 1000), seen = -1, phase = (int)Phase.Work, at = i, slot = k, from = k,
                        frown = -9999, carrier = -1, since = s.tick, until = s.tick + Ticks(Seconds(i, f.level, f.speed)) };
                    s.items.Add(it); slots[k] = it;
                }
                return;
            }
            var first = line.Count > 0 ? line[0] : null;
            if (first != null && first.along >= Geo.SpurFar - 0.02) for (int k = 0; k < limit; k++) if (slots[k] == null)
            {
                line.RemoveAt(0); slots[k] = first;
                first.Phase = Phase.Load; first.slot = k; first.since = s.tick; first.until = s.tick + LOAD;
                break;
            }
        }

        void Finish(Item it, int i)
        {
            var f = state.facilities[i];
            it.Phase = Phase.Done; it.mask |= 1 << i; it.value += Fare(i, f.level, f.fare);
            f.served++; f.sales[bucket]++;
        }

        void Shelve(Item it)
        {
            used.Clear(); foreach (var o in stock) used.Add(o.slot);
            int k = 0; while (used.Contains(k)) k++;
            var s = state;
            it.Phase = Phase.Stock; it.slot = k; it.at = gate; it.since = s.tick; it.until = s.tick + STORE; it.ticket = s.ticket++;
            stock.Add(it);
        }

        void Carry()
        {
            var s = state; int g = gate, n = Slots(g); var f = s.facilities[g];
            while (s.carriers.Count < n) s.carriers.Add(new Carrier());
            for (int k = 0; k < s.carriers.Count; k++)
            {
                var c = s.carriers[k];
                if (c.item != 0 && s.tick >= c.dropAt)
                {
                    var it = held[k]; Van v = null; foreach (var o in s.vans) if (o.id == c.van) { v = o; break; }
                    Sell(it, v);
                    v.got++; v.coming--;
                    held[k] = null; c.item = 0;
                    if (v.got >= v.load) { v.Phase = VanPhase.Ready; v.since = s.tick; }
                }
                if (c.until > s.tick || c.item != 0 || k >= n) continue;
                Van van = null;
                foreach (var o in s.vans) if (o.Phase == VanPhase.Dock && o.got + o.coming < o.load && !(Echu(o) && o.got + o.coming > 0) && (van == null || Rang(o) < Rang(van) || Rang(o) == Rang(van) && o.id < van.id)) van = o;
                int p = van != null ? stock.FindIndex(o => s.tick >= o.until) : -1;
                if (p < 0) continue;
                var prise = stock[p]; stock.RemoveAt(p);
                var spot = Geo.StockSpot(prise.slot); int time = Ticks(Seconds(g, f.level, f.speed));
                c.item = prise.id; c.van = van.id; c.since = s.tick; c.dropAt = s.tick + (int)Math.Max(1, Js.Round(time * 0.6)); c.until = s.tick + time;
                c.x = spot.x; c.z = spot.z; c.to = BayX(van);
                prise.Phase = Phase.Carry; prise.carrier = k; held[k] = prise; van.coming++;
            }
        }

        void Sell(Item it, Van van)
        {
            var s = state; int g = gate; var f = s.facilities[g];
            double brut = Income(it.value + Fare(g, f.level, f.fare)), paid = brut * (BoostLeft > 0 ? 2 : 1) * (van.kind != 0 ? 2 : 1);
            s.coins += paid; s.earned += paid; s.served++; van.paid += paid;
            s.income[bucket] += brut;                       // les bonus ne gonflent jamais le revenu de référence
            f.served++; f.sales[bucket]++;
            int done = 0; for (int m = it.mask; m != 0; m &= m - 1) done++;
            s.rating += ((double)done / (done + it.missed) - s.rating) * 0.03;
            s.items.Remove(it);
            Raise("sale", new Signal { coins = paid, van = van });
        }

        public double BayX(Van van) => Yard.Bays[van.bay];

        // Chaque camion sait dès son arrivée combien de temps il reste à quai. L'heure venue, il ne réserve plus rien, attend ce qui est en chemin et part.
        // Il ne repart jamais vide : s'il n'a rien reçu, la prochaine pièce est pour lui. La commande du festival, payée d'avance, attend d'être complète.
        public bool Echu(Van v) => v.stay > 0 && v.Phase == VanPhase.Dock && state.tick >= v.since + v.stay;
        int Rang(Van v) => Echu(v) && v.got == 0 ? 0 : v.since + (v.stay != 0 ? v.stay : (int)Js.Round(site.trafic.sejourMin * HZ));

        void Traffic()
        {
            var s = state; var L = Dock(); var T = site.trafic;
            foreach (var v in s.vans) if (Echu(v) && v.coming == 0 && (v.got > 0 || s.items.Count == 0)) { v.Phase = VanPhase.Ready; v.since = s.tick; }
            bool docking = s.vans.Exists(v => v.Phase == VanPhase.Road || v.Phase == VanPhase.Wait);
            if (!docking && s.tick >= s.nextVanAt)
            {
                int bay = 0;
                while (bay < L.bays && s.vans.Exists(v => v.bay == bay)) bay++;
                if (bay < L.bays)
                {
                    bool group = s.wallet.queue > 0;
                    if (group) s.wallet.queue = 0;
                    s.vans.Add(new Van { id = s.nextVan++, kind = group ? 1 : 0, bay = bay, look = (int)Math.Floor(Random() * 1000), load = group ? Wallet.GroupSize : L.load, along = s.nextVan == 2 ? T.avance : 0, since = s.tick,
                        stay = group || T.sejourMax == 0 ? 0 : Ticks(T.sejourMin + (T.sejourMax - T.sejourMin) * Random()) });
                    int libres = L.bays - s.vans.Count; double hasard = T.ecart > 0 ? 1 - T.ecart + 2 * T.ecart * Random() : 1;
                    s.nextVanAt = s.tick + Ticks(L.gap / (0.8 + 0.4 * s.rating) * hasard * (L.bays > 2 && libres < 2 ? T.plein : T.vide));
                }
            }
            // Une seule manœuvre à la fois dans la cour, et les départs passent avant les arrivées.
            bool busy = s.vans.Exists(v => v.Phase == VanPhase.Enter || v.Phase == VanPhase.Back || v.Phase == VanPhase.Leave && !v.clear);
            if (!busy)
            {
                Van depart = null, next = null;
                foreach (var v in s.vans)
                {
                    if (v.Phase == VanPhase.Ready && (depart == null || v.since < depart.since)) depart = v;
                    if (v.Phase == VanPhase.Wait && next == null) next = v;
                }
                if (depart != null) { depart.Phase = VanPhase.Leave; depart.along = 0; Raise("departure", new Signal { van = depart }); }
                else if (next != null) { next.Phase = VanPhase.Enter; next.along = 0; }
            }
            for (int n = s.vans.Count - 1; n >= 0; n--)
            {
                var v = s.vans[n]; var w = Yard.Paths(BayX(v));
                if (v.Phase == VanPhase.Road) Go(v, w.road, 11, VanPhase.Wait);
                else if (v.Phase == VanPhase.Enter) Go(v, w.enter, 6, VanPhase.Back);
                else if (v.Phase == VanPhase.Back) Go(v, w.back, 3.4, VanPhase.Dock);
                else if (v.Phase == VanPhase.Leave)
                {
                    v.along += Math.Min(9, 3 + v.along * 0.25) * STEP;
                    if (v.along > 9.5) v.clear = true;
                    if (v.along >= w.leave.length) s.vans.RemoveAt(n);
                }
            }
        }
        void Go(Van v, Line line, double speed, VanPhase then) { v.along += speed * STEP; if (v.along >= line.length) { v.along = 0; v.Phase = then; v.since = state.tick; } }

        void Goals()
        {
            var s = state; var g = GoalNow;
            if (g == null || GoalProgress(g) < g.count) return;
            s.goal++; s.coins += g.reward;
            Raise("goal", new Signal { goal = g });
        }
        public Goal GoalNow => state.goal < site.goals.Length ? site.goals[state.goal] : null;
        public double GoalProgress(Goal g)
        {
            var s = state;
            switch (g.kind)
            {
                case "served": return s.served;
                case "zone": return s.zones;
                case "parking": return s.parking;
                case "stars": return Math.Floor(10 + s.rating * 40);
                case "open": return OpenCount;
                default: return s.facilities[Index(g.target)].level;
            }
        }
        public int Index(string id) => Array.FindIndex(site.facilities, f => f.id == id);

        // ------------------------------------------------------------------ positions
        public Pt Place(int i, int k)
        {
            if (site.facilities[i].hidden) return frames[i].World(0, 4.6);
            var g = Geo.Grid[k % 6];
            return frames[i].World(g[0], g[1]);
        }
        static Where Hop(Pt a, Pt b, double y0, double y1, double h, double t) =>
            new Where { x = Js.Lerp(a.x, b.x, t), z = Js.Lerp(a.z, b.z, t), y = Js.Lerp(y0, y1, t) + Math.Sin(Math.PI * t) * h, grow = 1 };
        static Where Flat(Pt p, double y) => new Where { x = p.x, z = p.z, y = y, grow = 1 };

        public Where Where(Item it)
        {
            var s = state; double t = it.until > it.since ? Js.Clamp((double)(s.tick - it.since) / (it.until - it.since), 0, 1) : 1;
            const double H = 0.55; Frame fr = it.at >= 0 ? frames[it.at] : null; bool hidden = it.at >= 0 && site.facilities[it.at].hidden;
            Where q;
            switch (it.Phase)
            {
                case Phase.Belt: { var p = Geo.Belts[it.epoch].At(it.along); return new Where { x = p.x - p.dz * it.side, z = p.z + p.dx * it.side, y = H, grow = 1 }; }
                case Phase.Line: return Flat(fr.World(-Geo.SpurU, it.along), H);
                case Phase.Load: q = Hop(fr.World(-Geo.SpurU, Geo.SpurFar), Place(it.at, it.slot), H, 0.75, 1.5, t); if (hidden) q.grow = 1 - 0.5 * t * t; return q;
                case Phase.Seated: case Phase.Work: case Phase.Done:
                    q = Flat(Place(it.at, it.slot), 0.75); q.hidden = hidden; if (it.at == source) q.grow = it.Phase == Phase.Work ? 0.12 + 0.88 * t : 1; return q;
                case Phase.Unload: q = Hop(Place(it.at, it.from), fr.World(Geo.SpurU, Geo.SpurFar), 0.75, H, 1.5, t); if (hidden) q.grow = 0.5 + 0.5 * t; return q;
                case Phase.Out: return Flat(fr.World(Geo.SpurU, it.along), H);
                case Phase.Stock: { var b = Geo.StockSpot(it.slot); return Hop(new Pt(CoinStock[0], CoinStock[1]), new Pt(b.x, b.z), H, 0.3 + b.y, 1.2 + b.y, t); }
                default: { var c = Carrier(it.carrier); return new Where { x = c.x, z = c.z, y = 1.15, grow = 1 }; }
            }
        }
        public Porteur Carrier(int k)      // le manutentionnaire : prend, marche jusqu'à la porte, revient
        {
            var s = state; var c = k < s.carriers.Count ? s.carriers[k] : null; double hx = 4.2 + k * 1.9, hz = 0.2;
            if (c == null || s.tick >= c.until) return new Porteur { x = hx, z = hz, dx = 0, dz = -1 };
            double lane = -0.75 + k * 0.34; double[] P(double a, double b) => new[] { a, b };
            var line = new Line(c.item != 0 ? new[] { P(c.x, c.z), P(c.x, lane), P(c.to, lane), P(c.to, -1.9) } : new[] { P(c.to, -1.9), P(c.to, lane), P(hx, lane), P(hx, hz) });
            double t = c.item != 0 ? (double)(s.tick - c.since) / (c.dropAt - c.since) : (double)(s.tick - c.dropAt) / (c.until - c.dropAt);
            var q = line.At(line.length * Js.Clamp(t, 0, 1));
            return new Porteur { x = q.x, z = q.z, dx = q.dx, dz = q.dz, busy = true, loaded = c.item != 0 };
        }
        public Pose VanPose(Van v)
        {
            var w = Yard.Paths(BayX(v)); Pose q; double back = 1;
            if (v.Phase == VanPhase.Road) q = w.road.At(v.along); else if (v.Phase == VanPhase.Wait) q = w.enter.At(0); else if (v.Phase == VanPhase.Enter) q = w.enter.At(v.along);
            else if (v.Phase == VanPhase.Back) { q = w.back.At(v.along); back = -1; } else if (v.Phase == VanPhase.Leave) q = w.leave.At(v.along); else { q = w.back.At(1e9); back = -1; }
            q.dx *= back; q.dz *= back; return q;
        }

        // ------------------------------------------------------------------ absences, saisons, reprise
        public double CreditAbsence(double utc)
        {
            var s = state;
            double credit = 0;
            if (s.lastUtc > 0 && utc > s.lastUtc && s.tick >= 60 * HZ)
            {
                double seconds = Math.Min(site.offlineLimitSeconds, utc - s.lastUtc);
                credit = Math.Floor(IncomePerMinute / 60 * seconds * site.offlineRate);
                s.coins += credit;
                Wallet.RememberReturn(s.wallet, credit, seconds);
            }
            s.lastUtc = Math.Max(s.lastUtc, utc);
            return credit;
        }
        public bool CanStartSeason => !showcase && state.zones >= site.zones.Length && Array.TrueForAll(state.facilities, f => f.level >= 3);
        public bool StartSeason()
        {
            if (!CanStartSeason) return false;
            int reste = BoostLeft; State s = state, n = Fresh(site);
            n.wallet = s.wallet; n.season = s.season + 1; n.name = s.name; n.hintSeen = true; n.reducedMotion = s.reducedMotion; n.lastUtc = s.lastUtc; n.seed = s.seed; n.rating = s.rating;
            n.wallet.baseCash = n.wallet.absenceSeconds = n.wallet.typicalMinute = 0;
            Wallet.Dismiss(n.wallet);
            state = n;
            Restore();
            Rouvrir(reste, s.seed, s.rating);
            Raise("season");
            return true;
        }
        // L'usine rouvre, sans bruit. Le temps payé des gains doublés ne s'use pas pendant ce réglage.
        void Rouvrir(int reste, uint seed, double rating)
        {
            var l = listeners.ToArray(); listeners.Clear(); Warm(); listeners.AddRange(l);
            state.seed = seed; state.rating = rating; state.boostThrough = reste > 0 ? Tick + reste : 0;
        }
        // « Réinitialiser » : tout repart, sauf ce qui n'appartient pas à l'usine.
        public static Session Recommencer(Session vieille)
        {
            var s = vieille.state; var w = s.wallet; var n = new Session(vieille.site, null, vieille.unlimited); var f = Wallet.Fresh();
            f.gems = w.gems; f.day = w.day; f.dailyClaim = w.dailyClaim; f.activeToday = w.activeToday; f.quiet = w.quiet; n.state.wallet = f;
            n.state.name = s.name; n.state.lastUtc = s.lastUtc; if (vieille.BoostLeft > 0) n.state.boostThrough = n.Tick + vieille.BoostLeft;
            return n;
        }

        static void Need(bool ok, string what) { if (!ok) throw new IncompatibleException(what); }
        static bool Count(double n) => Wallet.Entier(n);

        void Restore()      // ce qui se déduit des pièces est recalculé, jamais cru sur parole
        {
            var s = state; int n = site.facilities.Length;
            Need(s != null && s.schema == SCHEMA && s.site == site.id, "jeu ou version");
            Need(Count(s.tick) && Count(s.coins) && Count(s.earned) && Count(s.served) && Count(s.season) && Count(s.goal) && Count(s.nextItem) && Count(s.nextVan) && Count(s.ticket) &&
                Count(s.boostThrough) && Count(s.lastUtc) && Count(s.parkingAt) && s.seed > 0, "compteurs");
            Need(s.zones >= 1 && s.zones <= site.zones.Length && s.parking >= 1 && s.parking <= site.parking.levels.Length && s.rating >= 0 && s.rating <= 1, "domaine");
            Need(s.items != null && s.vans != null && s.carriers != null && s.carriers.Count <= PORTEURS && s.income != null && s.income.Length == BUCKETS && s.facilities != null && s.facilities.Length == n, "contenu");
            Wallet.Validate(s.wallet);
            for (int i = 0; i < n; i++)
            {
                var f = s.facilities[i]; int max = site.facilities[i].levels.Length;
                Need(f.id == site.facilities[i].id && f.level >= 0 && f.level <= max && f.speed >= 1 && f.speed <= 5 && f.fare >= 1 && f.fare <= 5 && (f.finishAt == 0 || f.level < max) &&
                    f.sales != null && f.sales.Length == BUCKETS && f.miss != null && f.miss.Length == BUCKETS, "atelier " + site.facilities[i].id);
            }
            belt = new List<Item>(); stock = new List<Item>(); held = new Item[PORTEURS];
            lines = new List<Item>[n]; outs = new List<Item>[n]; slotsOf = new Item[n][];
            for (int i = 0; i < n; i++) { lines[i] = new List<Item>(); outs[i] = new List<Item>(); slotsOf[i] = new Item[PLACES]; }
            bucket = s.tick / BUCKET % BUCKETS;
            var byId = new HashSet<int>(); var vans = new Dictionary<int, Van>();
            foreach (var v in s.vans)
            {
                vans[v.id] = v;
                Need(v.bay >= 0 && v.bay < site.parking.levels[s.parking - 1].bays && v.phase >= 0 && v.phase <= 6 && v.got + v.coming <= v.load, "camion"); v.coming = 0; if (v.stay < 0) v.stay = v.kind != 0 ? 0 : (int)Js.Round(site.trafic.sejourMin * HZ);
            }
            foreach (var it in s.items)
            {
                Need(it.phase >= 0 && it.phase <= 9 && !double.IsNaN(it.along) && !double.IsInfinity(it.along) && it.value >= 0 && byId.Add(it.id), "cuvette");
                if (it.Phase == Phase.Belt) { Need(it.epoch >= 0 && it.epoch < s.zones, "tapis"); belt.Add(it); continue; }
                if (it.Phase == Phase.Stock) { stock.Add(it); continue; }
                if (it.Phase == Phase.Carry)
                {
                    var c = it.carrier >= 0 && it.carrier < s.carriers.Count ? s.carriers[it.carrier] : null;
                    Need(c != null && c.item == it.id && vans.ContainsKey(c.van), "manutention");
                    held[it.carrier] = it; vans[c.van].coming++; continue;
                }
                Need(it.at >= 0 && it.at < n && s.facilities[it.at].level > 0, "atelier de la pièce");
                if (it.Phase == Phase.Line) lines[it.at].Add(it);
                else if (it.Phase == Phase.Unload || it.Phase == Phase.Out) outs[it.at].Add(it);
                else { Need(it.slot >= 0 && it.slot < Slots(it.at) && slotsOf[it.at][it.slot] == null, "place réservée"); slotsOf[it.at][it.slot] = it; }
            }
            Comparison<Item> ordre = (a, b) => a.ticket.CompareTo(b.ticket);      // un ticket ne sert qu'une fois : pas d'égalité à départager
            stock.Sort(ordre); foreach (var l in lines) l.Sort(ordre); foreach (var l in outs) l.Sort(ordre);
            for (int k = 0; k < s.carriers.Count; k++) Need(s.carriers[k].item == 0 || held[k] != null, "manutentionnaire");
        }
    }
}
