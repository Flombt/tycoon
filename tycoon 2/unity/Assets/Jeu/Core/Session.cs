using System;
using System.Collections.Generic;
using System.Linq;

namespace Vallee
{
    // Les noms sont ceux de la sauvegarde web : une partie se lit des deux côtés.
    public enum Phase { marche, file, retrait, acces, assis, usage, sortie, pause, trottoir, parking, navette }
    public enum CarPhase { arrive, garee, part }

    public sealed class Visitor
    {
        public long id, until, since, born, ticket;
        public int look, goal, slot, level, from, to, epoch, wants, tries, next, done, tree;
        public long car;
        public double fare, along, aside, walked, hunger, thirst, relief, mood;
        public bool net, paid, leaving, refused;
        public Phase phase;
        // jamais enregistrés
        public double side, before;
        public object seen;   // ce que la vue retient de lui : View/World.cs
    }
    public sealed class Car
    {
        public long id, since, until, nextDrop, homeAt;   // homeAt : fin de la visite, -1 dans une partie d'avant les visites bornées
        public int stall, look, group, toDrop, away, trees, wants, kind = -1;
        public bool net;
        public CarPhase phase;
        public double door = -1;      // portière entrouverte : jamais enregistré, View/World.cs
    }
    public sealed class Works
    {
        public string id;
        public int level, speed = 1, fare = 1;
        public double served;
        public long finishAt, readyAt, boardAt, runUntil;
        public long[] lanes = new long[0];
        public double[] sales = new double[Session.BUCKETS];
        public bool draining;
    }
    public sealed class State
    {
        public int schema;
        public string site, name = "";
        public long tick, ticket, nextVisitor, nextCar, parkingAt, shuttleAt, nextCarAt, boostThrough, coachArrival, coachEnd, nextPassenger;
        public double coins, earned, lastUtc, served, trees, lost, full, rating = .45;
        public int season, zones = 1, goal, parkingLevel = 1, shuttleLevel = 1, hint, delivered, returned;
        public uint seed = 2463534242;
        public bool opening = true, busSkips = true, dated;      // dated : partie d'avant les visites bornées, jamais enregistré
        public long openedAt, carAt, busTurn, nextBusArrival = Session.BUS_GAP;
        public double turnover;
        public int busLoad;
        public double[] income = new double[Session.BUCKETS];
        public Wallet wallet = new Wallet();
        public List<Visitor> visitors = new List<Visitor>();
        public List<Car> cars = new List<Car>();
        public Works[] facilities;
    }
    // Ce qui vient de se passer, pour l'écran et les sons.
    public sealed class News { public string kind, upgrade; public int index, level; public double coins, gems; public long visitor; }

    // Tout l'état du jeu avance ici à 30 Hz, affiché ou non : js/core/session.js.
    // Règles du kit : une marche n'est jamais bloquée par un autre marcheur, une place réservée appartient toujours à
    // un visiteur vivant, un bâtiment ne change de niveau qu'après le départ de son dernier usager.
    public sealed partial class Session
    {
        public const int HZ = 30, BUCKETS = 12, BUCKET = 10 * HZ, DEPART = -1, STROLL = -2, WELCOME = -3, EXCURSION = -2, TRAVEL = 6 * HZ;
        public const int BUS_GAP = 180 * HZ;                      // la navette dépose au plus une fois toutes les trois minutes
        public const double STEP = 1.0 / HZ, PITCH = .72;
        public static long Ticks(double s) => Math.Max(1, (long)Js.Round(s * HZ));

        // Les places d'un bâtiment à un niveau.
        public sealed class Rides
        {
            public Line[] access, ride, leave;
            public int[] lane, order;
            public int lanes;
            public double walk;
            public long[] delay;                    // manèges seulement : attente de chacun avant de sortir
        }

        public readonly Site site;
        public readonly Network network;
        public State state;
        public readonly Line[] queues;
        public readonly List<Visitor>[] lines;
        public readonly int[] reserved, active;
        public readonly uint[] occupied;
        public readonly int gate;
        public readonly List<Visitor> waiting = new List<Visitor>();
        public int openings;
        public bool unlimited, showcase, closed;                   // closed : entrées fermées, plus personne n'arrive, chacun finit sa visite
        public double reach = 55;
        public bool[] walked;
        public List<int> pauses = new List<int>();
        readonly double step;
        readonly Dictionary<int, Rides> rides = new Dictionary<int, Rides>();
        readonly (int key, double value)[] rates;
        readonly List<Action<News>> listeners = new List<Action<News>>();
        Dictionary<long, Car> carById = new Dictionary<long, Car>();
        public int[] firsts;   // l’entrée de chaque terrain

        public Session(Site site, State saved = null)
        {
            this.site = site;
            network = new Network(site);
            step = site.walkSpeed / HZ;
            int n = site.facilities.Count;
            state = saved ?? Fresh(site);
            queues = site.facilities.Select(f => new Line(f.queue.Concat(new[] { network.nodes[f.door] }).ToArray())).ToArray();
            lines = site.facilities.Select(_ => new List<Visitor>()).ToArray();
            reserved = new int[n];
            active = new int[n];
            occupied = new uint[n];
            rates = new (int, double)[n];
            gate = site.facilities.FindIndex(f => f.role == "entrance");
            // Ce qui paraît loin dépend de la taille du parc : le dernier quartier ne doit pas rester vide.
            foreach (var f in site.facilities)
            {
                var way = network.Path(site.facilities[gate].leave, f.door, site.zones.Length);
                if (way != null) reach = Math.Max(reach, way.length * .5);
            }
            Pave();
            Restore();
            Survey();
        }

        public static State Fresh(Site site) => new State
        {
            schema = site.schema, site = site.id, coins = site.startingCoins, 
            facilities = site.facilities.Select(f => new Works { id = f.id, level = f.openLevel }).ToArray()
        };

        // ---------------------------------------------------------------- écrire, relire
        public string Write()
        {
            var s = state;
            var w = new Js.Writer().Open();
            w.Put("schema", s.schema).Put("site", s.site).Put("tick", s.tick).Put("coins", s.coins).Put("earned", s.earned).Put("lastUtc", s.lastUtc).Put("ticket", s.ticket)
                .Put("nextVisitor", s.nextVisitor).Put("nextCar", s.nextCar).Put("served", s.served).Put("trees", s.trees).Put("lost", s.lost).Put("full", s.full).Put("season", s.season)
                .Put("zones", s.zones).Put("goal", s.goal).Put("parkingLevel", s.parkingLevel).Put("shuttleLevel", s.shuttleLevel).Put("parkingAt", s.parkingAt).Put("shuttleAt", s.shuttleAt)
                .Put("nextCarAt", s.nextCarAt).Put("boostThrough", s.boostThrough).Put("seed", s.seed).Put("rating", s.rating).Put("hint", s.hint).Put("name", s.name)
                .Put("coachArrival", s.coachArrival).Put("coachEnd", s.coachEnd).Put("nextPassenger", s.nextPassenger).Put("delivered", s.delivered).Put("returned", s.returned)
                .Put("opening", s.opening).Put("openedAt", s.openedAt).Put("carAt", s.carAt).Put("turnover", s.turnover).Put("busTurn", s.busTurn).Put("busLoad", s.busLoad).Put("busSkips", s.busSkips)
                .Put("nextBusArrival", s.nextBusArrival).Put("income", s.income);
            s.wallet.Write(w);
            w.Open("visitors", '[');
            foreach (var v in s.visitors)
                w.Open().Put("id", v.id).Put("look", v.look).Put("car", v.car).Put("goal", v.goal).Put("slot", v.slot).Put("level", v.level).Put("from", v.from).Put("to", v.to).Put("epoch", v.epoch)
                    .Put("fare", v.fare).Put("wants", v.wants).Put("tries", v.tries).Put("next", v.next).Put("done", v.done).Put("until", v.until).Put("since", v.since).Put("born", v.born).Put("ticket", v.ticket)
                    .Put("phase", v.phase.ToString()).Put("along", v.along).Put("aside", v.aside).Put("walked", v.walked).Put("hunger", v.hunger).Put("thirst", v.thirst).Put("relief", v.relief)
                    .Put("mood", v.mood).Put("tree", v.tree).Put("net", v.net).Put("paid", v.paid).Put("leaving", v.leaving).Put("refused", v.refused).Close();
            w.Close(']').Open("cars", '[');
            foreach (var c in s.cars)
            {
                w.Open().Put("id", c.id).Put("stall", c.stall).Put("look", c.look).Put("group", c.group).Put("toDrop", c.toDrop).Put("away", c.away).Put("trees", c.trees)
                    .Put("phase", c.phase.ToString()).Put("since", c.since).Put("until", c.until).Put("nextDrop", c.nextDrop).Put("wants", c.wants).Put("homeAt", c.homeAt);
                if (c.kind >= 0) w.Put("kind", c.kind).Put("net", c.net);
                w.Close();
            }
            w.Close(']').Open("facilities", '[');
            foreach (var f in s.facilities)
                w.Open().Put("id", f.id).Put("level", f.level).Put("speed", f.speed).Put("fare", f.fare).Put("served", f.served).Put("finishAt", f.finishAt).Put("readyAt", f.readyAt)
                    .Put("boardAt", f.boardAt).Put("runUntil", f.runUntil).Put("lanes", f.lanes).Put("sales", f.sales).Put("draining", f.draining).Close();
            return w.Close(']').Close().ToString();
        }
        public static Session Read(Site site, string text)
        {
            var n = Js.Parse(text);
            if (n.Num("schema") != site.schema || n.Str("site") != site.id) throw new FormatException("Sauvegarde incompatible · jeu ou version");
            var s = new State
            {
                schema = n.Int("schema"), site = n.Str("site"), tick = n.Long("tick"), coins = n.Num("coins"), earned = n.Num("earned"), lastUtc = n.Num("lastUtc"), ticket = n.Long("ticket"),
                nextVisitor = n.Long("nextVisitor"), nextCar = n.Long("nextCar"), served = n.Num("served"), trees = n.Num("trees"), lost = n.Num("lost"), full = n.Num("full"), season = n.Int("season"),
                zones = n.Int("zones"), goal = n.Int("goal"), parkingLevel = n.Int("parkingLevel"), shuttleLevel = n.Int("shuttleLevel"), parkingAt = n.Long("parkingAt"), shuttleAt = n.Long("shuttleAt"),
                nextCarAt = n.Long("nextCarAt"), boostThrough = n.Long("boostThrough"), seed = (uint)n.Long("seed"), rating = n.Num("rating"), hint = n.Int("hint"), name = n.Str("name"),
                coachArrival = n.Long("coachArrival"), coachEnd = n.Long("coachEnd"), nextPassenger = n.Long("nextPassenger"), delivered = n.Int("delivered"), returned = n.Int("returned"),
                dated = !n.Has("opening"),
                income = n.Nums("income").ToArray(), wallet = Wallet.Read(n.Obj("wallet")),
                visitors = n.List("visitors").Select(v => new Visitor
                {
                    id = v.Long("id"), look = v.Int("look"), car = v.Long("car"), goal = v.Int("goal"), slot = v.Int("slot"), level = v.Int("level"), from = v.Int("from"), to = v.Int("to"), epoch = v.Int("epoch"),
                    fare = v.Num("fare"), wants = v.Int("wants"), tries = v.Int("tries"), next = v.Int("next"), done = v.Int("done"), until = v.Long("until"), since = v.Long("since"), ticket = v.Long("ticket"),
                    born = v.Has("born") ? v.Long("born") : n.Long("tick"),             // partie d'avant les visites bornées : leur temps commence maintenant
                    phase = Named<Phase>(v.Str("phase")), along = v.Num("along"), aside = v.Num("aside"), walked = v.Num("walked"), hunger = v.Num("hunger"), thirst = v.Num("thirst"), relief = v.Num("relief"),
                    mood = v.Num("mood"), tree = v.Int("tree"), net = v.Bool("net"), paid = v.Bool("paid"), leaving = v.Bool("leaving"), refused = v.Bool("refused")
                }).ToList(),
                cars = n.List("cars").Select(c => new Car
                {
                    id = c.Long("id"), stall = c.Int("stall"), look = c.Int("look"), group = c.Int("group"), toDrop = c.Int("toDrop"), away = c.Int("away"), trees = c.Int("trees"),
                    phase = Named<CarPhase>(c.Str("phase")), since = c.Long("since"), until = c.Long("until"), nextDrop = c.Long("nextDrop"),
                    wants = c.Has("homeAt") ? c.Int("wants") : 0, homeAt = c.Has("homeAt") ? c.Long("homeAt") : -1,
                    kind = c.Has("kind") ? c.Int("kind") : -1, net = c.Has("net") && c.Bool("net")
                }).ToList(),
                facilities = n.List("facilities").Select(f => new Works
                {
                    id = f.Str("id"), level = f.Int("level"), speed = f.Int("speed"), fare = f.Int("fare"), served = f.Num("served"), finishAt = f.Long("finishAt"), readyAt = f.Long("readyAt"),
                    boardAt = f.Long("boardAt"), runUntil = f.Long("runUntil"), lanes = f.Longs("lanes").ToArray(), sales = f.Nums("sales").ToArray(), draining = f.Bool("draining")
                }).ToArray()
            };
            if (!s.dated)
            {
                s.opening = n.Bool("opening"); s.openedAt = n.Long("openedAt"); s.carAt = n.Long("carAt"); s.turnover = n.Num("turnover");
                s.busTurn = n.Long("busTurn"); s.busLoad = n.Int("busLoad"); s.busSkips = n.Bool("busSkips"); s.nextBusArrival = n.Long("nextBusArrival");
            }
            return new Session(site, s);
        }
        static E Named<E>(string text) where E : struct => Enum.TryParse(text, out E e) && Enum.IsDefined(typeof(E), e) ? e : throw new FormatException("Sauvegarde incompatible · étape « " + text + " »");

        // Une partie neuve et un nouvel hiver ouvrent prêts et vides : rien n'est joué d'avance, la première voiture est déjà en route.
        // Tout construit et amélioré, pour regarder la fin du jeu. N'est jamais enregistré.
        public static Session Complete(Site site, int seconds = 240)
        {
            var s = Fresh(site);
            s.zones = site.zones.Length;
            s.parkingLevel = s.shuttleLevel = site.parking.levels.Length;
            s.goal = site.goals.Length;
            s.hint = 9;
            for (int i = 0; i < s.facilities.Length; i++) { var f = s.facilities[i]; var k = site.facilities[i]; f.level = k.levels.Length; f.speed = k.speedCosts.Length + 1; f.fare = k.fareCosts.Length + 1; }
            var full = new Session(site, s) { unlimited = true, showcase = true };
            for (int i = seconds * HZ; i > 0; i--) full.Step();
            return full;
        }

        // Accès depuis la tête de file, usage, sortie vers la rue.
        public Rides Set(int i, int level)
        {
            int key = i * 16 + level;
            if (rides.TryGetValue(key, out var r)) return r;
            var f = site.facilities[i];
            var spec = f.levels[level - 1];
            P head = queues[i].At(0), end = network.nodes[f.leave];
            P At(P p) => new P(p.x + f.x, p.y, p.z + f.z);
            int n = spec.places.Length;
            r = new Rides { access = new Line[n], ride = new Line[n], leave = new Line[n], lane = new int[n] };
            for (int k = 0; k < n; k++)
            {
                var p = spec.places[k];
                var ride = new Line(p.ride.Select(At).ToArray());
                var a = new List<P> { head };
                a.AddRange(p.access.Select(At));
                a.Add(ride.At(0));
                var l = new List<P> { ride.At(1e9) };
                l.AddRange(p.leave.Select(At));
                l.Add(end);
                r.access[k] = new Line(a, .35);
                r.ride[k] = ride;
                r.leave[k] = new Line(l, .35);
                r.lane[k] = p.lane;
                r.lanes = Math.Max(r.lanes, p.lane + 1);
                r.walk += r.access[k].length / spec.slots;
            }
            // Un tour se remplit par le fond : le plus loin monte d'abord, et tous s'assoient presque ensemble.
            var order = Enumerable.Range(0, n);
            r.order = (f.batch ? order.OrderByDescending(k => r.access[k].length).ThenBy(k => k) : order).ToArray();
            if (f.batch)
            {
                // Tous descendent au même instant vers la même porte : le plus proche part d'abord, les autres
                // attendent assis juste ce qu'il faut pour ne pas marcher dans quelqu'un.
                long gap = (long)Math.Ceiling(.44 / step) + 1, next = 0;
                r.delay = new long[n];
                foreach (int k in Enumerable.Range(0, n).OrderBy(k => r.leave[k].length).ThenBy(k => k))
                {
                    long arrival = (long)Math.Ceiling(r.leave[k].length / step);
                    r.delay[k] = Math.Max(0, next - arrival);
                    next = Math.Max(next, arrival) + gap;
                }
            }
            return rides[key] = r;
        }

        public double Random()
        {
            int x = unchecked((int)state.seed);
            x ^= x << 13; x ^= (int)((uint)x >> 17); x ^= x << 5;
            state.seed = unchecked((uint)x);
            return (x & 0xffffff) / (double)0x1000000;
        }
        public void On(Action<News> f) => listeners.Add(f);
        public void Silence() => listeners.Clear();
        void Raise(News e) { foreach (var f in listeners) f(e); }
        public long Tick => state.tick;

        public void Step()
        {
            var s = state;
            s.tick++;
            if (s.tick % BUCKET == 0)
            {
                long b = s.tick / BUCKET % BUCKETS;
                s.income[b] = 0;
                foreach (var f in s.facilities) f.sales[b] = 0;
            }
            ServiceCoach();
            Arrivals();
            for (int i = 0; i < s.facilities.Length; i++) Work(i);
            Enlarge();
            var all = s.visitors;
            int keep = 0;
            for (int i = 0; i < all.Count; i++) { var v = all[i]; if (Advance(v)) all[keep++] = v; }
            all.RemoveRange(keep, all.Count - keep);
            if (s.tick % HZ == 0) Goals();
            if (s.tick % (120 * HZ) == 0) s.wallet.SampleIncome(Math.Floor(IncomePerMinute), MinuteFloor);
        }

        void Work(int i)
        {
            var f = state.facilities[i];
            if (f.finishAt != 0 && Tick >= f.finishAt)
            {
                f.draining = true;
                // Une place libre ne veut pas dire que le passage l'est : les derniers sortent par l'ancien chemin.
                if (active[i] == 0 && !state.visitors.Any(v => v.goal == i && v.phase == Phase.sortie))
                {
                    f.level++;
                    f.finishAt = f.boardAt = f.runUntil = 0;
                    f.draining = false;
                    f.lanes = new long[Set(i, f.level).lanes];
                    Raise(new News { kind = "ouvert", index = i });
                }
            }
            if (f.level == 0 || !site.facilities[i].batch || f.boardAt == 0 || f.runUntil > Tick) return;
            if (f.runUntil != 0) { if (active[i] == 0) f.runUntil = f.boardAt = 0; return; }
            StartCycle(i);
        }
        // Un tour complet part dès que le dernier est assis ; un tour incomplet, deux secondes après la dernière montée.
        void StartCycle(int i)
        {
            var s = state;
            var f = s.facilities[i];
            if (active[i] == 0 || f.runUntil != 0 || f.boardAt == 0) return;
            if (active[i] < Slots(i) && Tick - f.boardAt < 2 * HZ) return;
            foreach (var v in s.visitors) if (v.goal == i && v.phase == Phase.acces) return;
            f.runUntil = Tick + Ticks(Seconds(i, f.level, f.speed));
            foreach (var v in s.visitors) if (v.goal == i && v.phase == Phase.assis) { v.phase = Phase.usage; v.since = Tick; v.until = f.runUntil; }
            Raise(new News { kind = "depart", index = i });
        }

        public double Demand
        {
            get
            {
                double appeal = 0;
                for (int i = 0; i < state.facilities.Length; i++) { var f = state.facilities[i]; if (f.level > 0) appeal += site.facilities[i].appeal * (1 + .15 * (f.level - 1)); }
                return (1 + site.arrival.appealGain * appeal) * (.65 + .5 * state.rating);
            }
        }

        void Goals()
        {
            var s = state;
            if (s.goal >= site.goals.Length) return;
            var g = site.goals[s.goal];
            if (GoalProgress(g) < g.count) return;
            s.goal++;
            s.coins += g.reward;
            s.wallet.gems += g.gems;
            Raise(new News { kind = "objectif", index = s.goal - 1, coins = g.reward, gems = g.gems });
        }
        public double GoalProgress(Goal g)
        {
            switch (g.kind)
            {
                case "cut": return state.trees;
                case "zone": return state.zones;
                case "parking": return state.parkingLevel;
                case "open": return OpenCount;
                case "level": return state.facilities[site.Find(g.target)].level;
                default: return g.count;
            }
        }

        public bool CanStartSeason => state.zones == site.zones.Length && state.facilities.All(f => f.level >= 3);
        public bool StartSeason()
        {
            if (showcase || !CanStartSeason) return false;
            var s = state;
            var fresh = Fresh(site);
            int pending = UnservedGroup;
            s.wallet.NewSeason();
            s.wallet.queue = 0;
            s.coachArrival = s.coachEnd = s.nextPassenger = 0;
            s.delivered = s.returned = 0;
            s.season++;
            s.coins = fresh.coins;
            s.facilities = fresh.facilities;
            s.zones = s.parkingLevel = s.shuttleLevel = 1;
            s.parkingAt = s.shuttleAt = 0;
            s.nextCarAt = s.tick;
            s.opening = s.busSkips = true;
            s.openedAt = s.nextCar;
            s.turnover = 0;
            s.busTurn = s.busLoad = 0;
            s.nextBusArrival = s.tick + BUS_GAP;
            offered = null;                         // un prix montré l'hiver passé ne vaut plus
            s.visitors.Clear();
            s.cars.Clear();
            Array.Clear(s.income, 0, BUCKETS);
            Restore();
            Survey();
            s.wallet.queue = pending;
            Raise(new News { kind = "saison", index = s.season });
            return true;
        }

        public void MarkTime(double utc) => state.lastUtc = Math.Max(state.lastUtc, Math.Floor(utc));
        // Une part des recettes observées hors bonus, bornée dans le temps, versée une seule fois.
        public double CreditAbsence(double utc)
        {
            var s = state;
            double credit = 0;
            utc = Math.Floor(utc);
            if (s.lastUtc > 0 && utc > s.lastUtc && s.tick >= 60 * HZ)
            {
                double seconds = Math.Min(site.offlineLimitSeconds, utc - s.lastUtc);
                credit = Math.Floor(IncomePerMinute / 60 * seconds * site.offlineRate);
                s.coins += credit;
                s.wallet.RememberReturn(credit, seconds);
            }
            MarkTime(utc);
            return credit;
        }

        // ---------------------------------------------------------------- le Grand Traîneau et sa chorale
        public int UnservedGroup => state.wallet.queue + state.visitors.Count(v => v.car == EXCURSION && !v.paid);
        public bool CoachAvailable => state.coachArrival == 0 && state.wallet.queue == 0;
        public double MinuteFloor => Math.Max(1, site.facilities[gate].fare * 2);
        public double StandardMinute => state.wallet.QuoteMinute(IncomePerMinute, MinuteFloor);
        // 0 : absent ; vers 1 : il se pose ; 1 : posé ; retour vers 0 : il s'envole.
        public double CoachProgress
        {
            get { var s = state; return s.coachArrival == 0 ? 0 : Js.Clamp((s.coachEnd > 0 ? s.coachEnd - s.tick : s.tick + TRAVEL - s.coachArrival) / (double)TRAVEL, 0, 1); }
        }
        void ServiceCoach()
        {
            var s = state;
            var w = s.wallet;
            if (s.coachArrival == 0)
            {
                if (w.queue == 0) return;
                s.delivered = s.returned = Wallet.CoachSize - w.queue;
                s.coachArrival = s.tick + TRAVEL;
                s.nextPassenger = s.coachArrival + HZ / 2;
            }
            if (w.queue > 0)
            {
                if (s.tick < s.nextPassenger || reserved[gate] >= QueuePlaces(gate) || s.visitors.Count >= site.maxVisitors + 12) return;
                Go(Newcomer(site.parking.coachNode, EXCURSION), gate);
                s.delivered++;
                w.queue--;
                s.nextPassenger = s.tick + Ticks(.9);
            }
            else if (s.returned == s.delivered)
            {
                if (s.coachEnd == 0) s.coachEnd = s.tick + TRAVEL;
                if (s.tick >= s.coachEnd) s.coachArrival = s.coachEnd = s.nextPassenger = 0;
            }
        }

        // ---------------------------------------------------------------- reprise d'une partie
        internal void Restore()
        {
            var s = state;
            void Need(bool ok, string what) { if (!ok) throw new FormatException("Sauvegarde incompatible · " + what); }
            Need(s.schema == site.schema && s.site == site.id, "jeu ou version");
            Need(s.tick >= 0 && s.coins >= 0 && !double.IsInfinity(s.coins) && s.served >= 0 && s.seed != 0, "compteurs");
            Need(s.zones >= 1 && s.zones <= site.zones.Length && s.parkingLevel >= 1 && s.parkingLevel <= site.parking.levels.Length && s.shuttleLevel >= 1 && s.shuttleLevel <= s.parkingLevel, "domaine");
            Need(s.goal >= 0 && s.season >= 0, "objectifs");
            Need(s.income.Length == BUCKETS && s.facilities.Length == site.facilities.Count, "contenu");
            s.wallet.Validate();
            Array.Clear(reserved, 0, reserved.Length); Array.Clear(active, 0, active.Length); Array.Clear(occupied, 0, occupied.Length);
            foreach (var l in lines) l.Clear();
            waiting.Clear();
            for (int i = 0; i < s.facilities.Length; i++)
            {
                var f = s.facilities[i];
                var k = site.facilities[i];
                Need(f.id == k.id && f.level >= 0 && f.level <= k.levels.Length && f.sales.Length == BUCKETS, "bâtiment " + k.id);
                Need(f.speed >= 1 && f.speed <= k.speedCosts.Length + 1 && f.fare >= 1 && f.fare <= k.fareCosts.Length + 1, "améliorations " + k.id);
                Need(f.finishAt == 0 || f.level < k.levels.Length, "travaux " + k.id);
                if (f.level > 0 && f.lanes.Length != Set(i, f.level).lanes) f.lanes = new long[Set(i, f.level).lanes];
                if (k.batch && f.runUntil == 0) f.boardAt = 0;
            }
            var away = new Dictionary<long, int>();
            carById = new Dictionary<long, Car>();
            foreach (var c in s.cars)
            {
                Need(stalls.ContainsKey(c.stall) && !away.ContainsKey(c.id), "voiture");     // une place ouverte dans l'ancien ordre sert jusqu'au départ de sa voiture
                away[c.id] = 0;
                carById[c.id] = c;
            }
            int passengers = 0, N = network.nodes.Length;
            foreach (var v in s.visitors)
            {
                Need(v.from >= 0 && v.from < N && v.to >= 0 && v.to < N && v.goal >= WELCOME && v.goal < lines.Length && v.next >= -1 && v.next < lines.Length, "visiteur");
                Need(v.epoch >= 1 && v.epoch <= site.zones.Length && network.Path(v.from, v.to, v.epoch) != null, "trajet");
                Need(v.along >= 0 && v.car >= EXCURSION, "position");
                v.before = v.along;
                v.side = Side(v.id);
                if (v.car == EXCURSION) { passengers++; Need(v.phase != Phase.navette, "quai de retour"); }
                if (v.car >= 0) { Need(away.ContainsKey(v.car), "voiture du visiteur"); away[v.car]++; }
                Need(v.phase != Phase.trottoir && v.phase != Phase.parking || v.car >= 0, "piéton du parking");
                if (v.phase == Phase.trottoir) waiting.Add(v);
                if (v.phase == Phase.retrait) Need(v.goal >= 0 && v.leaving, "file quittée");
                if (v.next >= 0) { Need(s.facilities[v.next].level > 0, "place promise"); reserved[v.next]++; }
                if (v.goal < 0) continue;
                if (v.phase == Phase.sortie) Need(v.level > 0 && v.level <= site.facilities[v.goal].levels.Length && v.slot >= 0 && v.slot < site.facilities[v.goal].levels[v.level - 1].slots, "sortie");
                if (v.phase == Phase.marche) reserved[v.goal]++;
                else if (v.phase == Phase.file) { reserved[v.goal]++; lines[v.goal].Add(v); }
                else if (v.phase == Phase.acces || v.phase == Phase.assis || v.phase == Phase.usage)
                {
                    var f = s.facilities[v.goal];
                    Need(v.level > 0 && v.level == f.level && v.slot >= 0 && v.slot < site.facilities[v.goal].levels[v.level - 1].slots && (occupied[v.goal] >> v.slot & 1) == 0, "place réservée");
                    occupied[v.goal] |= 1u << v.slot;
                    active[v.goal]++;
                    if (v.phase == Phase.assis && f.runUntil == 0) f.boardAt = Math.Max(f.boardAt, v.since);
                }
            }
            Need(s.returned >= 0 && s.returned <= s.delivered && s.delivered <= Wallet.CoachSize && s.returned + passengers == s.delivered, "suivi du traîneau");
            if (s.coachArrival > 0) Need(s.wallet.queue + s.delivered == Wallet.CoachSize, "excursion");
            else Need(s.coachEnd == 0 && passengers == 0, "retour du traîneau");
            foreach (var c in s.cars) c.away = away[c.id];   // la voiture attend ceux qui l'ont vraiment quittée
            Upgrade();
            foreach (var l in lines) ByTicket(l);
            ByTicket(waiting);
            Array.Clear(rates, 0, rates.Length);
        }
        // Une partie d'avant le 1er janvier 2027 n'a ni fin de visite ni navette décidée à chaque tour. Ceux qui sont là gardent leur place
        // et reçoivent une fin échelonnée ; la navette déjà en route finit son arrêt comme elle l'avait commencé.
        static readonly int[] OLD_SEATS = { 0, 4, 6, 6, 8, 8, 10, 10, 12, 12 };
        void Upgrade()
        {
            var s = state;
            foreach (var c in s.cars) if (c.homeAt < 0) { c.wants = 0; c.homeAt = c.phase == CarPhase.garee ? Math.Max(c.since + Ticks(Budget(c.id)), s.tick + Ticks(30 + c.id * 37 % 36 * 4)) : 0; }
            if (!s.dated) return;
            s.dated = false;
            // L'arrêt dure plus longtemps qu'avant : la navette à quai ou en route vers l'ouest garde son heure de départ.
            var bus = ShuttleSpec;
            long t = s.tick - s.shuttleAt, period = Ticks(bus.shuttleSeconds);
            if (bus.shuttleSeats > 0 && t >= 0 && t % period < period - Ticks(busIn.seconds))
                s.shuttleAt -= Ticks(Stay(bus)) - Ticks(Math.Max(3.5, OLD_SEATS[s.shuttleLevel - 1] * .6 + 1.2));
            s.opening = s.busSkips = false;
            s.openedAt = 0;
            s.carAt = s.tick;
            s.turnover = 0;
            s.busTurn = Turn(s.tick);
            s.busLoad = bus.shuttleSeats;
            s.nextBusArrival = s.tick + BUS_GAP;
        }
        static void ByTicket(List<Visitor> l) { var sorted = l.OrderBy(v => v.ticket).ToArray(); l.Clear(); l.AddRange(sorted); }

        // ---------------------------------------------------------------- un chemin existe quand quelqu'un a une raison d'y marcher
        public bool Raised(int i) => state.facilities[i].level > 0 || Building(i);
        internal void Survey()
        {
            firsts = firsts ?? FindFirsts();
            walked = new bool[site.edges.Count];
            var ends = new HashSet<int> { site.parking.node, site.parking.shuttleNode, site.parking.coachNode };
            for (int i = 0; i < site.facilities.Count; i++) if (Raised(i)) { ends.Add(site.facilities[i].door); ends.Add(site.facilities[i].leave); }
            for (int k = 0; k < state.zones; k++) ends.Add(firsts[k]);
            var idle = new List<int>();
            for (int known = 0; known != ends.Count;)
            {
                known = ends.Count;
                var list = ends.ToArray();
                for (int zones = 1; zones <= state.zones; zones++)
                    foreach (int a in list) foreach (int b in list) foreach (int e in network.Edges(a, b, zones)) walked[e] = true;
                idle = new List<int>();
                for (int i = 0; i < site.nodes.Count; i++)
                    if (site.nodes[i].pause && site.edges.Where((e, k) => walked[k] && (e.a == i || e.b == i)).Any()) { idle.Add(i); ends.Add(i); }
            }
            pauses = idle;
            openings++;
        }
        int[] FindFirsts()
        {
            var land = Enumerable.Repeat(99, site.nodes.Count).ToArray();
            foreach (var e in site.edges) { land[e.a] = Math.Min(land[e.a], e.zone); land[e.b] = Math.Min(land[e.b], e.zone); }
            return site.zones.Select((_, k) =>
            {
                var cost = network.TreeFrom(site.parking.node, k + 1).cost;
                double best = double.PositiveInfinity;
                int found = 0;
                for (int i = 0; i < land.Length; i++) { double c = cost[i] + (site.nodes[i].pause ? 0 : 1000); if (land[i] == k && c < best) { best = c; found = i; } }
                return found;
            }).ToArray();
        }
        public bool OnPath(Visitor v) => v.phase != Phase.marche || network.Edges(v.from, v.to, v.epoch).All(e => walked[e]);
        public static double Side(long id) => (id * 37 % 11 / 10.0 - .5) * .9 + .32;
    }
}
