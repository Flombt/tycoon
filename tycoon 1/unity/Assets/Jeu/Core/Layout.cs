// Le plan de circulation : port de js/core/layout.js. Chaque trajet est calculé une fois,
// puis partagé par la simulation (distances, écarts) et par le dessin (voies, virages).
using System;
using System.Collections.Generic;
using System.Linq;

namespace Usine
{
    public sealed class Layout
    {
        public const int PARC = 100;
        const double Half = 4.6, Column = 3.4, Radius = 1.25;

        // Repères fixes du site, au sol.
        public static class Plan
        {
            public static readonly P2 root = new P2(-5, -7);                 // entrée du parc de livraison
            public const double feeder = -5, arrive = -9, depart = -16, south = -23, eastColumn = 42;
            public static readonly P2 pickup = new P2(-7.5, -16);            // remise des clés
            public static readonly P2 door = new P2(-7.4, -15.2);            // portière côté clients
            public const double brink = -14.97;                              // bord de la voie, où l'on marche jusqu'à elle
            public static readonly P2 metro = new P2(-38, -23), counter = new P2(-19.5, -20.5), coach = new P2(-27, -25.4);
            public const double home = -24.2, aside = -25;                   // trottoir du retour, et aller de ceux qui renoncent de loin
            public const double road = -30, west = -17, circuitWest = -32;
        }

        public readonly SiteSpec site;
        public readonly Facility[] stations;
        public readonly Line loop;
        public readonly double loopExit, front, shift;
        readonly Dictionary<(char, int, int, int), Line> cache = new Dictionary<(char, int, int, int), Line>();
        readonly Dictionary<string, Line> homes = new Dictionary<string, Line>();

        static P2 P(double x, double z) => new P2(x, z);

        public Layout(SiteSpec site)
        {
            this.site = site;
            stations = site.facilities.Where(f => f.role != "showroom").ToArray();
            loop = Line.Rounded(6, P(-58, 24), P(-78, 24), P(-78, 6), P(-46, 6), P(-46, 24), P(-58, 24));
            double best = 1e9;
            for (double c = loop.length * .4; c < loop.length * .9; c += .05)
            {
                var p = loop.Point(c);
                double e = Js.Hypot(p.x + 52, p.z - 6);
                if (e < best) { best = e; loopExit = c; }
            }
            front = 26;                                     // première place de la grille de départ
            shift = loopExit - front;                       // la grille d'arrivée est la même, décalée
        }

        Line Keep(char k, int a, int b, int c, Func<Line> make)
        {
            var key = (k, a, b, c);
            if (!cache.TryGetValue(key, out var l)) cache[key] = l = make();
            return l;
        }
        bool Has(char k, int a, int b, int c, out Line l) => cache.TryGetValue((k, a, b, c), out l);

        public P2 Entry(int i) { var f = stations[i]; return f.role == "batch" ? P(-42.6, 24) : P(f.x - f.dir * Half, f.z); }
        public P2 Exit(int i) { var f = stations[i]; return f.role == "batch" ? P(-40, 6) : P(f.x + f.dir * Half, f.z); }
        public double Seat(int slot) => front - slot * site.grid;

        public Line Access(int i, int slot)
        {
            if (Has('a', i, slot, 0, out var l)) return l;
            return Keep('a', i, slot, 0, () =>
            {
                var f = stations[i]; var e = Entry(i);
                if (f.role == "batch") return Line.Join(new Line(e, P(-58, 24)), loop.Slice(0, Seat(slot)));
                double x = f.x - f.dir * Column, z = f.z + slot * site.bay;
                return slot > 0 ? Line.Rounded(Radius, e, P(x, f.z), P(x, z), P(f.x, z)) : Line.Rounded(Radius, e, P(f.x, z));
            });
        }
        public Line Leave(int i, int slot)
        {
            if (Has('l', i, slot, 0, out var l)) return l;
            return Keep('l', i, slot, 0, () =>
            {
                var f = stations[i]; var e = Exit(i);
                if (f.role == "batch") return Line.Join(loop.Slice(Seat(slot) + shift, loopExit), new Line(P(-52, 6), e));
                double x = f.x + f.dir * Column, z = f.z + slot * site.bay;
                return slot > 0 ? Line.Rounded(Radius, P(f.x, z), P(x, z), P(x, f.z), e) : Line.Rounded(Radius, P(f.x, z), e);
            });
        }

        // De la sortie d'une station à l'entrée de la suivante, ou au parc.
        public Line Route(int from, int goal)
        {
            if (Has('r', from, goal, 0, out var l)) return l;
            return Keep('r', from, goal, 0, () =>
            {
                var a = Exit(from); var pts = new List<P2> { a };
                if (goal != PARC)
                {
                    var b = Entry(goal);
                    if (Math.Abs(a.z - b.z) > 1) { pts.Add(P(52.5, a.z)); pts.Add(P(52.5, b.z)); }
                    pts.Add(b);
                    return Line.Rounded(2.2, pts.ToArray());
                }
                var f = stations[from];
                if (f.role == "batch") { pts.Add(P(Plan.circuitWest, a.z)); pts.Add(P(Plan.circuitWest, Plan.feeder)); }
                else if (f.dir > 0) { double x = from == 3 ? 52.5 : a.x + 1.9; pts.Add(P(x, a.z)); pts.Add(P(x, Plan.feeder)); }
                else if (f.x < -20) { pts.Add(P(Plan.circuitWest, a.z)); pts.Add(P(Plan.circuitWest, Plan.feeder)); }
                else if (f.x < 0) { pts.Add(P(Plan.west, a.z)); pts.Add(P(Plan.west, Plan.feeder)); }
                else { pts.Add(P(a.x - 1.9, a.z)); pts.Add(P(a.x - 1.9, 19.6)); pts.Add(P(Plan.west, 19.6)); pts.Add(P(Plan.west, Plan.feeder)); }
                pts.Add(P(Plan.root.x, Plan.feeder)); pts.Add(Plan.root);
                return Line.Rounded(1.6, pts.ToArray());
            });
        }
        // Sortie du poste et route d'un seul tenant : la distance restante suffit à placer la voiture.
        public Line Flow(int from, int slot, int goal) =>
            Has('f', from, slot, goal, out var l) ? l : Keep('f', from, slot, goal, () => Line.Join(Leave(from, slot), Route(from, goal)));

        public P2 Stall(int k)
        {
            bool north = k < 20;
            return P(1 + (north ? k : k - 20) * site.parking.stall, north ? -12.5 : -19.5);
        }
        public Line ToStall(int k)
        {
            if (Has('p', k, 0, 0, out var l)) return l;
            return Keep('p', k, 0, 0, () =>
            {
                var (x, z) = Stall(k); double r = Plan.root.x;
                return k < 20 ? Line.Rounded(1.5, Plan.root, P(r, Plan.arrive), P(x, Plan.arrive), P(x, z))
                    : Line.Rounded(1.5, Plan.root, P(r, Plan.arrive), P(Plan.eastColumn, Plan.arrive), P(Plan.eastColumn, Plan.south), P(x, Plan.south), P(x, z));
            });
        }
        public Line FromStall(int k)
        {
            if (Has('o', k, 0, 0, out var l)) return l;
            return Keep('o', k, 0, 0, () => { var (x, z) = Stall(k); return Line.Rounded(1.5, P(x, z), P(x, Plan.depart), Plan.pickup); });
        }
        public Line Away => Has('w', 0, 0, 0, out var l) ? l : Keep('w', 0, 0, 0, () => Line.Rounded(2.6, Plan.pickup, P(-10.4, -16), P(-10.4, -28.4), P(-62, -28.4), P(-80, -46), P(-86, -80)));

        // Clients à pied
        public P2 Desk(int j) => P(-24.6 + j * 2, -15.3);
        public Line WalkIn(bool coach) => Has('i', coach ? 1 : 0, 0, 0, out var l) ? l : Keep('i', coach ? 1 : 0, 0, 0, () => coach
            ? Line.Rounded(.5, Plan.coach, P(Plan.coach.x, -23), P(-19.5, -23), Plan.counter) : Line.Rounded(.5, Plan.metro, P(-19.5, -23), Plan.counter));
        public Line ToDesk(int j) => Has('d', j, 0, 0, out var l) ? l : Keep('d', j, 0, 0, () => { var (x, z) = Desk(j); return Line.Rounded(.4, Plan.counter, P(-19.5, -17.6), P(x, -17.6), P(x, z)); });
        // Deux rangées de part et d'autre de l'allée, assez loin pour qu'on y passe sans frôler ceux qui attendent.
        public P2 Spot(int n) => P(-7.4 + n % 10 * .72, n < 10 ? -14.25 : -12.75);
        public Line ToSpot(int j, int n) => Has('s', j, n, 0, out var l) ? l : Keep('s', j, n, 0, () =>
        {
            var (x, z) = Desk(j); var e = Spot(n);
            return Line.Rounded(.4, P(x, z), P(x, -16.6), P(-12.3, -16.6), P(-12.3, -13.5), P(e.x, -13.5), e);
        });
        // Jusqu'à la portière, par le bord de la voie ; la deuxième rangée contourne la première par l'ouest.
        public Line ToDoor(int n) => Has('b', n, 0, 0, out var l) ? l : Keep('b', n, 0, 0, () =>
        {
            var e = Spot(n); P2 d = Plan.door; const double k = Plan.brink;
            return n >= 10 ? Line.Rounded(.2, e, P(e.x, -13.5), P(-8.15, -13.5), P(-8.15, k), P(d.x, k), d)
                : Math.Abs(e.x - d.x) < .1 ? Line.Rounded(.2, e, d) : Line.Rounded(.2, e, P(e.x, k), P(d.x, k), d);
        });
        // Le retour longe la file sans la couper : du tronçon qui monte au comptoir, on s'écarte d'abord vers l'est.
        // Départ arrondi au décimètre : le chemin ne dépend pas de qui l'a pris avant.
        public Line WayHome(P2? at)
        {
            const double z = Plan.home; P2? from = at is P2 a ? new P2(Js.Round(a.x * 10) / 10, Js.Round(a.z * 10) / 10) : (P2?)null;
            string key = from is P2 q ? q.x.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + "," + q.z.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) : "";
            if (homes.TryGetValue(key, out var l)) return l;
            return homes[key] = !(from is P2 f) ? Line.Rounded(.4, P(-38, Plan.aside), P(-31, Plan.aside), P(-31, z), P(-38, z))
                : f.z > -22.99 ? Line.Rounded(.4, f, P(-18.6, f.z), P(-18.6, z), P(-38, z)) : Line.Rounded(.4, f, P(f.x, z), P(-38, z));
        }
    }
}
