using System;
using System.Collections.Generic;
using UnityEngine;
using static Snowlift.DomainLayout;

namespace Snowlift
{
    // Les Bains des Mélèzes : une halte de luxe avant de quitter la station.
    [Serializable]
    public sealed class PoolState
    {
        public int level, places = 1, time = 1, heat = 1, desks = 1, line = 1;
        public long lost, sold, completed, end;
        public UpgradeAxis building;
        internal PoolState Copy() => (PoolState)MemberwiseClone();
        internal static readonly UpgradeAxis[] Axes = { UpgradeAxis.Primary, UpgradeAxis.PoolPlaces,
            UpgradeAxis.PoolTime, UpgradeAxis.PoolHeat, UpgradeAxis.PoolDesks, UpgradeAxis.PoolQueue };
        public int Current(UpgradeAxis a) => a switch
        {
            UpgradeAxis.Primary => level, UpgradeAxis.PoolPlaces => places, UpgradeAxis.PoolTime => time,
            UpgradeAxis.PoolHeat => heat, UpgradeAxis.PoolDesks => desks, UpgradeAxis.PoolQueue => line, _ => 0
        };
        public int Paid(UpgradeAxis a) => Current(a) + (end != 0 && building == a ? 1 : 0);
        internal const int WorkTicks = 72;
        internal void Build(UpgradeAxis a, long tick) { building = a; end = tick + WorkTicks; }
        internal void Finish()
        {
            switch (building)
            {
                case UpgradeAxis.Primary: level++; break;
                case UpgradeAxis.PoolPlaces: places++; break;
                case UpgradeAxis.PoolTime: time++; break;
                case UpgradeAxis.PoolHeat: heat++; break;
                case UpgradeAxis.PoolDesks: desks++; break;
                case UpgradeAxis.PoolQueue: line++; break;
            }
            end = 0;
        }

        // Barème, en pièces de saison 1 comme les autres services.
        static readonly int[][] prices =
        {
            new[] { 65000, 99000, 136000, 181000, 235000 },
            new[] { 0, 6000, 8000, 11000, 15000, 20000, 26000, 34000, 44000, 56000 },
            new[] { 0, 12000, 22000, 38000, 60000 },
            new[] { 0, 9000, 16000, 27000, 42000 },
            new[] { 0, 18000, 48000 },
            new[] { 0, 4000, 7000, 12000, 20000 }
        };
        static readonly int[] baths = { 0, 6, 8, 10, 12, 15, 18, 21, 24, 28, 32 };
        static readonly int[] entry = { 0, 110, 150, 190, 235, 280 };
        static readonly int[] seconds = { 0, 90, 130, 180, 240, 300 };
        static readonly int[] value = { 0, 100, 120, 145, 170, 200 };
        public static int Max(UpgradeAxis a) { int i = Array.IndexOf(Axes, a); return i < 0 ? 0 : prices[i].Length; }
        public static int Price(UpgradeAxis a, int current) => prices[Array.IndexOf(Axes, a)][current];
        // Chaque bâtiment accueille deux paliers de places supplémentaires.
        public static int PlacesFor(int level) => Math.Min(2 * level, baths.Length - 1);
        public static int Baths(int n) => (uint)n < baths.Length ? baths[n] : 0;
        public static int Seconds(int n) => seconds[n];
        public static int Queue(int n) => 2 + 2 * n;
        public static int Degrees(int n) => 28 + 2 * n;
        public static int Interest(int heat, int level) => 50 + 8 * (heat - 1) + 3 * (level - 1);
        internal static int Fare(int level, int time) => level <= 0 ? 0 : entry[level] * value[time];
        internal const int DeskTicks = 15 * Balance.Hz, ChangeTicks = 4 * Balance.Hz;
        public int Capacity => level == 0 ? 0 : Math.Min(Baths(places), PoolMarks.Baths[level - 1].Length);
        // La file garde trois aspects.
        public static int Fence(int line) => line == 1 ? 1 : line <= 3 ? 2 : 3;
    }

    internal static class PoolLayout
    {
        // Les marques sont au-dessus de la neige, dans l'emprise réservée à l'ouest.
        public static Vector3 Origin => new Vector3(Baths.x, Baths.y + .14f, Baths.z);
        public static Vector3 World(Vector3 p) => Origin + p;
        public static Vector3 Agent(int desks, int i) => World(PoolMarks.Desks[desks - 1][i] + new Vector3(0, 0, .38f));
        public static Vector3 Client(int desks, int i) => World(PoolMarks.Desks[desks - 1][i] +
            (desks == 3 && i == 1 ? new Vector3(-.04f, 0, -.61f) : new Vector3(0, 0, -.76f)));
        public static Vector3 Place(int i) => World(PoolMarks.Queue[i]);
        public const float Deck = .42f;
        // Même promenade que la télécabine ouest, puis le sentier de la clairière.
        static readonly RoadPath walk = BathWalk();
        static RoadPath BathWalk()
        {
            var points = new List<Vector3>(BusLayout.WestWalk);
            points.AddRange(Curve(-39, .83f, -50, .83f, -56, .83f, -59, 2,
                -61, 5.75f, -63, 8.85f).Points);
            return new RoadPath(points,.42f);
        }
        // Deux sens de marche, chacun à droite de l'allée.
        static void Lane(List<Vector3> route, bool back)
        {
            int n = Mathf.CeilToInt(walk.Length / 1.1f);
            for (int i = 1; i < n; i++)
            {
                float d = walk.Length * (back ? n - i : i) / n;
                var p = walk.Position(d);
                float spacing = p.x > -34 && p.x < -18 ? .20f : .33f;
                var side = Vector3.Cross(Vector3.up, walk.Direction(d)) * (back ? -spacing : spacing);
                route.Add(Ground(p.x + side.x, p.z + side.z));
            }
        }
        internal static void In(List<Vector3> route)
        {
            Lane(route, false);
            route.Add(World(new Vector3(7.05f, .06f, -9f)));
            route.Add(World(new Vector3(7.1f, .1f, -8.4f)));
        }
        internal static readonly Vector3 Door = World(new Vector3(5.45f, Deck, 2.24f));
        // Le vestiaire donne à l'est, à l'écart de la file.
        internal static readonly Vector3 SideDoor = World(new Vector3(9.56f, 0, 3.9f));
        internal static Vector3[] Out()
        {
            var route = new List<Vector3>
            {
                World(new Vector3(9.66f, 0, 3.9f)), World(new Vector3(9.6f, 0, 1f)),
                World(new Vector3(8.12f, .1f, -.7f)), World(new Vector3(8.1f, .1f, -8.7f)), World(new Vector3(7.6f, .04f, -9.3f))
            };
            Lane(route, true);
            route.Add(StationLayout.Point(-12.3f, 3.5f, .12f));
            return route.ToArray();
        }
    }

    public sealed partial class StationSimulation
    {
        internal enum PoolStage { None, Approach, Waiting, Counter, Enter, Dress, ToWater, Bathing, Back, Undress, Leave }
        public PoolState Pool => s.pool;
        // Le bâtiment du bout du jeu : il attend les deux grands domaines de la dernière saison.
        internal const int PoolSeason = 2;
        public bool PoolUnlocked => Unlimited || Season >= PoolSeason && ActiveLevel(Facility.Black) > 0 && s.sorbiers.level > 0;
        string PoolReason(UpgradeAxis axis, int level)
        {
            var a = s.pool;
            if (Season < PoolSeason) return "Accessible en saison " + PoolSeason;
            if (!Unlimited && ActiveLevel(Facility.Black) == 0) return "Ouvrir la Noire";
            if (!Unlimited && s.sorbiers.level == 0) return "Ouvrir Les Sorbiers";
            if (a.end != 0) return "Chantier en cours";
            if (axis != UpgradeAxis.Primary && a.level == 0) return "Construire les bains";
            if (axis == UpgradeAxis.PoolPlaces && level < PoolState.Max(axis) && level >= PoolState.PlacesFor(a.level))
                return "Bains niveau " + (a.level + 1);
            return "";
        }
        public int PoolFare(int level, int time) => level <= 0 ? 0 : ActivitySale(Facility.Pool,PoolState.Fare(level, time));
        public int PoolQueue { get { int n = 0; foreach (var g in s.visitors) if (g.bath == PoolStage.Waiting) n++; return n; } }
        public int Bathers { get { int n = 0; foreach (var g in s.visitors) if (g.spot != 0) n++; return n; } }

        int PoolIncoming()
        {
            int n = 0;
            foreach (var g in s.visitors) if (g.bath is PoolStage.Approach or PoolStage.Waiting) n++;
            return n;
        }

        // Le tirage dépend du visiteur seul et ne consomme aucun flux aléatoire.
        static int PoolDraw(int id)
        {
            unchecked
            {
                uint d = (uint)id * 2869860233u + 3266489917u;
                d ^= d >> 16; d *= 2246822519u; d ^= d >> 13;
                return (int)(((ulong)d * 100) >> 32);
            }
        }

        bool TryPool(Visitor g)
        {
            var a = s.pool;
            if (a.level == 0 || g.HasLoan || PoolDraw(g.id) >= PoolState.Interest(a.heat, a.level)) return false;
            if (PoolIncoming() >= PoolState.Queue(a.line)) { a.lost++; return false; }
            var route = new List<Vector3>(80);
            void Via(float x, float z) => route.Add(StationLayout.Point(x, z, .12f));
            if (!AtParkExit(g))
            {
                if (g.state == VisitState.ReturningSkis) Via(-4.2f, 3.33f);
                else if (g.state == VisitState.Skiing && g.trail < 2) { Via(9.65f, 5.2f); Via(9.65f, 3.33f); }
                else if (g.state == VisitState.Skiing) route.Add(HighExit);
                if (g.state == VisitState.ReturningSkis || g.state == VisitState.Skiing && g.trail < 2)
                {
                    Via(-10.3f,3.33f);
                    Via(-10.3f,4.12f);
                }
            }
            route.Add(BusLayout.WestWalk[0]);
            PoolLayout.In(route);
            g.attraction = Facility.Pool;
            g.bath = PoolStage.Approach;
            g.spot = g.window = g.partner = 0;
            g.model = 1; g.ready = 0; g.bank = 0;
            Walk(g, VisitState.Bath, route.ToArray());
            return true;
        }

        int FreeBath()
        {
            var a = s.pool;
            ulong busy = 0;
            foreach (var v in s.visitors) if (v.spot != 0) busy |= 1ul << (v.spot - 1);
            for (int i = 0; i < a.Capacity; i++) if ((busy & 1ul << i) == 0) return i + 1;
            return 0;
        }

        // Vider les bassins avant d'agrandir. Le chantier démarre dès que tout le monde est sorti.
        void FinishPool()
        {
            var a = s.pool;
            if (a.end == 0) return;
            if (a.building == UpgradeAxis.Primary && Bathers > 0) { a.end = Tick + PoolState.WorkTicks; return; }
            if (Tick < a.end) return;
            a.Finish();
            Emit(StationEventKind.Opened, Facility.Pool, (int)Facility.Pool, 0, a.building);
        }

        void QueueBath(Visitor g, PoolState a)
        {
            // Deux rangs côte à côte : chacun avance tout droit, le plus ancien des deux premiers est servi.
            int ahead = 0, busy = 0;
            bool first = true;
            foreach (var v in s.visitors)
            {
                if (v.bath == PoolStage.Waiting && v.rank < g.rank)
                {
                    first = false;
                    if (v.course == g.course) ahead++;
                }
                // La sortie est à gauche. Remplir de gauche à droite et
                // garder le passage libre jusqu'au dernier poste occupé.
                if (v.bath == PoolStage.Counter || v.bath == PoolStage.Enter && v.waypoint < 2)
                    busy |= (2 << v.window) - 1;
                // Une seule traversée entre la file double et les trois caisses.
                // Laisser le temps au client de rejoindre le poste qui lui est réservé.
                if (v.bath == PoolStage.Counter && v.ready == 0) first = false;
            }
            int i = Math.Max(ahead, g.linePlace);
            var target = PoolLayout.Place(2 * i + g.course);
            if (i == 0)
                foreach (var other in Nearby(g))
                    if (other.bath == PoolStage.Counter && other.ready == 0 &&
                        (other.waypoint < 2 || (other.position - target).sqrMagnitude < .36f)) return;
            if (!ActivityMove(g, target, 2.15f)) return;
            g.forward = Vector3.forward;
            if (i > ahead) { g.linePlace = i - 1; return; }
            if (!first) return;
            for (int k = 0; k < a.desks; k++)
            {
                if ((busy & 1 << k) != 0) continue;
                g.window = k; g.ready = 0; g.bath = PoolStage.Counter;
                var counter = PoolLayout.Client(a.desks, k);
                var front = g.position + Vector3.forward * .27f;
                // Contourner le dernier poteau avant la caisse de droite.
                Walk(g, VisitState.Bath, k == 2 || a.desks == 2 && k == 1
                    ? new[] { front, PoolLayout.World(new Vector3(7.43f,.1f,.42f)),
                        PoolLayout.World(new Vector3(7.54f,.1f,.77f)), counter }
                    // À gauche également, sortir de la file avant de
                    // rejoindre le guichet au-delà du dernier poteau.
                    : new[] { front, new Vector3(Mathf.Max(counter.x,PoolLayout.Place(0).x), front.y, front.z), counter });
                return;
            }
        }

        // Une route par place, de la porte à l'eau, tracée autour des coupes et de l'îlot.
        bool BathWalk(Visitor g, Vector4[] route, int step)
        {
            var p = route[g.swim];
            var last = route[Mathf.Clamp(g.swim - step, 0, route.Length - 1)];
            float pace = p.w + last.w > 1.5f ? .95f : p.w + last.w > .5f ? .8f : 1.7f;
            // Le point 0 du modèle est à l'intérieur du vestiaire fermé.
            // Le passage en tenue de bain se fait au seuil, hors du mur.
            Vector3 target = g.swim == 0 ? PoolLayout.Door : PoolLayout.World(p);
            if (ActivityMove(g, target, pace)) g.swim += step;
            return g.swim < 0 || g.swim >= route.Length;
        }

        void AdvanceBath(Visitor g)
        {
            var a = s.pool;
            bool closing = a.end != 0 && a.building == UpgradeAxis.Primary;
            switch (g.bath)
            {
                case PoolStage.Approach:
                    if (!WalkLink(g)) return;
                    g.rank = ++s.nextQueue;
                    g.linePlace = PoolState.Queue(a.line) / 2 - 1;
                    int left = 0, right = 0;
                    foreach (var v in s.visitors)
                        if (v.bath == PoolStage.Waiting) { if (v.course == 0) left++; else right++; }
                    g.course = right < left ? 1 : 0;
                    g.bath = PoolStage.Waiting;
                    break;
                case PoolStage.Waiting: QueueBath(g, a); break;
                case PoolStage.Counter:
                    if (!WalkLink(g) || !ActivityMove(g, PoolLayout.Client(a.desks, g.window), 2.15f)) return;
                    g.forward = Vector3.forward;
                    if (g.ready == 0) g.ready = Tick + PoolState.DeskTicks;
                    if (Tick < g.ready || closing || a.end != 0 && a.building == UpgradeAxis.PoolDesks) return;
                    foreach (var other in s.visitors)
                        if (other != g && (other.bath == PoolStage.Counter && other.window < g.window ||
                            other.bath == PoolStage.Enter && other.waypoint < 2)) return;
                    // Le billet n'est vendu que si une place se libère dans l'eau.
                    int spot = FreeBath();
                    if (spot == 0) return;
                    g.spot = spot;
                    g.model = a.time;
                    a.sold++;
                    Credit(g.id, StationEventKind.ActivityTicket, Facility.Pool, PoolFare(a.level, a.time), 0, UpgradeAxis.Primary);
                    g.bath = PoolStage.Enter;
                    Walk(g, VisitState.Bath, new[] { new Vector3(PoolLayout.Client(a.desks, g.window).x, PoolLayout.World(new Vector3(0, .1f, 0)).y, PoolLayout.World(new Vector3(0, 0, .97f)).z),
                        PoolLayout.World(new Vector3(6.43f, .23f, 1.06f)),
                        PoolLayout.World(new Vector3(5.95f, PoolLayout.Deck, 1.34f)),
                        PoolLayout.World(new Vector3(5.45f, PoolLayout.Deck, 1.8f)), PoolLayout.Door });
                    break;
                case PoolStage.Enter:
                    if (!WalkLink(g)) return;
                    g.ready = Tick + PoolState.ChangeTicks;
                    g.bath = PoolStage.Dress;
                    break;
                case PoolStage.Dress:
                    if (Tick < g.ready) return;
                    g.position = g.previousPosition = PoolLayout.Door;
                    g.swim = 1;
                    g.bath = PoolStage.ToWater;
                    break;
                case PoolStage.ToWater:
                    if (!BathWalk(g, Route(g), 1)) return;
                    g.ready = Tick + PoolState.Seconds(g.model) * Balance.Hz;
                    g.bath = PoolStage.Bathing;
                    break;
                case PoolStage.Bathing:
                    // Chacun se tourne vers le large, sans quitter sa place.
                    float turn = (180 + g.id * 47 % 131 - 65) * Mathf.Deg2Rad;
                    g.forward = new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn));
                    if (Tick < g.ready && !closing) return;
                    g.swim = Route(g).Length - 2;
                    g.bath = PoolStage.Back;
                    break;
                case PoolStage.Back:
                    if (!BathWalk(g, Route(g), -1)) return;
                    g.swim = 0;
                    g.ready = Tick + PoolState.ChangeTicks;
                    g.bath = PoolStage.Undress;
                    break;
                case PoolStage.Undress:
                    if (Tick < g.ready) return;
                    foreach (var other in s.visitors)
                        if (other.bath == PoolStage.Leave && (other.position - PoolLayout.SideDoor).sqrMagnitude < .35f) return;
                    g.spot = 0;
                    a.completed++;
                    g.position = g.previousPosition = PoolLayout.SideDoor;
                    g.bath = PoolStage.Leave;
                    Walk(g, VisitState.Bath, PoolLayout.Out());
                    break;
                case PoolStage.Leave:
                    if (!WalkLink(g)) return;
                    ReturnToTransport(g);
                    g.bath = PoolStage.None;
                    g.attraction = default;
                    break;
            }
        }
        // En peignoir sur la terrasse, en maillot dès la moitié de l'échelle.
        internal bool InWater(Visitor g)
        {
            if (g.bath == PoolStage.Bathing) return true;
            if (g.bath is not (PoolStage.ToWater or PoolStage.Back)) return false;
            var route = Route(g);
            int to = Mathf.Clamp(g.swim, 0, route.Length - 1);
            int from = Mathf.Clamp(g.bath == PoolStage.Back ? to + 1 : to - 1, 0, route.Length - 1);
            var p = g.position - PoolLayout.Origin;
            float Away(Vector4 v) => (p - (Vector3)v).sqrMagnitude;
            return (Away(route[to]) < Away(route[from]) ? route[to] : route[from]).w > .5f;
        }
        Vector4[] Route(Visitor g) => PoolMarks.Baths[s.pool.level - 1][g.spot - 1];

        void ValidatePool()
        {
            var a = s.pool;
            foreach (var axis in PoolState.Axes)
                Require(a.Current(axis) >= (axis == UpgradeAxis.Primary ? 0 : 1) && a.Paid(axis) <= PoolState.Max(axis), "Niveau des bains invalide");
            Require((a.Paid(UpgradeAxis.Primary) == 0 || Season >= PoolSeason) &&
                (a.level > 0 || a.places + a.time + a.heat + a.desks + a.line == 5) &&
                (a.level == 0 || a.Paid(UpgradeAxis.PoolPlaces) <= PoolState.PlacesFor(a.level)) &&
                (a.end == 0 || a.end > Tick && a.end - Tick <= PoolState.WorkTicks && Array.IndexOf(PoolState.Axes, a.building) >= 0 &&
                (a.level > 0 || a.building == UpgradeAxis.Primary)) &&
                a.lost >= 0 && a.completed >= 0 && a.sold >= a.completed && PoolIncoming() <= PoolState.Queue(a.line), "Bains incohérents");
            ulong busy = 0;
            int desks = 0;
            foreach (var g in s.visitors)
            {
                if (g.state != VisitState.Bath)
                {
                    Require(g.bath == PoolStage.None && g.spot == 0, "Baigneur hors des bains");
                    continue;
                }
                bool inside = g.bath >= PoolStage.Enter && g.bath <= PoolStage.Undress;
                Require(a.level > 0 && g.attraction == Facility.Pool && g.paid && g.completed && !g.cancelled && !g.HasLoan &&
                    g.bath > PoolStage.None && g.bath <= PoolStage.Leave && inside == (g.spot != 0) && (uint)g.spot <= a.Capacity &&
                    (uint)(g.model - 1) < a.time, "Parcours des bains invalide");
                if (inside)
                {
                    Require((busy & 1ul << (g.spot - 1)) == 0, "Place de bain déjà prise");
                    busy |= 1ul << (g.spot - 1);
                    if (g.bath is PoolStage.ToWater or PoolStage.Back)
                        Require((uint)g.swim < Route(g).Length, "Trajet de bain invalide");
                }
                if (g.bath == PoolStage.Waiting)
                    Require(g.rank > 0 && g.rank <= s.nextQueue && (uint)g.linePlace < PoolState.Queue(a.line) / 2 && (uint)g.course < 2, "Rang des bains invalide");
                if (g.bath != PoolStage.Counter) continue;
                Require((uint)g.window < a.desks && (desks & 1 << g.window) == 0, "Caisse des bains occupée");
                desks |= 1 << g.window;
            }
        }
    }
}
