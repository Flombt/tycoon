// Le cœur du jeu : port de js/core/session.js. Tout l'état avance ici à 30 Hz, à l'écran ou non.
// Une voiture suit la chaîne, et un client l'achète au bout. Règles gardées : une place réservée appartient toujours
// à quelqu'un, un bâtiment ne change de niveau qu'une fois vidé, le prix est relu au moment du clic, le hasard vient de la sauvegarde.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Usine
{
    public enum Buy { Level, Speed, Fare, Zone, Parking }
    public enum Happening { Opened, Started, Purchased, Boost, Sale, Goal, Season }

    public struct FactoryEvent { public Happening kind; public int index; public long coins; public P2 at; public Buy upgrade; }

    public sealed class Quote
    {
        public Buy kind; public int index, level; public long cost; public string reason;
        public bool Max => cost < 0;
        public bool Available => reason == null;
    }
    public sealed class BoostQuote { public long price; }
    public struct Preview { public int slots; public double perMinute; public long fare; }
    public struct Placement { public bool ok, moving; public double x, z, dx, dz, at; }

    public sealed class FactorySession
    {
        public const int Hz = 30, Buckets = 12, BucketTicks = 10 * Hz, PARC = Layout.PARC;
        public const int BoostTicks = 30 * 60 * Hz, BoostMinimum = 150, Travel = 6 * Hz;
        const double Shut = .5;                                   // de la montée du client au départ, portière refermée
        const double Room = .7, Hurry = 1.15, Crossing = -27.8;   // écart entre deux personnes ; pas d'un client qui a payé ; fin de la traversée devant le car
        static long Ticks(double s) => (long)Math.Max(1, Js.Round(s * Hz));

        public readonly SiteSpec site;
        public readonly Layout layout;
        public readonly int n, line, shop, batch;            // les stations occupent les premiers index
        public readonly bool unlimited;
        public bool showcase;
        public FactoryState state;
        public event Action<FactoryEvent> Raised;
        BoostQuote offered;

        // Files et réservations : déduites des voitures et des clients, jamais enregistrées.
        public List<Car>[] streams;                          // une file par destination ; la dernière est le parc
        Car[] entered;
        public Car[][] taken, leaving;
        public Client[] desks;
        public Car[] stalls;
        public List<Car> outs;
        public List<Client> queue;
        public long[] spots;
        Car lastAway;

        public FactorySession(SiteSpec site, FactoryState saved, bool unlimited = false)
        {
            this.site = site;
            layout = new Layout(site);
            n = site.facilities.Length;
            line = layout.stations.Length;
            shop = Array.FindIndex(site.facilities, f => f.role == "showroom");
            batch = Array.FindIndex(site.facilities, f => f.role == "batch");
            this.unlimited = unlimited;
            state = saved ?? Fresh();
            Restore();
        }

        // Une usine neuve est prête et vide : ni voiture, ni client. La première tôle arrive en une seconde et demie.
        FactoryState Fresh() => new FactoryState
        {
            site = site.id, coins = site.startingCoins, nextClientAt = Hz / 2,
            facilities = site.facilities.Select(f => new FacilityState { id = f.id, level = f.openLevel, ready = Enumerable.Repeat(f.openLevel > 0 && f.role == "station" ? Ticks(1.5) : 0, 12).ToArray() }).ToArray()
        };

        // Recommencer l'usine : tout repart, sauf les joyaux, le cadeau du jour et ce qui reste du bonus acheté.
        public static FactorySession Restart(SiteSpec site, FactorySession old, bool unlimited = false)
        {
            var g = new FactorySession(site, null, unlimited); Wallet w = old.state.wallet, u = g.state.wallet;
            u.gems = w.gems; u.day = w.day; u.dailyClaim = w.dailyClaim; u.activeToday = w.activeToday;
            g.state.boostThrough = old.BoostLeft > 0 ? g.Tick + old.BoostLeft : 0;
            return g;
        }

        // « Tout au maximum » : l'usine terminée. Jamais enregistrée.
        public static FactorySession Complete(SiteSpec site)
        {
            var g = new FactorySession(site, null, unlimited: true); var s = g.state;
            g.showcase = true;
            s.zones = site.zones.Length; s.parkingLevel = site.parking.levels.Length; s.goal = site.goals.Length; s.hintSeen = true; s.rating = .8;
            for (int i = 0; i < g.n; i++)
            {
                var p = site.facilities[i]; var f = s.facilities[i];
                f.level = p.slots.Length; f.speed = p.speedCosts.Length + 1; f.fare = p.fareCosts.Length + 1;
            }
            for (int i = 300 * Hz; i > 0; i--) g.Step();
            return g;
        }

        void Raise(Happening kind, int index = -1, long coins = 0, P2 at = default, Buy upgrade = Buy.Level)
        {
            Raised?.Invoke(new FactoryEvent { kind = kind, index = index, coins = coins, at = at, upgrade = upgrade });
        }
        public long Tick => state.tick;
        public long Coins => state.coins;
        double Random()
        {
            uint x = state.seed;
            x ^= x << 13; x ^= x >> 17; x ^= x << 5;
            state.seed = x;
            return (x & 0xffffff) / (double)0x1000000;
        }

        // ---------------------------------------------------------------- un pas
        public void Step()
        {
            var s = state;
            s.tick++;
            if (s.tick % BucketTicks == 0)
            {
                int b = Bucket;
                s.income[b] = 0;
                foreach (var f in s.facilities) f.sales[b] = 0;
            }
            if (s.parkingAt != 0 && s.tick >= s.parkingAt) { s.parkingAt = 0; s.parkingLevel++; Raise(Happening.Opened, PARC); }
            ServiceCoach();
            Arrivals();
            for (int i = 0; i < n; i++) Works(i);
            Make();
            MoveCars();
            MoveClients();
            if (s.tick % Hz == 0) Goals();
            if (s.tick % (120 * Hz) == 0) s.wallet.SampleIncome((long)Math.Floor(OrdinaryIncome), MinuteFloor);
        }
        int Bucket => (int)(state.tick / BucketTicks % Buckets);

        void Works(int i)
        {
            var f = state.facilities[i];
            if (f.finishAt != 0 && Tick >= f.finishAt)
            {
                f.draining = true;
                if (Active(i) == 0)
                {
                    f.level++; f.finishAt = 0; f.draining = false; f.boardAt = f.runFrom = f.runUntil = 0;
                    Raise(Happening.Opened, i);
                }
            }
            if (i == batch && f.level > 0) Cycle(i, f);
        }

        // ---------------------------------------------------------------- production
        void Make()
        {
            var s = state; var f = s.facilities[0]; int slots = Slots(0);
            if (f.draining) return;
            for (int k = 0; k < slots; k++)
            {
                if (taken[0][k] != null || f.ready[k] > s.tick || Blocked(0, k)) continue;
                double r = Random();
                var car = new Car { id = ++s.ticket, look = (int)Math.Floor(r * 3), hue = (int)Math.Floor(Random() * 12), phase = CarPhase.Work, slot = k, since = s.tick, until = s.tick + WorkTicks(0), share = new long[line] };
                taken[0][k] = car;
                s.cars.Add(car);
            }
        }
        long WorkTicks(int i) { var f = state.facilities[i]; return Ticks(Seconds(i, f.level, f.speed)); }

        public int NextGoal(int i)
        {
            for (int k = i + 1; k < line; k++) if (state.facilities[k].level > 0) return k;
            return PARC;
        }

        public List<Car> Stream(int goal) => streams[goal == PARC ? line : goal];

        // Une voiture finie ne quitte son poste que si la voie peut l'accueillir sans contact.
        bool Release(Car car, int from)
        {
            int goal = NextGoal(from); var way = layout.Flow(from, car.slot, goal); var q = Stream(goal);
            double pitch = site.pitch; int cap = Capacity(from, goal), same = 0;
            foreach (var o in q)
            {
                if (o.from == from) same++;
                if (Math.Abs(o.d - way.length) < pitch * .985) return false;
            }
            if (same >= cap) return false;
            car.from = from; car.goal = goal; car.d = car.pd = way.length; car.phase = CarPhase.Flow;
            Insert(q, car);
            leaving[from][car.slot] = car;
            return true;
        }
        static void Insert(List<Car> q, Car car)
        {
            int at = q.Count;
            while (at > 0 && q[at - 1].d > car.d) at--;
            q.Insert(at, car);
        }
        int Capacity(int from, int goal) => (int)Math.Floor((layout.Route(from, goal).length + 6) / site.pitch);

        void Finish(Car car, int i)
        {
            var f = state.facilities[i]; long worth = Fare(i, f.level, f.fare);
            car.parts |= 1 << i; car.value += worth; car.share[i] = worth;
            f.served++;
        }

        void MoveCars()
        {
            var s = state; double step = site.carSpeed / Hz, pitch = site.pitch;
            bool gone = false;
            foreach (var c in s.cars)
            {
                c.pd = c.d; c.pa = c.a;
                switch (c.phase)
                {
                    case CarPhase.Work:
                        if (s.tick < c.until) break;
                        if ((c.parts >> c.goal & 1) == 0) Finish(c, c.goal);
                        { int i = c.goal, k = c.slot; if (Release(c, i)) { taken[i][k] = null; s.facilities[i].ready[k] = s.tick + Ticks(1.1); } }
                        break;
                    case CarPhase.Grid:
                        if (!GridAhead(c) && Release(c, batch)) c.a = c.pa = 0;
                        break;
                    case CarPhase.Access:
                        {
                            var way = c.goal == PARC ? layout.ToStall(c.slot) : layout.Access(c.goal, c.slot);
                            c.a += step;
                            if (c.a < way.length) break;
                            c.a = way.length;
                            if (c.goal == PARC) { c.phase = CarPhase.Stock; c.since = s.tick; }
                            else if (c.goal == batch) { c.phase = CarPhase.Seat; c.since = s.tick; s.facilities[c.goal].boardAt = s.tick; }
                            else { c.phase = CarPhase.Work; c.since = s.tick; c.until = s.tick + WorkTicks(c.goal); }
                            break;
                        }
                    case CarPhase.Sold: ToPickup(c); break;
                    case CarPhase.Hand:
                        if (c.until != 0 && s.tick >= c.until && (lastAway == null || lastAway.phase != CarPhase.Away || lastAway.a >= pitch))
                        {
                            c.phase = CarPhase.Away; c.a = c.pa = 0; lastAway = c; outs.RemoveAt(0);
                        }
                        else if (c.until == 0)
                        {
                            // Portière ouverte tant que son client n'est pas monté ; elle se referme, puis la voiture part.
                            var b = ClientById(c.buyer);
                            if (b == null || b.phase == ClientPhase.Board && b.a >= layout.ToDoor(b.spot).length) { c.until = s.tick + Ticks(Shut); if (b != null) b.phase = ClientPhase.Gone; }
                        }
                        break;
                    case CarPhase.Away:
                        c.a += Math.Min(9, 4 + c.a * .16) / Hz;
                        if (c.a >= layout.Away.length) { c.phase = CarPhase.Gone; gone = true; }
                        break;
                }
            }
            if (gone) s.cars.RemoveAll(c => c.phase == CarPhase.Gone);
            for (int g = 1; g <= line; g++) Flow(g == line ? PARC : g, streams[g], step, pitch);
            FlowOut(step, pitch);
        }
        bool GridAhead(Car c) { foreach (var o in state.cars) if (o.phase == CarPhase.Grid && o.slot < c.slot) return true; return false; }

        void Flow(int goal, List<Car> q, double step, double pitch)
        {
            int key = goal == PARC ? line : goal;
            var last = entered[key];
            double limit = last != null && last.phase == CarPhase.Access && last.goal == goal && last.a < pitch ? pitch - last.a : 0;
            foreach (var c in q)
            {
                if (c.d > limit) c.d = Math.Max(limit, c.d - step);
                limit = c.d + pitch;
            }
            if (q.Count == 0) return;
            var head = q[0];
            if (head.d > 1e-6 || limit < 0) return;
            int slot = goal == PARC ? FreeStall() : FreeSlot(goal);
            if (slot < 0) return;
            q.RemoveAt(0);
            head.phase = CarPhase.Access; head.slot = slot; head.a = head.pa = 0; head.d = 0;
            entered[key] = head;
            if (goal == PARC) stalls[slot] = head; else taken[goal][slot] = head;
        }
        int FreeSlot(int i)
        {
            var f = state.facilities[i];
            if (f.level == 0 || f.draining || (i == batch && f.runUntil != 0)) return -1;
            int m = Slots(i);
            for (int k = 0; k < m; k++) if (taken[i][k] == null && !Blocked(i, k)) return k;
            return -1;
        }
        // Le poste reste pris tant que la voiture finie n'a pas quitté l'emplacement. (La piste a deux grilles : rien à attendre.)
        bool Blocked(int i, int k)
        {
            var o = leaving[i][k];
            return i != batch && o != null && o.phase == CarPhase.Flow && o.from == i && layout.Flow(i, k, o.goal).length - o.d < site.pitch;
        }
        public int StallCount => site.parking.levels[state.parkingLevel - 1].stalls;
        int FreeStall()
        {
            for (int k = 0; k < StallCount; k++)
            {
                if (stalls[k] != null) continue;
                bool busy = false;
                foreach (var o in outs) if (o.phase == CarPhase.Out && o.slot == k && layout.FromStall(k).length - o.d < site.pitch) { busy = true; break; }
                if (!busy) return k;
            }
            return -1;
        }

        // Essai groupé : départ à plein, ou deux secondes après la dernière montée.
        void Cycle(int i, FacilityState f)
        {
            if (f.runUntil != 0)
            {
                if (Tick < f.runUntil) return;
                foreach (var c in taken[i]) if (c != null) { Finish(c, i); c.phase = CarPhase.Grid; c.a = 0; }
                Array.Clear(taken[i], 0, taken[i].Length);
                f.runUntil = f.runFrom = f.boardAt = 0;
                return;
            }
            if (f.boardAt == 0) return;
            int seated = 0;
            foreach (var c in taken[i]) if (c != null) { if (c.phase != CarPhase.Seat) return; seated++; }
            if (seated == 0) { f.boardAt = 0; return; }
            if (seated < Slots(i) && !f.draining && Tick - f.boardAt < 2 * Hz) return;
            // La piste doit être dégagée : personne sur la grille d'arrivée ni dans le dernier virage.
            foreach (var c in state.cars)
            {
                if (c.phase == CarPhase.Grid) return;
                if (c.phase == CarPhase.Flow && c.from == i && c.d > layout.Route(i, c.goal).length) return;
            }
            f.runFrom = Tick; f.runUntil = Tick + WorkTicks(i);
            foreach (var c in taken[i]) if (c != null) { c.phase = CarPhase.Lap; c.since = Tick; }
            Raise(Happening.Started, i);
        }

        // ---------------------------------------------------------------- livraison
        // La voiture quitte sa place quand elle est sûre de trouver son client à la remise : elle n'y arrête jamais les suivantes.
        void ToPickup(Car car)
        {
            var way = layout.FromStall(car.slot); var b = ClientById(car.buyer);
            if (b != null && b.phase == ClientPhase.SpotWalk && (layout.ToSpot(b.desk, b.spot).length - b.a + layout.ToDoor(b.spot).length) / (site.walkSpeed * Hurry) > way.length / site.carSpeed) return;
            foreach (var o in outs) if (Math.Abs(o.d - way.length) < site.pitch * .985) return;
            stalls[car.slot] = null;
            car.phase = CarPhase.Out; car.d = car.pd = way.length;
            Insert(outs, car);
        }
        void FlowOut(double step, double pitch)
        {
            double limit = lastAway != null && lastAway.phase == CarPhase.Away ? Math.Max(0, pitch - lastAway.a) : 0;
            foreach (var c in outs)
            {
                if (c.phase == CarPhase.Out)
                {
                    if (c.d > limit) c.d = Math.Max(limit, c.d - step);
                    if (c.d <= 1e-6) { c.phase = CarPhase.Hand; c.d = 0; c.until = 0; }
                }
                limit = c.d + pitch;
            }
        }

        // ---------------------------------------------------------------- clients
        public double Demand
        {
            get
            {
                double appeal = 0;
                for (int i = 0; i < n; i++) if (Level(i) > 0) appeal += site.facilities[i].appeal * (1 + .15 * (Level(i) - 1));
                appeal += .12 * (state.parkingLevel - 1);
                return (1 + site.appealGain * appeal) * (.65 + .5 * state.rating);
            }
        }
        public double ClientsPerMinute => 60 / site.arrivalSeconds * Demand;

        void Arrivals()
        {
            var s = state;
            if (s.tick < s.nextClientAt) return;
            // Des écarts irréguliers, et plus longs quand la file est presque pleine.
            s.nextClientAt = s.tick + Ticks(60 / ClientsPerMinute * (.6 + .8 * Random()) * (queue.Count >= QueuePlaces * .75 ? 1.4 : 1));
            // File pleine : une partie des passants renonce de loin, les autres viennent voir et repartent fâchés.
            if (queue.Count >= QueuePlaces) { if (Random() < .4) Refuse(null); return; }
            Enter(false);
        }
        bool Enter(bool coach)
        {
            var s = state; var way = layout.WalkIn(coach);
            foreach (var o in queue) if (Math.Abs(o.d - way.length) < .78) return false;
            if (coach) foreach (var o in s.clients) if (o.phase == ClientPhase.Home && Ahead(o, 0).x > Crossing) return false;
            var v = new Client { id = ++s.ticket, look = (int)Math.Floor(Random() * 997), phase = ClientPhase.Queue, coach = coach, d = way.length, pd = way.length, since = s.tick };
            v.stay = Ticks(site.patience * (.8 + .4 * Random()) * (coach ? 3 : 1));       // fixé à l'arrivée, propre à chacun
            s.clients.Add(v);
            int at = queue.Count;
            while (at > 0 && queue[at - 1].d > v.d) at--;
            queue.Insert(at, v);
            return true;
        }
        // Complet ou trop long : la personne ne paie pas et repart mécontente.
        void Refuse(Client v)
        {
            var s = state;
            int wait = 0;
            if (v == null) { wait = Pause(layout.WayHome(null), 1, 1 << (int)ClientPhase.Home); v = new Client { id = ++s.ticket, look = (int)Math.Floor(Random() * 997), since = s.tick }; s.clients.Add(v); }
            else { v.from = At(v); queue.Remove(v); }
            v.phase = ClientPhase.Home; v.sad = true; v.a = v.pa = -wait * site.walkSpeed / Hz;
            s.lost++;
            s.rating -= s.rating * .022;
        }

        P2 At(Client v) { var way = layout.WalkIn(v.coach); return way.Point(way.length - v.d); }

        // ---------------------------------------------------------------- croisements à pied
        // Chacun marche à son pas sans jamais s'arrêter : c'est au départ qu'on choisit un moment où le chemin est libre.
        // Une distance négative est une attente : la personne n'est pas encore partie.
        P2 Ahead(Client v, int k)
        {
            double step = site.walkSpeed / Hz;
            switch (v.phase)
            {
                case ClientPhase.DeskWalk: return layout.ToDesk(v.desk).Point(v.a + k * step);
                case ClientPhase.SpotWalk: return layout.ToSpot(v.desk, v.spot).Point(v.a + k * step * Hurry);
                case ClientPhase.Board: return layout.ToDoor(v.spot).Point(v.a + k * step * Hurry);
                default: return layout.WayHome(v.from).Point(v.a + k * step);
            }
        }
        // Personne à moins de Room sur ce chemin, si l'on part dans « wait » pas ?
        bool Clear(Line way, int wait, double pace, int phases)
        {
            double step = site.walkSpeed * pace / Hz; int end = wait + (int)Math.Ceiling(way.length / step);
            foreach (var v in state.clients)
            {
                if ((phases >> (int)v.phase & 1) == 0) continue;
                for (int k = 0; k <= end; k += 2)
                {
                    P2 p = way.Point((k - wait) * step), q = Ahead(v, k); double x = p.x - q.x, z = p.z - q.z;
                    if (x * x + z * z < Room * Room) return false;
                }
            }
            return true;
        }
        // Du car à la file, on coupe le chemin du retour, et une file pleine peut y arrêter quelqu'un : chacun son tour.
        bool Alighting { get { foreach (var v in queue) if (v.coach && At(v).z < -23.3) return true; return false; } }
        int Pause(Line way, double pace, int phases) { int k = 0; while (k < 10 * Hz && !Clear(way, k, pace, phases)) k += 2; return k; }

        Client ClientById(long id) { foreach (var v in state.clients) if (v.id == id) return v; return null; }

        Car BestCar()
        {
            Car best = null;
            for (int k = 0; k < StallCount; k++)
            {
                var c = stalls[k];
                if (c != null && c.phase == CarPhase.Stock && c.buyer == 0 && (best == null || c.value > best.value)) best = c;
            }
            return best;
        }

        void MoveClients()
        {
            var s = state; double step = site.walkSpeed / Hz, limit = 0; var shopState = s.facilities[shop];
            bool gone = false;
            foreach (var v in queue)
            {
                v.pd = v.d;
                if (v.d > limit) v.d = Math.Max(limit, v.d - step);
                limit = v.d + .8;
            }
            if (queue.Count > 0 && queue[0].d <= 1e-6 && !shopState.draining)
            {
                var head = queue[0]; int desk = -1;
                for (int j = 0; j < Slots(shop) && desk < 0; j++) if (desks[j] == null) desk = j;
                var car = desk < 0 ? null : BestCar();        // la voiture est réservée avant l'encaissement
                if (car != null && Clear(layout.ToDesk(desk), 0, 1, 1 << (int)ClientPhase.SpotWalk))
                {
                    queue.RemoveAt(0);
                    car.buyer = head.id; head.car = car.id; head.phase = ClientPhase.DeskWalk; head.desk = desk; head.a = 0;
                    desks[desk] = head;
                }
            }
            if (s.tick % Hz == 0)
                for (int i = 0; i < queue.Count;)
                {
                    var v = queue[i];
                    if (s.tick - v.since > v.stay && !Alighting && Clear(layout.WayHome(At(v)), 0, 1, 1 << (int)ClientPhase.Home)) Refuse(v); else i++;
                }
            foreach (var v in s.clients)
            {
                v.pa = v.a;
                if (v.phase == ClientPhase.DeskWalk)
                {
                    v.a += step;
                    if (v.a >= layout.ToDesk(v.desk).length) { v.phase = ClientPhase.Desk; v.since = s.tick; v.until = s.tick + WorkTicks(shop); }
                }
                else if (v.phase == ClientPhase.Desk) { if (s.tick >= v.until) Sell(v); }
                else if (v.phase == ClientPhase.SpotWalk) { v.a += step * Hurry; if (v.a >= layout.ToSpot(v.desk, v.spot).length) { v.phase = ClientPhase.Wait; v.a = v.pa = 0; } }
                else if (v.phase == ClientPhase.Home) { v.a += step; if (v.a >= layout.WayHome(v.from).length) v.phase = ClientPhase.Gone; }
                if (v.phase == ClientPhase.Gone) { gone = true; FreeSpot(v); }
            }
            Boarding(step * Hurry);
            if (gone) s.clients.RemoveAll(v => v.phase == ClientPhase.Gone);
        }

        void FreeSpot(Client v) { if (v.spot >= 0 && spots[v.spot] == v.id) spots[v.spot] = 0; }
        // Chacun rejoint sa voiture à pied, dans l'ordre où elles se présentent, pour l'atteindre quand elle s'arrête.
        void Boarding(double step)
        {
            double pace = site.walkSpeed * Hurry, before = -1;                    // ce qu'il reste à marcher au client précédent
            foreach (var c in outs)
            {
                var v = ClientById(c.buyer);
                if (v == null || v.phase == ClientPhase.Gone) continue;
                var way = layout.ToDoor(v.spot);
                if (v.phase == ClientPhase.Wait)
                {
                    if (before >= 0 && way.length < before + .8 || way.length / pace < c.d / site.carSpeed || v.spot >= 10 && !Clear(way, 0, Hurry, 1 << (int)ClientPhase.SpotWalk)) return;
                    v.phase = ClientPhase.Board; FreeSpot(v);
                }
                if (v.phase != ClientPhase.Board) return;
                v.a = Math.Max(v.a, Math.Min(Math.Min(way.length, v.a + step), before < 0 ? way.length : way.length - before - .8));
                before = way.length - v.a;
            }
        }

        void Sell(Client v)
        {
            var s = state; var shopState = s.facilities[shop];
            Car car = null;
            foreach (var c in s.cars) if (c.id == v.car) { car = c; break; }
            long margin = Fare(shop, shopState.level, shopState.fare), price = Income(car.value + margin), cash = price * (BoostLeft > 0 ? 2 : 1);
            int b = Bucket;
            s.coins += cash; s.earned += cash; s.served++;
            s.income[b] += cash;
            for (int i = 0; i < car.share.Length; i++) if (car.share[i] != 0) s.facilities[i].sales[b] += Income(car.share[i]);
            shopState.sales[b] += Income(margin); shopState.served++;
            s.rating += (1 - s.rating) * ((car.parts >> 7 & 1) != 0 ? .022 : .014);
            car.phase = CarPhase.Sold;
            desks[v.desk] = null;
            int spot = Array.IndexOf(spots, 0L);
            if (spot < 0) spot = spots.Length - 1;
            spots[spot] = v.id;
            var way = layout.ToSpot(v.desk, spot); int wait = Pause(way, Hurry, 1 << (int)ClientPhase.SpotWalk | 1 << (int)ClientPhase.DeskWalk | 1 << (int)ClientPhase.Board);
            v.spot = spot; v.phase = ClientPhase.SpotWalk; v.a = v.pa = -wait * site.walkSpeed * Hurry / Hz;
            Raise(Happening.Sale, coins: cash, at: layout.Desk(v.desk));
        }

        // ---------------------------------------------------------------- car de 50 clients
        public bool CoachAvailable => state.coachArrival == 0 && state.wallet.queue == 0;
        public double CoachProgress => state.coachArrival == 0 ? 0 : Js.Clamp((state.coachEnd > 0 ? state.coachEnd - state.tick : state.tick + Travel - state.coachArrival) / (double)Travel, 0, 1);
        void ServiceCoach()
        {
            var s = state; var w = s.wallet;
            if (s.coachArrival == 0)
            {
                if (w.queue == 0) return;
                s.coachArrival = s.tick + Travel; s.nextPassenger = s.coachArrival + Hz / 2; s.delivered = Wallet.CoachSize - w.queue;
            }
            if (w.queue > 0)
            {
                if (s.tick < s.nextPassenger || queue.Count >= QueuePlaces || !Enter(true)) return;
                w.queue--; s.delivered++;
                s.nextPassenger = s.tick + Ticks(.9);
            }
            else if (s.coachEnd == 0) s.coachEnd = s.tick + Travel;
            else if (s.tick >= s.coachEnd) s.coachArrival = s.coachEnd = s.nextPassenger = s.delivered = 0;
        }

        // ---------------------------------------------------------------- chiffres
        public int Level(int i) => state.facilities[i].level;
        public int Slots(int i) => Slots(i, Level(i));
        public int Slots(int i, int level) => level == 0 ? 0 : site.facilities[i].slots[level - 1];
        public int Active(int i)
        {
            int k = 0;
            if (i == shop) { foreach (var v in desks) if (v != null) k++; } else foreach (var c in taken[i]) if (c != null) k++;
            return k;
        }
        public int Waiting(int i) => i == shop ? queue.Count : i == 0 ? 0 : streams[i].Count;
        public int QueueCap(int i) => i == shop ? QueuePlaces : i == 0 ? 0 : Capacity(i - 1, i);
        public int QueuePlaces => site.facilities[shop].queue[Level(shop) - 1];
        public int Stock { get { int k = 0; foreach (var c in stalls) if (c != null && c.phase != CarPhase.Access) k++; return k; } }
        public bool Building(int i) => state.facilities[i].finishAt != 0;
        // Jamais 100 % avant l'ouverture : à l'échéance, il faut encore que le bâtiment se vide.
        public double BuildProgress(int i)
        {
            var f = state.facilities[i];
            return f.finishAt != 0 ? Js.Clamp(1 - (f.finishAt - Tick) / (double)Hz / site.facilities[i].work[f.level], 0, .99) : 1;
        }
        public double ParkingProgress => state.parkingAt != 0 ? Js.Clamp(1 - (state.parkingAt - Tick) / (double)Hz / site.parking.levels[state.parkingLevel].work, 0, .99) : 1;
        // Ce que des travaux terminés attendent encore pour ouvrir ; vide tant qu'il reste du temps.
        public string WaitingFor(int i)
        {
            var f = state.facilities[i];
            if (f.finishAt == 0 || Tick < f.finishAt) return "";
            if (i == shop) return "Derniers clients";
            if (i == batch) return "Fin du tour";
            return taken[i].All(c => c == null || c.phase == CarPhase.Work && Tick >= c.until) ? "Voie occupée" : "Dernière voiture";
        }
        public double Seconds(int i, int level, int speed) { var f = site.facilities[i]; return Math.Max(.5, f.seconds * f.pace[Math.Max(0, level - 1)] * (1 - .07 * (speed - 1))); }

        public long Fare(int i, int level, int fare)
        {
            double standard = Js.Round(site.facilities[i].fare * (1 + .3 * (level - 1)));
            return (long)Math.Max(standard + fare - 1, Js.Round(standard * (1 + .15 * (fare - 1))));
        }
        public long Income(long v) => v * (100 + state.season * site.incomePercent) / 100;

        public Preview Look(int i, int level, int speed, int fare)
        {
            var f = site.facilities[i]; int slots = Slots(i, level); double secs = Seconds(i, level, speed), v = site.carSpeed, rate;
            if (f.role == "showroom") rate = 60 * slots / (secs + 4.2);
            else if (f.role == "batch") rate = slots == 0 ? 0 : 60 * slots / (secs + Math.Max(layout.Access(i, 0).length / v, (layout.Access(i, slots - 1).length + slots * site.grid) / v) + .4);
            else
            {
                double way = 0;
                for (int k = 0; k < slots; k++) way += (i == 0 ? 0 : layout.Access(i, k).length) / slots;
                rate = Math.Min(60 * slots / (secs + way / v + (i == 0 ? 1.1 : .3)), 60 * v / site.pitch);
            }
            return new Preview { slots = slots, perMinute = Math.Max(.1, Js.Round(rate * 10) / 10), fare = level != 0 ? Income(Fare(i, level, fare)) : 0 };
        }
        public Preview Now(int i) { var f = state.facilities[i]; return f.level != 0 ? Look(i, f.level, f.speed, f.fare) : default; }

        // La station la plus lente donne le rythme de toute l'usine.
        public int Bottleneck
        {
            get
            {
                int best = -1; double rate = 1e9;
                for (int i = 0; i < n; i++) if (Level(i) > 0) { double r = Now(i).perMinute; if (r < rate) { rate = r; best = i; } }
                return best;
            }
        }
        double Window => Math.Max(1, Math.Min(Tick, (Buckets - 1) * BucketTicks + Tick % BucketTicks)) / (double)(60 * Hz);
        public double IncomePerMinute { get { long k = 0; foreach (long v in state.income) k += v; return k / Window; } }
        public double OrdinaryIncome { get { long k = 0; foreach (var f in state.facilities) foreach (long v in f.sales) k += v; return k / Window; } }
        public long MinuteFloor => (long)Math.Max(1, site.facilities[0].fare * 2);
        public long StandardMinute => state.wallet.QuoteMinute((long)Math.Floor(OrdinaryIncome), MinuteFloor);
        public long CarValue { get { long k = 0; for (int i = 0; i < n; i++) { var f = state.facilities[i]; if (f.level != 0) k += Income(Fare(i, f.level, f.fare)); } return k; } }
        public int OpenCount { get { int k = 0; foreach (var f in state.facilities) if (f.level > 0) k++; return k; } }

        // ---------------------------------------------------------------- achats
        long Seasonal(long cost, int zone) => cost * (100 + state.season * site.pricePercent * zone) / 100;
        string Purse(long cost) => !unlimited && Coins < cost ? "Solde insuffisant" : null;

        public Quote Offer(Buy kind, int i)
        {
            var s = state;
            Quote Make_(int level, long cost, string reason) => new Quote { kind = kind, index = i, level = level, cost = cost, reason = reason };
            if (kind == Buy.Zone)
            {
                if (i >= site.zones.Length) return Make_(s.zones, -1, "Domaine complet");
                if (i != s.zones) return Make_(s.zones, -1, i < s.zones ? "Ouvert" : "Terrain précédent requis");
                var z = site.zones[i]; long price = Seasonal(z.cost, i);
                return Make_(s.zones, price, OpenCount < z.needOpen ? $"Ouvrir {z.needOpen} bâtiments ({OpenCount}/{z.needOpen})" : Purse(price));
            }
            if (kind == Buy.Parking)
            {
                var levels = site.parking.levels;
                if (s.parkingLevel >= levels.Length) return Make_(s.parkingLevel, -1, "Niveau maximum");
                long price = levels[s.parkingLevel].cost;
                return Make_(s.parkingLevel, price, s.parkingAt != 0 ? "Travaux en cours" : Purse(price));
            }
            var f = s.facilities[i]; var p = site.facilities[i];
            int now = kind == Buy.Level ? f.level : kind == Buy.Speed ? f.speed : f.fare;
            var steps = kind == Buy.Speed ? p.speedCosts : p.fareCosts;
            if (kind == Buy.Level ? now >= p.slots.Length : now > steps.Length) return Make_(now, -1, "Niveau maximum");
            long cost = Seasonal(kind == Buy.Level ? p.costs[now] : steps[now - 1], p.zone);
            int before = i > 0 && i < line ? i - 1 : -1;
            string reason = p.zone >= s.zones ? "Terrain à acheter" : before >= 0 && s.facilities[before].level == 0 ? $"Ouvrir {site.facilities[before].label} d'abord"
                : Building(i) ? "Travaux en cours" : f.level == 0 && kind != Buy.Level ? "À construire" : Purse(cost);
            return Make_(now, cost, reason);
        }

        // Le devis est recalculé au clic : deux appuis ne dépensent qu'une fois.
        public bool Purchase(Quote shown)
        {
            if (shown == null || !shown.Available) return false;
            var now = Offer(shown.kind, shown.index); var s = state; int i = shown.index;
            if (!now.Available || now.level != shown.level || now.cost != shown.cost) return false;
            if (!unlimited) s.coins -= now.cost;
            switch (shown.kind)
            {
                case Buy.Level: s.facilities[i].finishAt = s.tick + Ticks(site.facilities[i].work[now.level]); break;
                case Buy.Zone: s.zones++; break;
                case Buy.Parking: s.parkingAt = s.tick + Ticks(site.parking.levels[s.parkingLevel].work); break;
                case Buy.Speed: s.facilities[i].speed++; break;
                case Buy.Fare: s.facilities[i].fare++; break;
            }
            s.hintSeen = true;
            Raise(Happening.Purchased, i, now.cost, upgrade: shown.kind);
            return true;
        }

        public long BoostLeft => Math.Max(0, Math.Min(BoostTicks, state.boostThrough - Tick));
        public BoostQuote QuoteBoost() => offered = new BoostQuote { price = unlimited ? 0 : Math.Max(BoostMinimum, Coins * 35 / 100) };
        public bool CanBoost(BoostQuote q) => q != null && q == offered && BoostLeft == 0 && (unlimited || Coins >= q.price);
        public bool BuyBoost(BoostQuote q)
        {
            if (!CanBoost(q)) return false;
            offered = null; state.coins -= q.price; state.boostThrough = Tick + BoostTicks;
            Raise(Happening.Boost, coins: q.price);
            return true;
        }

        // ---------------------------------------------------------------- objectifs, millésime, absence
        void Goals()
        {
            var s = state;
            if (s.goal >= site.goals.Length) return;
            var g = site.goals[s.goal];
            if (GoalProgress(g) < g.count) return;
            s.goal++;
            s.coins += g.reward;
            Raise(Happening.Goal, s.goal - 1, g.reward);
        }
        public long GoalProgress(Goal g)
        {
            var s = state;
            switch (g.kind)
            {
                case "served": return s.served;
                case "parking": return s.parkingLevel;
                case "stars": return (long)Math.Floor(s.rating * 50 + 1e-9);
                case "level": foreach (var f in s.facilities) if (f.id == g.target) return f.level; throw new InvalidOperationException("Objectif sans bâtiment · " + g.target);
                default: return g.count;
            }
        }
        public bool CanStartSeason { get { if (state.zones < site.zones.Length) return false; foreach (var f in state.facilities) if (f.level < 3) return false; return true; } }
        public bool StartSeason()
        {
            if (showcase || !CanStartSeason) return false;
            var old = state; var next = Fresh(); long boost = BoostLeft;
            old.wallet.NewSeason();
            // Une saison garde les joyaux, l'historique et les clients du car qui ne sont pas encore descendus.
            next.wallet = old.wallet; next.season = old.season + 1; next.name = old.name; next.seed = old.seed; next.lastUtc = old.lastUtc; next.ticket = old.ticket; next.hintSeen = true; next.rating = old.rating;
            long waiting = old.wallet.queue;
            old.wallet.queue = 0;
            state = next;
            Restore();
            state.served = old.served; state.earned = old.earned; state.goal = old.goal; state.boostThrough = boost > 0 ? Tick + boost : 0;   // le bonus reprend où il en était
            state.wallet.queue = waiting;
            offered = null;
            Raise(Happening.Season, state.season);
            return true;
        }

        public void MarkTime(long utc) => state.lastUtc = Math.Max(state.lastUtc, utc);
        public long CreditAbsence(long utc)
        {
            var s = state; long credit = 0;
            if (s.lastUtc > 0 && utc > s.lastUtc && s.tick >= 60 * Hz)
            {
                long secs = (long)Math.Min(site.offlineLimitSeconds, utc - s.lastUtc);
                credit = (long)Math.Floor(OrdinaryIncome / 60 * secs * site.offlineRate);
                s.coins += credit;
                s.wallet.RememberReturn(credit, secs);
            }
            MarkTime(utc);
            return credit;
        }

        // ---------------------------------------------------------------- reprise
        // Les files et les réservations se déduisent des voitures et des clients : rien n'est enregistré en double.
        void Restore()
        {
            var s = state;
            static void Need(bool ok, string what) { if (!ok) throw new FormatException("Sauvegarde incompatible · " + what); }
            static bool Finite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
            Need(s != null && s.schema == 1 && s.site == site.id, "jeu ou version");
            // Une partie enregistrée a son propre portefeuille : la session ne garde aucun lien avec l'objet reçu.
            s.wallet = s.wallet.Copy();
            s.wallet.Validate();
            Need(s.coins >= 0 && s.coins <= Wallet.Max && s.tick >= 0 && s.seed > 0 && s.rating >= 0 && s.rating <= 1, "compteurs");
            Need(s.zones >= 1 && s.zones <= site.zones.Length && s.parkingLevel >= 1 && s.parkingLevel <= site.parking.levels.Length, "domaine");
            Need(s.facilities != null && s.facilities.Length == n && s.income.Length == Buckets, "contenu");
            for (int i = 0; i < n; i++)
            {
                var f = s.facilities[i]; var p = site.facilities[i];
                Need(f.id == p.id && f.level >= 0 && f.level <= p.slots.Length && f.speed >= 1 && f.speed <= p.speedCosts.Length + 1 && f.fare >= 1 && f.fare <= p.fareCosts.Length + 1, "bâtiment " + p.id);
                Need(f.finishAt == 0 || f.level < p.slots.Length, "travaux " + p.id);
                Need(f.sales.Length == Buckets && f.ready.Length == 12, "ventes " + p.id);
            }
            streams = new List<Car>[line + 1]; entered = new Car[line + 1];      // ordre fixe : une reprise rejoue exactement la même partie
            for (int i = 0; i <= line; i++) streams[i] = new List<Car>();
            taken = new Car[line][]; leaving = new Car[line][];
            for (int i = 0; i < line; i++) { int most = site.facilities[i].slots.Last(); taken[i] = new Car[most]; leaving[i] = new Car[most]; }
            desks = new Client[site.facilities[shop].slots.Last()];
            stalls = new Car[site.parking.levels.Last().stalls];
            outs = new List<Car>(); queue = new List<Client>(); spots = new long[20]; lastAway = null;
            void Put<T>(T[] list, int k, T v) where T : class { Need(k >= 0 && k < list.Length && list[k] == null, "place réservée"); list[k] = v; }
            foreach (var c in s.cars)
            {
                Need(Finite(c.d) && Finite(c.a) && c.value >= 0 && c.share.Length == line && (c.goal == PARC || (c.goal >= 0 && c.goal < line)), "voiture");
                c.pd = c.d; c.pa = c.a;
                switch (c.phase)
                {
                    case CarPhase.Flow:
                        Stream(c.goal).Add(c);
                        var o = leaving[c.from][c.slot];
                        if (o == null || layout.Flow(c.from, c.slot, c.goal).length - c.d < layout.Flow(o.from, o.slot, o.goal).length - o.d) leaving[c.from][c.slot] = c;
                        break;
                    case CarPhase.Access: case CarPhase.Work: case CarPhase.Seat: case CarPhase.Lap:
                        Put(c.goal == PARC ? stalls : taken[c.goal], c.slot, c);
                        int key = c.goal == PARC ? line : c.goal;
                        if (c.phase == CarPhase.Access && (entered[key] == null || c.a < entered[key].a)) entered[key] = c;
                        break;
                    case CarPhase.Stock: case CarPhase.Sold: Put(stalls, c.slot, c); break;
                    case CarPhase.Out: case CarPhase.Hand: outs.Add(c); break;
                    case CarPhase.Away: if (lastAway == null || c.a < lastAway.a) lastAway = c; break;
                    default: Need(c.phase == CarPhase.Grid, "étape"); break;
                }
            }
            for (int i = 0; i <= line; i++) streams[i] = streams[i].OrderBy(c => c.d).ToList();      // tri stable, comme celui du web
            outs = outs.OrderBy(c => c.phase == CarPhase.Hand ? 0 : 1).ThenBy(c => c.d).ToList();
            foreach (var v in s.clients)
            {
                v.pd = v.d; v.pa = v.a;
                if (v.phase == ClientPhase.Queue) queue.Add(v);
                else if (v.phase == ClientPhase.DeskWalk || v.phase == ClientPhase.Desk) { Put(desks, v.desk, v); Need(s.cars.Any(c => c.id == v.car && c.buyer == v.id), "voiture promise"); }
                else if (v.phase == ClientPhase.SpotWalk || v.phase == ClientPhase.Wait) spots[v.spot] = v.id;
                if (v.phase == ClientPhase.Wait) v.a = v.pa = 0;                                 // d'avant le 1er janvier : la marche du comptoir y restait comptée
                if (v.stay < 0) v.stay = Ticks(site.patience * (v.coach ? 3 : 1));
            }
            queue = queue.OrderBy(v => v.d).ToList();
        }
        public string Serialize() => state.Write();

        // ---------------------------------------------------------------- où se trouve qui (lu par le dessin)
        public Placement PlaceCar(Car c, double t)
        {
            var L = layout; Line l; double at;
            double Mix(double p, double v) => p + (v - p) * t;
            switch (c.phase)
            {
                case CarPhase.Work: { var f = site.facilities[c.goal]; return new Placement { ok = true, x = f.x, z = f.z + c.slot * site.bay, dx = f.dir }; }
                case CarPhase.Flow: l = L.Flow(c.from, c.slot, c.goal); at = l.length - Mix(c.pd, c.d); break;
                case CarPhase.Access: l = c.goal == PARC ? L.ToStall(c.slot) : L.Access(c.goal, c.slot); at = Mix(c.pa, c.a); break;
                case CarPhase.Stock: case CarPhase.Sold: l = L.ToStall(c.slot); at = l.length; break;
                case CarPhase.Out: l = L.FromStall(c.slot); at = l.length - Mix(c.pd, c.d); break;
                case CarPhase.Hand: l = L.FromStall(c.slot); at = l.length; break;
                case CarPhase.Away: l = L.Away; at = Mix(c.pa, c.a); break;
                case CarPhase.Seat: case CarPhase.Lap: case CarPhase.Grid:
                    {
                        var f = state.facilities[batch]; var loop = L.loop; double p = L.Seat(c.slot);
                        if (c.phase == CarPhase.Grid) p += L.shift;
                        else if (c.phase == CarPhase.Lap)
                        {
                            double q = Js.Clamp((Tick - 1 + t - f.runFrom) / (f.runUntil - f.runFrom), 0, 1);
                            double e = q < .18 ? q * q / .36 : q > .82 ? .82 - (1 - q) * (1 - q) / .36 : q - .09;   // accélération, vitesse, freinage
                            p += (L.shift + loop.length) * e / .82;
                        }
                        p %= loop.length;
                        P2 h = loop.Point(p), a = loop.Point((p - .6 + loop.length) % loop.length), b = loop.Point((p + .6) % loop.length);
                        double m = Js.Hypot(b.x - a.x, b.z - a.z);
                        if (m == 0) m = 1;
                        return new Placement { ok = true, x = h.x, z = h.z, dx = (b.x - a.x) / m, dz = (b.z - a.z) / m };
                    }
                default: return default;
            }
            P2 o = l.Point(at), d = l.Dir(at);
            return new Placement { ok = true, x = o.x, z = o.z, dx = d.x, dz = d.z };
        }
        public Placement PlaceClient(Client v, double t)
        {
            var L = layout; Line l; double at; bool moving = true;
            double Mix(double p, double x) => p + (x - p) * t;
            switch (v.phase)
            {
                case ClientPhase.Queue: l = L.WalkIn(v.coach); at = l.length - Mix(v.pd, v.d); moving = v.pd - v.d > 1e-4; break;
                case ClientPhase.DeskWalk: l = L.ToDesk(v.desk); at = Mix(v.pa, v.a); break;
                case ClientPhase.Desk: { var p = L.Desk(v.desk); return new Placement { ok = true, x = p.x, z = p.z, dz = 1 }; }
                case ClientPhase.SpotWalk:
                    if (v.a <= 0) goto case ClientPhase.Desk;
                    l = L.ToSpot(v.desk, v.spot); at = Math.Max(0, Mix(v.pa, v.a)); break;
                case ClientPhase.Board:
                    l = L.ToDoor(v.spot); at = Mix(v.pa, v.a); moving = v.a - v.pa > 1e-4;
                    if (!moving && at >= l.length - .01) { var p = l.Point(at); return new Placement { ok = true, x = p.x, z = p.z, dz = -1 }; }
                    break;
                case ClientPhase.Wait: { var p = L.Spot(v.spot); return new Placement { ok = true, x = p.x, z = p.z, dz = -1 }; }
                case ClientPhase.Home: if (v.a < 0) return default; l = L.WayHome(v.from); at = Math.Max(0, Mix(v.pa, v.a)); break;
                default: return default;
            }
            P2 o = l.Point(at), d = l.Dir(at, .3);
            return new Placement { ok = true, x = o.x, z = o.z, dx = d.x, dz = d.z, moving = moving, at = at };
        }
    }
}
