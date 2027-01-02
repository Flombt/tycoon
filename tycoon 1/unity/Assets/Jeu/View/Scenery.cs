// Le paysage et la cour : collines, bosquets, village, champs, puis ce qui occupe le terrain en attendant les bâtiments.
// Le web a le même dans js/view/scenery.js. Rien ici ne touche aux règles : tout se retire quand l'usine a besoin de la place.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Usine
{
    public sealed partial class World
    {
        // ------------------------------------------------------------ relief
        // Hors des terrains, de la route et des limites de la caméra.
        static readonly (double x, double z, double r, double h)[] Hills =
        {
            (-30, 67, 21, 5), (8, 74, 25, 7), (46, 66, 20, 5), (80, 30, 20, 5.5), (-105, 28, 20, 6), (-101, -12, 17, 4), (-70, 72, 24, 7),
            (-10, -76, 23, 6), (27, -72, 18, 4.5), (-46, -68, 15, 3.5), (104, 74, 32, 10), (-132, 74, 34, 11), (-22, 116, 36, 11), (52, 114, 32, 9),
            (-92, 122, 32, 9), (112, -44, 28, 7), (-128, -56, 28, 8), (8, -122, 36, 10), (-62, -118, 30, 8), (92, -112, 32, 9), (134, 14, 28, 9), (-158, 14, 30, 9)
        };
        static double Rise(double x, double z)
        {
            double y = 0;
            foreach (var q in Hills) { double d = Js.Hypot(x - q.x, z - q.z) / q.r; if (d < 1) y = Math.Max(y, q.h * (1 + Math.Cos(Math.PI * d)) / 2); }
            return y;
        }

        static readonly (double x, double z, double w, double d, string wall, string roof)[] Houses =
        {
            (-33, -39.6, 4.6, 3.8, "#fff4dc", "#c9563f"), (-24.5, -40.6, 3.8, 3.6, "#e9d3b4", "#4f7a94"), (22.5, -37.6, 4.4, 3.8, "#f6ecd9", "#8a5a3a"), (30.5, -39.4, 5, 4, "#dfe9ec", "#c9563f"),
            (-41.5, -43, 4.2, 3.8, "#f2dcc0", "#5b8a5a"), (37, -45.5, 4.2, 3.6, "#fff4dc", "#4f7a94")
        };
        static readonly (double x0, double z0, double x1, double z1, string a, string b)[] Fields =
        {
            (62, -24, 82, -10, "#d9b64c", "#c7a23c"), (62, -8, 82, 5, "#6aa84a", "#8cc25c"), (-104, 52, -88, 66, "#d9b64c", "#c7a23c")
        };
        // Étang dans le pré, là où viendront les Finitions et la Technologie.
        const double PondX = -3, PondZ = 28.5;

        void Country(Shape o)
        {
            foreach (var q in Hills) o.Hill(q.x, q.z, q.r, q.h, Tone.Rgb(Ground), Tone.Rgb(q.h > 6 ? "#9ccf6c" : "#8fca66"));
            foreach (var f in Fields)
            {
                int n = (int)Math.Round((f.z1 - f.z0) / 1.2); double w = (f.z1 - f.z0) / n;
                for (int k = 0; k < n; k++) o.Paint(k % 2 != 0 ? f.a : f.b, sway: .02).Box((f.x0 + f.x1) / 2, .02, f.z0 + (k + .5) * w, f.x1 - f.x0, k % 2 != 0 ? .34 : .14, w * .92, .05);
            }
            foreach (var h in Houses) House(o, h.x, h.z, h.w, h.d, h.wall, h.roof);
            // Ferme et silo, au bord des champs.
            House(o, 72, 10.5, 7.5, 5, "#c9563f", "#6b4a3a"); o.Paint("#dfe6ec", gloss: .6).Cylinder(78.4, 0, 11, 1.4, 5.4, 16).Sphere(78.4, 5.4, 11, 1.4, .9, 16, 0, Math.PI / 2);
            foreach (var (x, z) in Mills) { double y = Rise(x, z); o.Paint("#f4f6f5").Cylinder(x, y - .2, z, .42, 10.4, 12, .22).Box(x, y + 10, z - .1, .7, .6, 1.3, .15); }
            // Rochers et fleurs des champs.
            // Des chaos de quatre à sept blocs, et non un caillou de temps en temps.
            for (int k = 0; k < 40; k++)
            {
                double cx = -125 + Noise(k, 21) * 225, cz = -84 + Noise(k, 22) * 175; if (!Wild(cx, cz, 4) || Owner(cx, cz, 4.5) >= 0) continue;
                int n = 4 + (int)(Noise(k, 24) * 4);
                for (int j = 0; j < n; j++)
                {
                    double a = j * 2.4 + k, r = j == 0 ? 0 : .9 + j * .28, x = cx + Math.Cos(a) * r, z = cz + Math.Sin(a) * r, s = (j == 0 ? 1.25 : .45 + Noise(k, j + 60) * .45) * (.8 + Noise(k, 23) * .6);
                    o.Paint(j % 3 == 0 ? "#a7afb3" : j % 3 == 1 ? "#bcc3c5" : "#929ca1").Sphere(x, Rise(x, z) - .08, z, s, s * (.6 + Noise(j, k) * .35), 7);
                }
                o.Paint("#5fae54", sway: .15); for (int j = 0; j < 4; j++) o.Sphere(cx + Math.Cos(j * 1.7) * 2.3, Rise(cx, cz) + .1, cz + Math.Sin(j * 1.7) * 2.2, .4, .3, 6);
            }
        }
        static readonly (double x, double z)[] Mills = { (8, 74), (80, 30), (-70, 72) };

        static void House(Shape o, double x, double z, double w, double d, string wall, string roof)
        {
            o.At(x, 0, z).Paint(wall).Box(0, 0, 0, w, 2.3, d, .06).Paint(roof).Extrude(new[] { (-w / 2 - .35, 2.2), (w / 2 + .35, 2.2), (0.0, 2.2 + w * .36) }, d / 2 + .3, .06);
            o.Paint("#8a5a3a").Box(w * .22, 0, -d / 2, .8, 1.45, .1, .03).Paint(Glass, gloss: 1, glow: .1).Box(-w * .2, .8, -d / 2, .95, .8, .1, .03).Paint(White).Box(-w * .2, .72, -d / 2 - .02, 1.15, .1, .14, .02);
            o.Paint("#b9836a").Box(w * .26, 2.6, d * .15, .5, 1.5, .5, .04).Paint("#e4dccb").Slab(w * .22 - .5, -d / 2 - 2.2, w * .22 + .5, -d / 2, .01, .02, .1);
            o.Paint("#4f9e4a", sway: .15); for (int k = 0; k < 4; k++) o.Sphere(-w / 2 + .2 + k * .55, .22, -d / 2 - .5, .36, .32, 7);
            o.At();
        }

        // ------------------------------------------------------------ arbres
        // Bruit lisse, pour des bosquets d'une même essence plutôt qu'un semis uniforme.
        static double Soft(double x, double z)
        {
            double a = Math.Floor(x), b = Math.Floor(z), u = x - a, w = z - b; u = u * u * (3 - 2 * u); w = w * w * (3 - 2 * w);
            return (Noise(a, b) * (1 - u) + Noise(a + 1, b) * u) * (1 - w) + (Noise(a, b + 1) * (1 - u) + Noise(a + 1, b + 1) * u) * w;
        }
        int Owner(double x, double z, double margin)
        {
            for (int i = 0; i < site.zones.Length; i++) foreach (var l in site.zones[i].land) if (x > l[0] - margin && x < l[1] + margin && z > l[2] - margin && z < l[3] + margin) return i;
            return -1;
        }
        bool Wild(double x, double z, double r)
        {
            if (x > -46.5 && x < 47 && z > -35 && z < -5.5 || NearRoad(x, z)) return false;
            foreach (var h in Houses) if (Math.Abs(x - h.x) < h.w / 2 + 1 + r && z > h.z - 5 - r && z < h.z + h.d / 2 + 1 + r) return false;
            foreach (var f in Fields) if (x > f.x0 - r && x < f.x1 + r && z > f.z0 - r && z < f.z1 + r) return false;
            foreach (var (mx, mz) in Mills) if (Js.Hypot(x - mx, z - mz) < 2 + r) return false;
            return !(x > 66 - r && x < 81 + r && z > 7 - r && z < 14 + r) && Js.Hypot((x - PondX) / 7.4, (z - PondZ) / 5) > 1;
        }
        static readonly int[] Lone = { 0, 7, 4, 1, 6 };
        static double Mass(double x, double z) => Soft(x / 24 + 40, z / 24 + 11) * .68 + Soft(x / 8 + 3, z / 8 + 70) * .32;
        static readonly int[][] Groves = { new[] { 2, 2, 9, 2, 3 }, new[] { 0, 1, 0, 3, 5 }, new[] { 4, 4, 3, 0, 4 }, new[] { 6, 0, 3, 1, 7 }, new[] { 5, 1, 5, 3, 0 } };

        void Forest()
        {
            // Des forêts serrées, des lisières de buissons et de jeunes arbres, de vraies clairières avec un grand arbre seul.
            for (int a = 0; a < 98; a++) for (int b = 0; b < 90; b++)
            {
                double r = Noise(a, b), x = -165 + a * 3.2 + (Noise(b, a) - .5) * 2.2, z = -130 + b * 3.2 + (Noise(a + 9, b + 5) - .5) * 2.2;
                double mass = Mass(x, z); bool deep = mass > .505, edge = !deep && mass > .455;
                if (r < (deep ? .1 : edge ? .5 : .965) || !Wild(x, z, .6)) continue;
                int zone = Owner(x, z, 1.4); if (zone == 0) continue;
                if (edge) { bool low = Noise(a * 5, b * 3) < .6; trees.Add(new Tree { x = x, z = z, y = Rise(x, z), zone = zone, kind = low ? 3 : Noise(b, a * 2) < .5 ? 0 : 4, s = low ? .8 + r * .5 : .55 + r * .25, turn = r * Tau }); continue; }
                if (!deep) { trees.Add(new Tree { x = x, z = z, y = Rise(x, z), zone = zone, kind = Lone[(a + b) % Lone.Length], s = 1.35 + Noise(b, a) * .4, turn = r * Tau }); continue; }
                var grove = Groves[Math.Min(4, (int)(Soft(x / 21 + 7, z / 21 + 90) * 7.4 - 1.2 < 0 ? 0 : Soft(x / 21 + 7, z / 21 + 90) * 7.4 - 1.2))];
                trees.Add(new Tree { x = x, z = z, y = Rise(x, z), zone = zone, kind = grove[(int)(Noise(a * 3, b * 7) * 5)], s = 1.05 + Noise(b * 5, a) * .7, turn = r * Tau });
            }
        }

        // ------------------------------------------------------------ le pré, tant que le terrain n'est pas acheté
        Shape Meadow(int zones)
        {
            var o = new Shape();
            if (zones < 3)
            {
                (double, double, double)[] Ring(double k, double y) => Enumerable.Range(0, 22).Select(j => { double t = j / 22.0 * Tau, w = 1 + .1 * Math.Sin(t * 3 + 1); return (PondX + Math.Cos(t) * 6.2 * k * w, y, PondZ + Math.Sin(t) * 4 * k * w); }).ToArray();
                o.Paint("#d9cf9f").Face((0, 1, 0), Ring(1.1, .035)).Paint("#5fb6cf", gloss: 1).Face((0, 1, 0), Ring(1, .05)).Paint("#7cc9dc", gloss: 1).Face((0, 1, 0), Ring(.62, .06));
                for (int k = 0; k < 9; k++) { double t = k * .74 + .3, x = PondX + Math.Cos(t) * 6.4, z = PondZ + Math.Sin(t) * 4.2; o.Paint("#4f9e4a", sway: .5); for (int j = 0; j < 4; j++) o.Cylinder(x + j * .16, 0, z + j % 2 * .2, .045, .8 + j % 3 * .2, 5, .01, false); if (k % 3 == 0) o.Paint("#a7afb3").Sphere(x + .9, 0, z, .5, .36, 7); }
            }
            for (int k = 0; k < 120; k++)
            {
                double x = -78 + Noise(k, 31) * 134, z = -6 + Noise(k, 32) * 47; int own = Owner(x, z, .8); if (own >= 0 && own < zones || own < 0 || !Wild(x, z, .5)) continue;
                o.Paint(Petals[k % 4], sway: .2); for (int j = 0; j < 4; j++) o.Sphere(x + Noise(k, j + 40) * 1.3, .16, z + Noise(k, j + 50) * 1.3, .09, .09, 5);
            }
            // Panneau du prochain terrain : on y lit son nom, on le touche pour voir ce qu'il apporte.
            if (zones < site.zones.Length)
            {
                var p = Billboard(zones); double w = Wide(site.zones[zones].label);
                o.Paint("#8a5a3a").Box(p.x - w * .38, 0, p.z, .2, 2.9, .2, .03).Box(p.x + w * .38, 0, p.z, .2, 2.9, .2, .03).Paint("#0f7f78").Box(p.x, 1.45, p.z, w, 1.35, .18, .07).Paint(White).Box(p.x, 1.55, p.z - .08, w - .24, 1.13, .06, .03);
            }
            return o;
        }
        static double Wide(string label) => 2.6 + label.Length * .34;
        P2 Billboard(int zone) { var l = site.zones[zone].land[0]; return zone == 4 ? new P2(-40, 4.6) : new P2(zone == 3 ? -10 : (l[0] + l[1]) / 2 - (zone == 1 ? 11 : 0), l[2] + 2.4); }

        // ------------------------------------------------------------ parcelles et cour
        bool Lot(FactorySession g, int i) { var f = site.facilities[i]; return f.zone < g.state.zones && g.Level(i) == 0 && !g.Building(i); }
        double LotHalf(Facility f) => f.role == "batch" ? 9 : 4.6;
        // La prochaine station de la chaîne, celle dont le prix s'affiche sur sa parcelle.
        int NextStation(FactorySession g) { for (int i = 0; i < g.line; i++) if (g.Level(i) == 0 && !g.Building(i)) return i; return -1; }

        Shape Lots(FactorySession g)
        {
            var o = new Shape();
            for (int i = 0; i < site.facilities.Length; i++)
            {
                if (!Lot(g, i)) continue;
                var f = site.facilities[i]; double w = LotHalf(f), z0 = -1.3, z1 = 6.8; Color soft = Tone.Mix(f.color, Concrete, .72f), line = Tone.Mix(f.color, "#ffffff", .3f);
                o.At(f.x, 0, f.z).Paint(soft).Slab(-w, z0, w, z1, .062, .012, .5).Paint(line);
                for (double x = -w + .5; x < w - .6; x += 1.5) o.Box(x + .4, .07, z0 + .12, .8, .02, .12, .002).Box(x + .4, .07, z1 - .12, .8, .02, .12, .002);
                for (double z = z0 + .7; z < z1 - .8; z += 1.5) o.Box(-w + .12, .07, z + .4, .12, .02, .8, .002).Box(w - .12, .07, z + .4, .12, .02, .8, .002);
                // Matériaux livrés, aux couleurs de la station.
                o.Paint(f.color).Box(-w + 2.1, .07, 5.2, 3, 1.35, 1.5, .06).Paint(Tone.Mix(f.color, "#1c2430", .25f)); for (int k = 0; k < 6; k++) o.Box(-w + .95 + k * .46, .2, 4.43, .1, 1.1, .05, .01);
                for (int k = 0; k < 5; k++) o.Paint(k % 2 != 0 ? "#c78b4b" : "#b67c40").Box(w - 1.5 - k % 3 * .9 + k / 3 * .4, .07 + k / 3 * .62, 5.3 - k % 2 * .2, .8, .6, .8, .04);
                o.Paint(Steel); for (int k = 0; k < 4; k++) o.Box(.5, .07 + k * .14, 4.9 + k % 2 * .1, 2.2, .1, .5, .02);
                double sign = Math.Min(2 * w - .6, 3 + f.sign.Length * .3);
                o.Paint("#6b7682").Box(-sign * .36, .06, 2.4, .14, 2.3, .14, .02).Box(sign * .36, .06, 2.4, .14, 2.3, .14, .02).Paint(f.color).Box(0, 1.35, 2.4, sign, 1.06, .16, .06).Paint(White).Box(0, 1.44, 2.33, sign - .2, .88, .05, .02);
            }
            return o.At();
        }

        // Voitures parties avant l'ouverture d'un atelier : elles finissent leur ancien trajet, qui reste libre jusqu'à leur passage.
        static IEnumerable<Car> Late(FactorySession g) => g.state.cars.Where(c => c.phase == CarPhase.Flow && c.goal != g.NextGoal(c.from));
        string Works(FactorySession g) => string.Join(",", site.facilities.Select((f, i) => g.Slots(i) + "." + g.Level(i) + (g.Building(i) ? "b" : ""))) + "/" + g.state.zones;
        internal string YardKey(FactorySession g) => Works(g) + "/" + g.StallCount + (g.state.parkingAt != 0 ? "b" : "") + "/" + string.Join(",", Late(g).Select(c => c.from * 100 + c.goal).Distinct().OrderBy(k => k));
        // Tout ce qui roule aujourd'hui, pour ne rien poser sur une voie.
        List<Line> Ways(FactorySession g)
        {
            var L = g.layout; var lines = new List<Line> { L.Away };
            for (int i = 0; i < g.line; i++)
            {
                if (g.Level(i) == 0) continue;
                lines.Add(L.Route(i, g.NextGoal(i)));
                if (i != g.batch) for (int k = 0; k < g.Slots(i); k++) { lines.Add(L.Access(i, k)); lines.Add(L.Leave(i, k)); }
            }
            foreach (var c in Late(g)) lines.Add(L.Route(c.from, c.goal));
            int n = g.StallCount; lines.Add(L.ToStall(Math.Min(20, n) - 1)); lines.Add(L.FromStall(Math.Min(20, n) - 1)); if (n > 20) { lines.Add(L.ToStall(n - 1)); lines.Add(L.FromStall(n - 1)); }
            return lines;
        }

        // La cour : îlots plantés, conteneurs, palettes, pneus, là où il ne passe et ne se construit rien.
        internal Shape Yard(FactorySession g)
        {
            var o = new Shape(); const double Step = 4.3; var s = g.state;
            var ways = new HashSet<(int, int)>(); const double Cell = 1;
            foreach (var l in Ways(g)) for (double d = 0; d <= l.length; d += .5) { var p = l.Point(d); int a = (int)Math.Floor(p.x / Cell), b = (int)Math.Floor(p.z / Cell); for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++) ways.Add((a + i, b + j)); }
            var busy = new List<(double x0, double x1, double z0, double z1)>();
            void Busy(double x0, double x1, double z0, double z1) => busy.Add((x0, x1, z0, z1));
            for (int i = 0; i < site.facilities.Length; i++)
            {
                var f = site.facilities[i]; if (f.role != "station" || f.zone >= s.zones) continue;
                if (g.Level(i) == 0) Busy(f.x - 5, f.x + 5, f.z - 2, f.z + 8); else Busy(f.x - 5, f.x + 5, f.z - 2, f.z + g.Slots(i) * site.bay + 2.7 + g.Level(i) * .12);
            }
            int n = g.StallCount; Busy(-13, 1 + Math.Min(20, n) * site.parking.stall + (s.parkingAt != 0 ? 7 : 1.5), n > 20 ? -26 : -20.5, -6.4); Busy(-13, n > 20 ? 46 : -7, -26, -6.4);   // au-delà de 20 places, une deuxième rangée prend le bord de la route
            bool Free(double x, double z, double r)
            {
                foreach (var b in busy) if (x + r > b.x0 && x - r < b.x1 && z + r > b.z0 && z - r < b.z1) return false;
                for (double a = -r; a <= r + .01; a += r) for (double b = -r; b <= r + .01; b += r) if (ways.Contains(((int)Math.Floor((x + a) / Cell), (int)Math.Floor((z + b) / Cell)))) return false;
                return true;
            }
            var areas = new List<double[]> { new[] { 2.0, 45, -24.6, -7.4 }, new[] { -7.0, 2, -24.6, -20.3 } };
            for (int k = 0; k < s.zones && k < 4; k++) areas.AddRange(site.zones[k].land);
            areas.Add(new[] { -43.0, -27.2, -20.6, -7.4 }); if (s.zones > 4) areas.Add(new[] { -36.6, -20.6, -7.4, 42 });      // à l'ouest de l'accueil ; entre l'usine et le circuit
            foreach (var l in areas)
            {
                int nx = Math.Max(1, (int)((l[1] - l[0]) / Step)), nz = Math.Max(1, (int)((l[3] - l[2]) / Step)); double dx = (l[1] - l[0]) / nx, dz = (l[3] - l[2]) / nz;
                for (int a = 0; a < nx; a++) for (int b = 0; b < nz; b++)
                {
                    double x = l[0] + (a + .5) * dx, z = l[2] + (b + .5) * dz; int seed = (int)Math.Floor(x * 7) * 31 + (int)Math.Floor(z * 7); double pick = Noise(seed, 61);
                    if (dz < 3 || !Free(x, z, 1.75)) continue;
                    // Deux voisins ne se ressemblent jamais.
                    if (pick < .52) Island(o, x, z, Math.Abs(seed) * 4 + (a + 2 * b) % 4, 1.75); else if (pick < .92) Stock(o, x, z, Math.Abs(seed) * 5 + (2 * a + 3 * b) % 5);
                }
            }
            // Le parc a ses arbres : un alignement le long de la clôture, là où rien ne roule.
            int rank = 0; for (double x = 4.1; x < 1 + Math.Min(20, n) * site.parking.stall - 1; x += 4.2) { o.At(x, 0, -6.72).Paint(Kerb).Slab(-.6, -.42, .6, .42, .06, .1, .2).At(); Plant(o, x, -6.72, .78, rank++); }
            return o.At();
        }
        static readonly (string, string)[] Leaves = { ("#4fae52", "#6cc766"), ("#3d9c5a", "#5dbb72"), ("#e58cb0", "#f6b3cc"), ("#7dbb4a", "#9ad160") };
        static void Plant(Shape o, double x, double z, double s, int k)
        {
            var (low, high) = Leaves[k % Leaves.Length]; o.Paint("#8a5a3a").Cylinder(x, .06, z, .1 * s, 1.1 * s, 7, .07 * s, false).Paint(low, sway: .5).Sphere(x, 1.6 * s, z, .72 * s, .7 * s, 9).Paint(high, sway: .7).Sphere(x + .17 * s, 2.05 * s, z - .1 * s, .5 * s, .48 * s, 8);
        }
        // Le circuit dans son bois : rangs serrés derrière la tribune, bosquets aux quatre coins, buissons au pied.
        static void Glade(Shape o)
        {
            int k = 0;
            void Copse(double x0, double x1, double z0, double z1, double step)
            {
                for (double x = x0; x <= x1; x += step) for (double z = z0; z <= z1; z += step) { k++; double a = x + (Noise(k, 51) - .5) * step * .8, b = z + (Noise(k, 52) - .5) * step * .8; if (Noise(k, 53) < .12) continue; Plant(o, a, b, 1.25 + Noise(k, 54) * .8, Noise(k, 55) < .1 ? 2 : k % 2 == 0 ? 1 : k % 3 == 0 ? 3 : 0); if (k % 3 == 0) o.Paint("#5dba5a", sway: .2).Sphere(a + 1.1, .25, b - .9, .5, .36, 8); }
            }
            Copse(-80, -42, 35.4, 41, 2.5); Copse(-81, -78.6, 25, 33, 2.4); Copse(-42.5, -38, 27, 33, 2.4); Copse(-81, -79.4, 3.2, 8, 2.3); Copse(-41, -38.5, 3.4, 5.4, 2.3);
            Copse(-77, -66, -8, -1.5, 2.3); Copse(-58, -50, -11, -4.5, 2.2); Copse(-64, -61, -14, -11, 2.2);              // le pré entre le circuit et la route : deux bois et une clairière
        }
        static readonly string[] Boxes = { "#e5744c", "#2f7fc4", "#f0a02e", "#23a6a0", "#8a97a4", "#c9563f" };
        static void Island(Shape o, double x, double z, int seed, double r)
        {
            o.At(x, 0, z).Paint(Kerb).Slab(-r, -r, r, r, .06, .12, .7).Paint("#86c65f").Slab(-r + .16, -r + .16, r - .16, r - .16, .06, .15, .6);
            int k = Math.Abs(seed) % 4; double tall = 1.7 + Noise(seed, 3) * .8;
            if (k != 3) o.Paint("#8a5a3a").Cylinder(-.4, .2, .3, .13, tall * .6, 7, .09, false).Paint(k == 0 ? "#4fae52" : k == 1 ? "#f2a7bd" : "#8fc04a", sway: .5).Sphere(-.4, .2 + tall * .8, .3, .8, .78, 9).Paint(k == 0 ? "#66c25f" : k == 1 ? "#f9c3d2" : "#a9d15c", sway: .8).Sphere(-.2, .7 + tall * .8, .2, .55, .52, 8);
            else o.Paint("#a4643a").Box(-.2, .2, .2, 1.9, .12, .55, .03).Box(-.2, .42, .45, 1.9, .34, .08, .02).Paint(Dark).Box(-.95, .2, .2, .1, .22, .5, .01).Box(.55, .2, .2, .1, .22, .5, .01);
            o.Paint("#4f9e4a", sway: .15).Sphere(.85, .22, .7, .42, .36, 7).Sphere(1.0, .22, -.1, .34, .28, 7);
            for (int j = 0; j < 6; j++) o.Paint(Petals[(k + j / 3) % 4], sway: .15).Sphere(-1 + j * .36, .3, -.95 + j % 2 * .25, .11, .1, 6);
        }
        static void Stock(Shape o, double x, double z, int seed)
        {
            int kind = Math.Abs(seed) % 5; string tone = Boxes[Math.Abs(seed / 5) % Boxes.Length]; o.At(x, .06, z, (Noise(seed, 5) - .5) * .12);
            switch (kind)
            {
                case 0:                                                                                 // conteneurs
                    for (int k = 0; k < 2; k++)
                    {
                        string c = k == 0 ? tone : Boxes[(Math.Abs(seed / 5) + 2) % Boxes.Length]; double y = k * 1.4, dx = k * .25;
                        o.Paint(c).Box(dx, y, 0, 3.4, 1.38, 1.5, .05).Paint(Tone.Mix(c, "#1c2430", .22f)); for (int j = 0; j < 7; j++) o.Box(dx - 1.44 + j * .48, y + .12, -.76, .12, 1.12, .05, .01);
                    }
                    break;
                case 1:                                                                                 // pneus
                    for (int k = 0; k < 6; k++) for (int j = 0; j < 3 - k / 3; j++) { double tx = -1.1 + k % 3 * 1.1, tz = k / 3 * .95 - .4; o.Paint("#2b3440").Cylinder(tx, j * .3, tz, .46, .28, 12).Paint(j % 2 != 0 ? "#3d4856" : "#dfe6ec").Cylinder(tx, j * .3 + .28, tz, .22, .012, 10); }
                    break;
                case 2:                                                                                 // palettes de caisses
                    for (int k = 0; k < 2; k++) { double px = -.85 + k * 1.75; o.Paint("#b67c40").Box(px, 0, 0, 1.5, .16, 1.5, .02); for (int j = 0; j < 5; j++) o.Paint((j + k) % 2 != 0 ? "#d29a58" : "#c78b4b").Box(px - .36 + j % 2 * .72, .16 + j / 4 * .6, -.36 + j / 2 % 2 * .72, .68, .58, .68, .04); }
                    break;
                case 3:                                                                                 // bobines d'acier
                    for (int k = 0; k < 3; k++) o.Paint("#b9c4cd", gloss: .9).Roll(-1.15 + k * 1.15, .55, 0, .54, 1.1, 'z', 16).Paint("#5a6573").Roll(-1.15 + k * 1.15, .55, 0, .2, 1.12, 'z', 10);
                    o.Paint("#8a5a3a").Box(0, 0, -.45, 3.5, .1, .14, .01).Box(0, 0, .45, 3.5, .1, .14, .01);
                    break;
                default:                                                                                // râtelier de portières et chariot élévateur
                    o.Paint("#ffbe2e", gloss: .5).Box(-.7, .24, 0, 1.3, .6, .9, .1).Box(-1.05, .8, 0, .5, .3, .8, .06).Paint(Dark).Box(.02, .1, 0, .1, 1.7, .8, .02).Box(.45, .1, -.25, .8, .06, .12, .01).Box(.45, .1, .25, .8, .06, .12, .01);
                    foreach (double wx in new[] { -1.15, -.2 }) foreach (double wz in new[] { -.45, .45 }) o.Roll(wx, .2, wz, .2, .14);
                    o.Paint("#4a5663"); foreach (double px in new[] { -1.15, -.25 }) foreach (double pz in new[] { -.36, .36 }) o.Box(px, .8, pz, .06, .95, .06, .01); o.Paint("#ffbe2e").Box(-.7, 1.75, 0, 1.05, .07, .88, .02).Paint("#c78b4b").Box(.5, .17, 0, .8, .6, .8, .04);
                    break;
            }
        }
    }
}
