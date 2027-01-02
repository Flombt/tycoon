using System;

namespace Vallee
{
    // Ce que la vue dessine d'un visiteur.
    public struct Spot { public P at, face; public string pose; public bool moving; public Place place; public double progress; }

    // La visite d'une famille : guichet, activités, coupe du sapin, filet, boutique, retour : js/core/visitors.js.
    // Le paquet n'a ni « field » (un sapin par place, qui repousse), ni « pack » (mise en filet), ni tree et net.
    public sealed partial class Session
    {
        bool Advance(Visitor v)
        {
            var s = state;
            v.before = v.along;
            switch (v.phase)
            {
                case Phase.marche:
                    v.along += step; v.walked += step;
                    if (v.along >= Walking(v).length) return Arrive(v);
                    break;
                case Phase.file:
                    {
                        if (Over(v)) { QuitLine(v); break; }
                        var line = lines[v.goal];
                        int rank = line.IndexOf(v);
                        double target = rank * PITCH;
                        if (rank > 0) target = Math.Max(target, line[rank - 1].along + PITCH * .92);
                        // Loin de la personne de devant, on presse le pas : personne ne traîne dans une file vide.
                        if (v.along > target) { double next = Math.Max(target, v.along - step * (v.along - target > 2.5 ? 1.5 : 1)); v.walked += v.along - next; v.along = next; }
                        if (rank == 0 && v.along <= .001) Start(v);
                        break;
                    }
                case Phase.retrait:
                    v.along += step; v.walked += step;
                    if (v.along >= queues[v.goal].length) { v.from = site.facilities[v.goal].door; Leave(v); }
                    break;
                case Phase.acces:
                    v.along += step; v.walked += step;
                    if (v.along < Set(v.goal, v.level).access[v.slot].length) break;
                    v.along = 0;
                    v.since = s.tick;
                    if (site.facilities[v.goal].batch) { v.phase = Phase.assis; s.facilities[v.goal].boardAt = s.tick; StartCycle(v.goal); break; }
                    v.phase = Phase.usage;
                    v.until = s.tick + Ticks(Seconds(v.goal, v.level, s.facilities[v.goal].speed));
                    break;
                case Phase.usage: if (s.tick >= v.until) Finish(v); break;
                case Phase.sortie:
                    {
                        var set = Set(v.goal, v.level);
                        if (v.along == 0 && set.delay != null && s.tick - v.until <= set.delay[v.slot]) break;
                        v.along += step; v.walked += step;
                        if (v.along < set.leave[v.slot].length) break;
                        v.from = site.facilities[v.goal].leave;
                        v.slot = -1;
                        Decide(v);
                        break;
                    }
                case Phase.pause:
                    v.along = Math.Min(.9, Math.Min(v.along + step, (v.until - s.tick) * step));
                    if (s.tick >= v.until) { v.along = 0; Decide(v); }
                    break;
                case Phase.trottoir: KerbStep(v); break;
                case Phase.parking: return Cross(v);
                case Phase.navette:
                    {
                        if (v.until != 0) { Farewell(v); return false; }
                        double place = 0;
                        foreach (var o in s.visitors) { if (o == v) break; if (o.phase == Phase.navette) place += .62; }
                        v.along += Js.Clamp(place - v.along, -step, step);
                        break;
                    }
            }
            return true;
        }

        Line Walking(Visitor v) => network.Path(v.from, v.to, v.epoch);
        void Walk(Visitor v, int node) { v.phase = Phase.marche; v.to = node; v.along = v.before = 0; v.since = Tick; }
        void Go(Visitor v, int i) { v.goal = i; reserved[i]++; Walk(v, site.facilities[i].door); }

        bool Arrive(Visitor v)
        {
            var s = state;
            v.from = v.to;
            // Visite finie en chemin : on va au bout de son trajet, on rend sa place, puis on rentre.
            if (!v.leaving && Over(v)) { if (v.goal >= 0) reserved[v.goal]--; Release(v); FarewellTree(v); Leave(v); return true; }
            if (v.goal >= 0)
            {
                v.phase = Phase.file;
                v.along = v.before = queues[v.goal].length;
                v.since = s.tick;
                v.ticket = ++s.ticket;
                lines[v.goal].Add(v);
                return true;
            }
            if (v.goal == WELCOME)
            {
                // Vu depuis l'accueil : une place a pu se libérer en chemin.
                if (Admitted(v)) { v.refused = false; v.goal = gate; reserved[gate]++; return Arrive(v); }
                v.mood = .15;
                Leave(v);
                return true;
            }
            if (v.goal == STROLL) { v.phase = Phase.pause; v.along = 0; v.until = s.tick + Ticks(3 + 4 * Random()); return true; }
            if (v.car >= 0)
            {
                v.phase = Phase.trottoir;
                v.since = s.tick;
                v.along = v.before = kerb.length;
                v.aside = v.side;
                v.ticket = ++s.ticket;
                waiting.Add(v);
                return true;
            }
            if (v.car == EXCURSION) { s.returned++; Farewell(v); return false; }
            v.phase = Phase.navette;
            v.along = 0;
            v.until = 0;
            return true;
        }
        void Farewell(Visitor v)
        {
            if (!v.paid) state.lost++;
            state.rating += (Js.Clamp(v.mood, 0, 1) - state.rating) * .03;
        }

        void Start(Visitor v)
        {
            var s = state;
            int i = v.goal;
            var f = s.facilities[i];
            var spec = site.facilities[i];
            if (f.draining || s.tick < f.readyAt || spec.batch && f.runUntil != 0) return;
            if (spec.batch && f.boardAt != 0 && s.tick - f.boardAt >= 2 * HZ) return;
            var set = Set(i, f.level);
            if (active[i] >= set.lane.Length) return;
            // Personne n'embarque s'il doit encore marcher au moment du départ : il reste en tête pour le tour suivant.
            double earliest = double.PositiveInfinity, latest = double.NegativeInfinity;
            if (spec.batch && active[i] > 0)
            {
                if (f.boardAt != 0) latest = f.boardAt - s.tick;
                foreach (var o in s.visitors)
                {
                    if (o.goal != i || o.phase != Phase.acces) continue;
                    double left = (set.access[o.slot].length - o.along) / step;
                    earliest = Math.Min(earliest, left); latest = Math.Max(latest, left);
                }
            }
            int slot = -1;
            foreach (int k in set.order)
            {
                if ((occupied[i] >> k & 1) != 0 || s.tick < f.lanes[set.lane[k]]) continue;
                if (!double.IsNegativeInfinity(latest))
                {
                    double way = set.access[k].length / step;
                    if (way > latest + 2 * HZ - 1 || way < earliest - 2 * HZ + 1 && f.boardAt == 0) continue;
                }
                slot = k;
                break;
            }
            if (slot < 0) return;
            if (i == gate)
            {
                // Le billet n'est vendu qu'avec une place : l'étape suivante est réservée maintenant, sinon le guichet attend.
                int next = Choose(v);
                if (next < 0) return;
                v.next = next;
                reserved[next]++;
            }
            occupied[i] |= 1u << slot;
            active[i]++;
            reserved[i]--;
            lines[i].RemoveAt(0);
            if (spec.role != "field") f.lanes[set.lane[slot]] = s.tick + Ticks(Headway(i, f.level, f.speed));
            f.readyAt = s.tick + Ticks(.5);
            double waited = (s.tick - v.since) * STEP;
            if (waited > 25) v.mood -= Math.Min(.2, (waited - 25) * .004);
            v.phase = Phase.acces;
            v.slot = slot;
            v.level = f.level;
            v.along = v.before = 0;
            v.fare = Fare(i, f.level, f.fare);
        }

        void Finish(Visitor v)
        {
            var s = state;
            int i = v.goal;
            var f = s.facilities[i];
            var spec = site.facilities[i];
            // La phase change avant l'encaissement : une reprise ne peut pas payer deux fois.
            v.phase = Phase.sortie;
            v.along = v.before = 0;
            occupied[i] &= ~(1u << v.slot);
            active[i]--;
            if (spec.batch)
            {
                // Le tour suivant ne prend pas ce passage avant que son occupant l'ait quitté.
                var set = Set(i, v.level);
                int lane = set.lane[v.slot];
                if (set.delay[v.slot] > 0) f.lanes[lane] = Math.Max(f.lanes[lane], s.tick + set.delay[v.slot] + 1);
            }
            v.done |= 1 << i;
            v.tries = 0;
            switch (spec.role)
            {
                case "entrance": v.paid = true; break;
                case "activity": v.wants--; v.mood += .06 + .012 * spec.appeal + .012 * v.level; break;
                case "field":
                    v.tree = spec.tree + 1;
                    v.mood += .1 + .02 * v.level + .02 * spec.tree;
                    s.trees++;
                    f.lanes[v.slot] = s.tick + Ticks(Headway(i, f.level, f.speed));       // la souche, puis la repousse
                    break;
                case "pack": v.net = true; v.mood += .05; break;
                case "food": v.hunger = 0; v.thirst *= .3; v.mood += .05; if (Random() < .35 && v.car != EXCURSION) v.wants++; break;   // un groupe garde son programme
                case "drink": v.thirst = 0; v.mood += .04; break;
                case "toilet": v.relief = 0; v.mood += .03; break;
                default: v.mood += .04; break;
            }
            v.mood = Js.Clamp(v.mood, 0, 1);
            double paid = Income(v.fare);
            long b = s.tick / BUCKET % BUCKETS;
            s.income[b] += paid;                      // les recettes observées restent hors bonus : ni prix ni absence ne le suivent
            if (BoostLeft > 0) paid *= 2;
            s.coins += paid;
            s.earned += paid;
            f.sales[b]++;
            f.served++;
            s.served++;
            Raise(new News { kind = "vente", index = i, coins = paid, visitor = v.id });
        }

        // ---------------------------------------------------------------- une visite a une fin
        // Elle est fixée à l'arrivée, propre à chaque famille, et suit la taille du parking : un petit se vide aussi vite qu'il se remplit.
        public double Visit { get { var a = site.arrival; return Js.Clamp(ShuttleSpec.stalls * a.visitStall, a.visitMin, a.visitMax); } }
        public double Budget(long id) => Visit * (.85 + id * 37 % 36 * .01);
        public long Deadline(Visitor v) => v.car >= 0 ? carById[v.car].homeAt : v.born + Ticks(Budget(v.id));
        public bool Over(Visitor v) => v.car != EXCURSION && Tick >= Deadline(v);
        // Les dernières minutes sont pour le sapin : plus d'activité, un arbre, son filet, la boutique.
        bool Late(Visitor v) => v.car != EXCURSION && Tick >= Deadline(v) - Ticks(Math.Min(site.arrival.lateSeconds, Visit * .6));
        void Release(Visitor v) { if (v.next >= 0) { reserved[v.next]--; v.next = -1; } }
        // Quitter la file : on la remonte à pied, et sa réservation n'est rendue qu'une fois.
        void QuitLine(Visitor v)
        {
            lines[v.goal].Remove(v);
            reserved[v.goal]--;
            Release(v);
            FarewellTree(v);
            v.phase = Phase.retrait;
            v.since = Tick;
            v.leaving = true;
        }
        static void FarewellTree(Visitor v) { if (v.tree == 0) v.mood = Math.Max(0, v.mood - .2); }

        void Decide(Visitor v)
        {
            var s = state;
            double elapsed = (s.tick - v.since) * STEP;
            v.hunger = Math.Min(1.2, v.hunger + elapsed / 260);
            v.thirst = Math.Min(1.2, v.thirst + elapsed / 190);
            v.relief = Math.Min(1.2, v.relief + elapsed / 300);
            v.epoch = s.zones;
            // La fin de la visite arrête les nouvelles activités, jamais celle qui est commencée.
            if (Over(v)) { Release(v); FarewellTree(v); Leave(v); return; }
            if (Late(v)) v.wants = 0;
            if (!v.paid)
            {
                if (Admitted(v)) { Go(v, gate); return; }
                // Complet : on vient quand même jusqu'à l'accueil, puis on repart.
                v.refused = true;
                v.goal = WELCOME;
                Walk(v, site.facilities[gate].door);
                return;
            }
            if (v.next >= 0) { v.goal = v.next; v.next = -1; Walk(v, site.facilities[v.goal].door); return; }
            int best = Choose(v);
            if (v.relief > .95 || v.hunger > 1.05) v.mood = Math.Max(0, v.mood - .06);
            if (best >= 0) { Go(v, best); return; }
            if (v.tree == 0 && v.tries++ < 3 && pauses.Count > 0) { Wander(v); return; }
            FarewellTree(v);
            Leave(v);
        }
        bool Admitted(Visitor v) => reserved[gate] < QueuePlaces(gate) && Choose(v) >= 0;
        int Expected(int i) => Math.Max(0, reserved[i] + active[i] - Slots(i));

        // D'abord un besoin pressant, sinon l'activité la moins chargée (gens en route compris), sinon un champ de sapins.
        // Le sapin coupé, on ne fait plus que l'emballer et passer à la boutique.
        int Choose(Visitor v)
        {
            var s = state;
            int best = -1, fun = -1, wood = -1;
            double top = -.35, crowd = double.PositiveInfinity, tie = 0, tall = double.NegativeInfinity;
            for (int i = 0; i < s.facilities.Length; i++)
            {
                var f = s.facilities[i];
                if (i == gate || f.level == 0 || reserved[i] >= QueuePlaces(i)) continue;
                var spec = site.facilities[i];
                bool seen = (v.done >> i & 1) != 0;
                string r = spec.role;
                double want;
                if (r == "pack") { if (v.tree == 0 || v.net) continue; want = 2.6; }
                else if (r == "shop") { if (seen || v.tree == 0 && v.wants > 0) continue; want = 1; }
                else if (v.tree != 0) continue;
                else if (r == "field") want = (spec.tree == 0 ? 1.16 : spec.tree == 1 ? 1.2 : 1.7) + Random() * .9;   // le sapin bleu vaut le détour, tout au fond
                else if (r == "activity") { if (v.wants <= 0 || seen) continue; want = 1.1 + .1 * spec.appeal * (1 + .08 * (f.level - 1)) + Random() * .7; }
                else if (r == "food") { if (v.hunger < .45) continue; want = v.hunger * 2.2; }
                else if (r == "drink") { if (v.thirst < .4) continue; want = v.thirst * 2.1; }
                else { if (v.relief < .5) continue; want = v.relief * 2.3; }
                var path = network.Path(v.from, spec.door, v.epoch);
                if (path == null) continue;
                double score = want - path.length / reach - 60 * reserved[i] / Math.Max(1, PerMinute(i)) / 70 + Random() * .55;
                if (r == "field") { if (score > tall) { tall = score; wood = i; } }
                else if (r == "activity") { int people = Expected(i); if (people < crowd || people == crowd && score > tie) { crowd = people; tie = score; fun = i; } }
                else if (score > top) { top = score; best = i; }
            }
            if (fun >= 0 && tie > top) return fun;
            return best >= 0 ? best : wood;
        }

        void Wander(Visitor v)
        {
            int n = pauses.Count, start = (int)Math.Floor(Random() * n);
            for (int k = 0; k < n; k++)
            {
                int node = pauses[(start + k) % n];
                if (node == v.from || network.Path(v.from, node, v.epoch) == null) continue;
                v.goal = STROLL;
                Walk(v, node);
                return;
            }
            Leave(v);
        }
        void Leave(Visitor v)
        {
            var p = site.parking;
            v.leaving = true;
            v.goal = DEPART;
            Walk(v, v.car == EXCURSION ? p.coachNode : v.car >= 0 ? p.node : p.shuttleNode);
        }
        internal Visitor Newcomer(int node, long car)
        {
            var s = state;
            long id = ++s.nextVisitor;
            // L'ordre des tirages est celui du JavaScript : apparence, envies, faim, soif, besoin.
            var v = new Visitor { id = id, car = car, goal = STROLL, slot = -1, from = node, to = node, epoch = s.zones, next = -1, since = s.tick, born = s.tick, phase = Phase.marche, mood = .42, side = Side(id) };
            v.look = (int)Math.Floor(Random() * 1000);
            v.wants = 1 + (int)Math.Floor(Random() * 4);
            v.hunger = Random() * .4;
            v.thirst = Random() * .55;
            v.relief = Random() * .4;
            s.visitors.Add(v);
            return v;
        }

        // ---------------------------------------------------------------- ce que la vue dessine
        static P Compass(double cap) { double a = cap * Math.PI / 180; return new P(Math.Sin(a), 0, Math.Cos(a)); }
        Spot Seated(Visitor v, double t)
        {
            var l = Set(v.goal, v.level).ride[v.slot];
            var p = site.facilities[v.goal].levels[v.level - 1].places[v.slot];
            double d = t >= 1 ? l.length : t * p.laps % 1 * l.length;
            return new Spot { at = l.At(d), face = l.length > .5 ? l.Heading(d) : Compass(p.cap), pose = p.pose, place = p, progress = t };
        }
        public Spot Where(Visitor v)
        {
            switch (v.phase)
            {
                case Phase.marche:
                    {
                        var path = Walking(v);
                        int hall = site.parking.node;
                        // On se rassemble à un arrêt, sauf au passage piéton où chacun garde son côté. La corde plutôt que
                        // la tangente : elle rétrécit dans un virage serré, personne n'est projeté en travers du chemin.
                        double edge = Math.Max(0, Math.Min(1, Math.Min(v.from == hall ? 9 : v.along, v.to == hall ? 9 : path.length - v.along) / 1.4));
                        double a = Math.Min(path.length, v.along + .8), b = Math.Max(0, v.along - .8), k = 1 / Math.Max(.1, a - b), side = v.side * edge;
                        P pa = path.At(a), pb = path.At(b), at = path.At(v.along);
                        return new Spot { at = new P(at.x + (pa.z - pb.z) * k * side, 0, at.z - (pa.x - pb.x) * k * side), face = path.Heading(v.along), pose = "marche", moving = true };
                    }
                case Phase.file:
                    {
                        var q = queues[v.goal];
                        P h = q.Heading(v.along);
                        return new Spot { at = q.At(v.along), face = v.along < .3 ? new P(0, 0, 1) : new P(-h.x, 0, -h.z), pose = "debout", moving = v.along < v.before - .001 };
                    }
                case Phase.retrait:
                    {
                        var q = queues[v.goal];
                        double a = Math.Min(q.length, v.along + .8), b = Math.Max(0, v.along - .8), k = 1 / Math.Max(.1, a - b), side = Js.Clamp(Math.Min((Tick - v.since) * step, q.length - v.along) * .35, 0, .48);
                        P h = q.Heading(v.along), pa = q.At(a), pb = q.At(b), at = q.At(v.along);
                        return new Spot { at = new P(at.x + (pa.z - pb.z) * k * side, 0, at.z - (pa.x - pb.x) * k * side), face = h, pose = "marche", moving = true };
                    }
                case Phase.acces:
                case Phase.sortie:
                    {
                        if (v.phase == Phase.sortie && v.along == 0 && site.facilities[v.goal].batch) return Seated(v, 1);
                        var set = Set(v.goal, v.level);
                        var l = (v.phase == Phase.acces ? set.access : set.leave)[v.slot];
                        return new Spot { at = l.At(v.along), face = l.Heading(v.along), pose = "marche", moving = true };
                    }
                case Phase.assis:
                case Phase.usage: return Seated(v, v.phase == Phase.assis ? 0 : RideProgress(v));
                case Phase.trottoir:
                case Phase.parking: return Crossing(v);
                case Phase.navette: { P n = network.nodes[site.parking.shuttleNode]; return new Spot { at = new P(n.x - v.along, 0, n.z - .5), face = new P(0, 0, -1), pose = "debout" }; }
                default: { double a = v.id * 2.4; P n = network.nodes[v.from]; return new Spot { at = new P(n.x + Math.Cos(a) * v.along, 0, n.z + Math.Sin(a) * v.along), face = Compass(v.id * 71 % 360), pose = "debout" }; }
            }
        }
        public double RideProgress(Visitor v) => v.phase == Phase.usage ? Js.Clamp((Tick - v.since) / (double)Math.Max(1, v.until - v.since), 0, 1) : 0;
        // Un sapin du champ : 0 = souche fraîche, 1 = prêt à couper.
        public double Growth(int i, int lane)
        {
            var f = state.facilities[i];
            long left = (lane < f.lanes.Length ? f.lanes[lane] : 0) - Tick;
            return left <= 0 ? 1 : Js.Clamp(1 - left / (double)Ticks(Headway(i, f.level, f.speed)), 0, 1);
        }
    }
}
