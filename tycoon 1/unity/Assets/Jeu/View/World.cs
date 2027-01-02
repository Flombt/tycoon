// Le monde : port de js/view/world.js. Lit la simulation, ne la modifie jamais.
// Un morceau de décor n'est reconstruit que lorsque l'usine change ; le reste bouge à chaque image.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Usine
{
    public sealed partial class World
    {
        const string Ground = "#7fc159", Concrete = "#d6cbb6", Kerb = "#f0eadc", Asphalt = "#5b6672", White = "#fffaf0", Dark = "#2b3440", Glass = "#7cc4e0", Cream = "#f6ecd9", Sand = "#e6d5b5", Steel = "#8a97a4", Gold = "#ffc233";
        const double RoadY = .1, Tau = Math.PI * 2;
        const int PARC = Layout.PARC;
        public const int Offer = -2, Nothing = -1, NextLand = -3;

        sealed class Tree { public double x, y, z, s, turn; public int zone, kind; }
        sealed class Grain { public double x, y, z, vx, vy, vz, g, s, life, age; public Color c; public bool chip; }
        struct Board { public double x, y, z, w, h; }
        public struct Stop { public double x, z; public string kind; }

        readonly Gl gl;
        readonly SiteSpec site;
        readonly Models m;
        readonly System.Random random = new System.Random();
        readonly Dictionary<string, Piece> chunks = new Dictionary<string, Piece>();
        readonly Dictionary<string, string> keys = new Dictionary<string, string>();
        public readonly Dictionary<string, double> ink = new Dictionary<string, double>();   // hauteur réelle des lettres, lue par l'épreuve
        readonly Dictionary<string, Board> boards = new Dictionary<string, Board>();
        readonly List<Grain> grains = new List<Grain>();
        readonly Color[] colors;
        readonly List<Tree> trees = new List<Tree>();
        readonly Line road;
        readonly Letters letters;
        readonly List<P2> plates = new List<P2>();
        Line loop;
        public IEnumerable<(string id, double x, double y, double z, double w, double h)> Plates => boards.Select(b => (b.Key, b.Value.x, b.Value.y, b.Value.z, b.Value.w, b.Value.h));
        string name;                                       // nom du lieu, sur le toit de l'accueil
        double crowd;                                      // longueur de la tribune, 0 tant qu'elle n'existe pas
        public readonly double[] depth;
        public Stop? offer;

        public World(Gl gl, SiteSpec site, Letters letters)
        {
            this.gl = gl; this.site = site; this.letters = letters;
            m = new Models(gl);
            colors = site.facilities.Select(f => Tone.Rgb(f.color)).ToArray();
            depth = new double[site.facilities.Length];
            road = Line.Rounded(9, new P2(62, -86), new P2(56, -48), new P2(38, -30), new P2(-61, -30), new P2(-81.6, -47), new P2(-88, -86));
            Forest();
        }

        static double Mod(double a, double n) => (a % n + n) % n;
        static double Noise(double a, double b) { double s = Math.Sin(a * 127.1 + b * 311.7) * 43758.5453; return s - Math.Floor(s); }
        double Any() => random.NextDouble();

        // ------------------------------------------------------------ décor fixe
        bool Chunk(string name, string key, Func<Shape> make)
        {
            if (keys.TryGetValue(name, out var old) && old == key) return false;
            keys[name] = key;
            if (chunks.TryGetValue(name, out var p)) { gl.Free(p); chunks.Remove(name); }
            var shape = make();
            if (shape != null) chunks[name] = gl.Upload(shape);
            return true;
        }
        void Sync(FactorySession g)
        {
            var s = g.state;
            bool changed = Chunk("nature", "1", Nature);
            changed |= Chunk("land", s.zones.ToString(), () => Land(s.zones));
            changed |= Chunk("meadow", s.zones.ToString(), () => Meadow(s.zones));
            string works = Works(g);
            changed |= Chunk("lots", works, () => Lots(g));
            changed |= Chunk("yard", YardKey(g), () => Yard(g));
            changed |= Chunk("lanes", string.Join(",", site.facilities.Select((f, i) => g.Slots(i))) + "/" + g.StallCount, () => Lanes(g));
            changed |= Chunk("parc", g.StallCount.ToString(), () => Parc(g.StallCount, s.parkingLevel));
            for (int i = 0; i < site.facilities.Length; i++)
            {
                var f = site.facilities[i]; var st = s.facilities[i]; int slots = g.Slots(i);
                depth[i] = f.role == "station" ? slots * site.bay - .95 : 0;
                changed |= Chunk("f" + i, st.level + "." + st.fare, () => st.level == 0 ? null : f.role == "showroom" ? Showroom(f, slots, st.level, st.fare) : f.role == "batch" ? Circuit(f, slots, st.level, st.fare) : Station(f, slots, st.level, st.fare));
            }
            string called = (string.IsNullOrWhiteSpace(s.name) ? site.title : s.name.Trim()).ToUpperInvariant(); changed |= called != name; name = called;
            if (changed) { gl.fixedPieces = chunks.Values.ToList(); Signs(g); }
        }

        Shape Nature()
        {
            var o = new Shape().Paint(Ground).Flat((-230, 0, -210), (210, 0, -210), (210, 0, 210), (-230, 0, 210));
            for (int k = 0; k < 90; k++) o.Paint(k % 2 != 0 ? "#8ac963" : "#77b952").Disc(-105 + Noise(k, 1) * 190, .008 + k * .0002, -70 + Noise(k, 2) * 135, 2.5 + Noise(k, 3) * 5, 22);
            Country(o);
            // Route, trottoir, passage vers la station de métro.
            o.Paint("#e4dccb").Ribbon(road, 8.2, .03).Paint(Asphalt).Ribbon(road, 6.4, .045).Paint(White).Dashes(road, .13, .055, 1.6, 1.7);
            o.Paint("#e4dccb").Slab(-14, -36.2, 18, -30, .02, .01, 1.6).Paint(Asphalt).Slab(-13, -35.6, 17, -31, .02, .018, 1.4);
            o.Paint(Concrete).Slab(-44, -26.4, 45, -7, 0, .06, 1.4).Paint(Asphalt).Slab(-34, -27.8, -20, -25.9, .05, .02, .5);
            o.Paint("#e9e1d1").Slab(-41, -25.2, -12.9, -21.9, .06, .012, .5);
            o.Paint(Asphalt).Slab(-11.8, -27.6, -9, -24, .02, .05, .1);
            for (int k = 0; k < 6; k++) o.Paint(White).Slab(-30 + k * .75, -26.3, -29.6 + k * .75, -25.4, .06, .02, .05);
            // Entrée de métro : les clients en sortent, et y retournent sans voiture s'ils n'ont rien acheté.
            o.At(-39.4, .06, -23.6).Paint("#cfc6b4").Box(0, 0, 0, 3.2, .12, 3.4, .05).Paint("#39424e").Box(.35, .1, 0, 2.2, .05, 2.4, .02).Paint("#0f7f78").Box(-1.35, .1, 0, .16, 2.3, 3.1, .05);
            foreach (double z in new[] { -1.45, 1.45 }) o.Paint("#0f7f78").Box(.1, .1, z, 2.8, .75, .14, .05).Box(1.35, .1, z, .13, 2.3, .13, .03);
            o.Paint("#ffbe2e").Box(0, 2.35, 0, 3.2, .16, 3.4, .07).Paint(Glass, gloss: 1).Box(0, 2.5, 0, 2.6, .05, 2.8, .02);
            for (int k = 0; k < 4; k++) o.Paint("#5a6573").Box(-.5 + k * .45, .1 + k * .02, 0, .1, .06, 2.3, .01);
            o.At(-27, .06, -24.3).Paint(Dark).Cylinder(1.9, 0, -1, .05, 2, 8).Paint("#ff9f2e").Box(1.9, 1.7, -1, .5, .5, .08, .04);
            o.At();
            for (int k = 0; k < 9; k++) Lamp(o, -35 + k * 9.6, -26);
            return o;
        }
        static void Lamp(Shape o, double x, double z) => o.Paint("#4a5663").Cylinder(x, .06, z, .06, 2.9, 7, .04).Box(x, 2.92, z + .22, .1, .07, .7, .03).Paint("#fff3c4", glow: .7).Box(x, 2.87, z + .42, .16, .06, .28, .02);
        static readonly string[] Petals = { "#ff7aa8", "#ffd23f", "#ffffff", "#ff7a5c" };
        static void Planter(Shape o, double x, double y, double z, double w = 1.2, int tone = 0)
        {
            o.Paint("#c98a5a").Box(x, y, z, w, .26, .42, .06).Paint("#5dba5a", sway: .15).Sphere(x - w * .25, y + .34, z, .27, .22, 8).Sphere(x + w * .22, y + .34, z, .3, .24, 8);
            o.Paint(Petals[tone % 4], sway: .15);
            for (int k = 0; k < 4; k++) o.Sphere(x - w * .34 + k * w * .23, y + .52 - k % 2 * .06, z - .1 + k % 3 * .06, .07, .06, 6);
        }

        Shape Land(int zones)
        {
            var o = new Shape();
            for (int i = 0; i < zones; i++) for (int k = 0; k < site.zones[i].land.Length; k++)
            {
                var l = site.zones[i].land[k]; double x0 = l[0], x1 = l[1], z0 = l[2], z1 = l[3];
                if (i == 4 && k == 0) x0 = -37;                                    // le circuit garde sa pelouse
                o.Paint(Concrete).Slab(x0, z0, x1, z1, 0, .06, .01).Paint("#cabfa9");
                for (double x = Math.Ceiling(x0 / 4) * 4; x < x1 - .5; x += 4) if (x > x0 + .5) o.Flat((x - .03, .063, z0 + .6), (x + .03, .063, z0 + .6), (x + .03, .063, z1 - .6), (x - .03, .063, z1 - .6));
            }
            return o;
        }

        // Seules les voies utilisées existent.
        Shape Lanes(FactorySession g)
        {
            var L = g.layout; var lines = new List<Line>(); var wide = new List<Line>(); var open = new List<int>();
            for (int i = 0; i < g.line; i++) if (g.Level(i) != 0) open.Add(i);
            foreach (int i in open)
            {
                lines.Add(L.Route(i, g.NextGoal(i)));
                if (i == g.batch) { lines.Add(new Line(L.Entry(i), new P2(-58, 24))); lines.Add(new Line(new P2(-52, 6), L.Exit(i))); continue; }
                for (int k = 0; k < g.Slots(i); k++) { if (i != 0) lines.Add(L.Access(i, k)); lines.Add(L.Leave(i, k)); }
            }
            int n = g.StallCount, north = Math.Min(20, n) - 1;
            var ends = new List<int> { 0, north }; if (n > 20) { ends.Add(20); ends.Add(n - 1); }
            foreach (int k in ends) { lines.Add(L.ToStall(k)); lines.Add(L.FromStall(k)); }
            for (int k = 0; k < n; k++) { double x = L.Stall(k).x; wide.Add(new Line(new P2(x, k < 20 ? Layout.Plan.arrive : Layout.Plan.south), new P2(x, Layout.Plan.depart))); }
            lines.Add(L.Away.Slice(0, 13));
            var o = new Shape();
            o.Paint(Kerb); foreach (var l in lines) o.Ribbon(l, 1.86, .072); foreach (var l in wide) o.Ribbon(l, 1.95, .072);
            o.Paint(Asphalt); foreach (var l in lines) o.Ribbon(l, 1.52, .084); foreach (var l in wide) o.Ribbon(l, 1.97, .084);
            o.Paint("#8794a1");
            foreach (var l in open.Select(i => L.Route(i, g.NextGoal(i))).Concat(new[] { L.ToStall(north), L.FromStall(north) }))
                for (double d = 2; d < l.length - 1; d += 4.6)
                {
                    var q = l.Point(d); var a = l.Dir(d, .3);
                    (double, double, double) P(double f, double s) => (q.x + a.x * f - a.z * s, .092, q.z + a.z * f + a.x * s);
                    o.Flat(P(.34, 0), P(-.14, .34), P(-.02, 0)).Flat(P(.34, 0), P(-.02, 0), P(-.14, -.34));
                }
            return o;
        }

        Shape Parc(int n, int level)
        {
            var o = new Shape(); double L = site.parking.stall; int north = Math.Min(20, n);
            void Row(int count, double z, int up)
            {
                o.Paint("#cfd8de");
                for (int k = 0; k <= count; k++) o.Box(1 + (k - .5) * L, .085, z, .07, .012, 2.5, .002);
                for (int k = 0; k < count; k++) o.Box(1 + k * L, .085, z + up * 1.25, L, .012, .07, .002);
            }
            Row(north, -12.5, -1);
            if (n > 20) Row(n - 20, -19.5, 1);
            double end = 1 + (north - .5) * L;
            // Clôture basse, bornes et lampadaires : le parc se lit de loin.
            for (double x = 0; x <= end; x += 3.9) { o.Paint("#4a5663").Cylinder(x, .06, -7.55, .05, .5, 6); if (x + 3.9 <= end) o.Paint("#ffbe2e").Beam((x, .46, -7.55), (x + 3.9, .46, -7.55), .06); }
            for (double x = 3; x < end; x += 9.75) Lamp(o, x + .92, -14.6);
            if (level >= 3) for (int k = 0; k < Math.Min(5, level); k++) Planter(o, Math.Min(end, 2 + k * 4.2), .06, -7, 1.3, k);
            // Guérite et portique d'entrée.
            o.Paint("#0f7f78").Box(-7.1, .06, -7.2, 1.3, 1.5, 1.2, .1).Paint(Glass, gloss: 1).Box(-7.1, .75, -7.78, 1, .55, .08, .03).Paint(White).Box(-7.1, 1.56, -7.2, 1.6, .14, 1.5, .06);
            o.Paint("#ffbe2e").Box(-6.1, .06, -8, .18, 2.7, .18, .04).Box(-3.9, .06, -8, .18, 2.7, .18, .04).Paint("#0f7f78").Box(-5, 2.35, -8, 3.2, .74, .2, .08);
            if (level >= 7) o.Paint(Steel).Cylinder(end + .3, .06, -9.8, .09, 4, 8).Paint(Gold, glow: .3).Sphere(end + .3, 4.2, -9.8, .24, .24, 10);
            return o;
        }

        // Une station : une travée équipée par poste, et une halle derrière qui recule et grandit avec le niveau.
        Shape Station(Facility f, int slots, int level, int fare)
        {
            var o = new Shape().At(f.x, 0, f.z); double bay = site.bay, back = slots * bay - .95;
            Color soft = Tone.Mix(f.color, "#ffffff", .72f), deep = Tone.Mix(f.color, "#1c2430", .35f);
            for (int k = 0; k < slots; k++)
            {
                double z = k * bay;
                o.Paint(soft).Box(0, .06, z, 5.2, .035, 1.9, .015).Paint(Tone.Mix(f.color, "#ffffff", .25f));
                foreach (double x in new[] { -2.5, 2.5 }) o.Box(x, .062, z, .1, .036, 1.9, .01);
                Bench(o, f, 0, .06, z);
            }
            // Halle
            double h = 2.1 + level * .26, w = 8.7, d = 2.7 + level * .12, zc = back + .2 + d / 2;
            o.Paint(Cream).Box(0, .06, zc, w, h, d, .1).Paint(f.color).Box(0, .06, zc, w + .1, .5, d + .1, .06).Box(0, h - .16, zc, w + .16, .26, d + .16, .06);
            o.Paint(Sand); for (int k = 0; k <= 4; k++) o.Box(-w / 2 + .18 + k * (w - .36) / 4, .5, back + .19, .3, h - .66, .09, .02); foreach (double sx in new[] { -1, 1 }) for (int k = 0; k < 2; k++) o.Box(sx * w / 2, .5, zc - d / 4 + k * d / 2, .09, h - .66, .34, .02);
            int teeth = level >= 4 ? 5 : level >= 2 ? 4 : 3; double tw = (w - .3) / teeth, th = .62 + level * .1; bool flip = f.dir > 0;
            for (int k = 0; k < teeth; k++)
            {
                double x = -w / 2 + .15 + k * tw;
                var p = flip ? new[] { (x, h + .06), (x + tw, h + .06), (x + tw, h + .1), (x + .12, h + th) } : new[] { (x, h + .06), (x + tw, h + .06), (x + tw - .12, h + th), (x, h + .1) };
                o.Paint(k % 2 == 0 ? Tone.Mix(f.color, "#ffffff", .12f) : Tone.Mix(f.color, "#1c2430", .1f)).Extrude(p, d / 2 - .1, .04, zc);
                o.Paint(Glass, gloss: 1, glow: .08).Box(flip ? x + .02 : x + tw - .02, h + .2, zc, .06, th - .3, d - .7, .02);
            }
            // Portes et vitres de façade
            int doors = level >= 3 ? 3 : 2;
            for (int k = 0; k < doors; k++)
            {
                double x = (k - (doors - 1) / 2.0) * 2.55;
                o.Paint(deep).Box(x, .06, back + .2, 1.75, 1.35, .1, .04).Paint(Steel); for (int j = 0; j < 4; j++) o.Box(x, .16 + j * .29, back + .15, 1.55, .2, .05, .02);
            }
            double sign = f.sign.Length * .12;
            o.Paint(f.color).Box(0, h - .9, back + .08, 5.6 + sign, 1.2, .22, .08).Paint(White).Box(0, h - .82, back - .03, 5.4 + sign, 1.04, .04, .02);
            boards[f.id] = new Board { x = f.x, y = h - .3, z = f.z + back - .07, w = 5.1 + sign, h = .92 };
            Crown(o, f, level, w, h, zc);
            for (int k = 0; k < fare - 1; k++) Planter(o, -3.6 + k * 2.4, .06, -1.75, 1.25, k);
            if (fare > 4) foreach (double x in new[] { -4.35, 4.35 }) o.Paint(Gold, gloss: 1).Cylinder(x, .06, back - .1, .07, 2.4, 8).Sphere(x, 2.56, back - .1, .16, .16, 10);
            return o;
        }

        static readonly string[] Pots = { "#e5383b", "#ffd23f", "#2f80ed", "#3fb96f", "#f06ba8" };
        // Ce que chaque métier pose sur le toit : on reconnaît la halle sans lire l'enseigne.
        static void Crown(Shape o, Facility f, int level, double w, double h, double z)
        {
            double top = h + .5;
            switch (f.id)
            {
                case "chassis": for (int k = 0; k < Math.Min(3, level); k++) { double x = -3.4 + k * .95, r = .27, t = 1.7 + k * .25; o.Paint("#c7bda9").Cylinder(x, h, z + .4, r, t, 12, r * .85).Paint(f.color).Cylinder(x, h + t - .3, z + .4, r * .95, .2, 12); } break;
                case "moteurs": for (int k = 0; k < (level > 2 ? 2 : 1); k++) o.Paint(Steel, gloss: .8).Roll(2.2 - k * 2.6, top + .55, z, .52, 1.6, 'x', 16).Paint("#e07b2a").Roll(2.2 - k * 2.6, top + .55, z, .55, .2, 'x', 16); break;
                case "carrosserie": for (int k = 0; k < (level > 3 ? 3 : 2); k++) o.Paint(Steel).Box(-2.8 + k * 2.6, top, z, 1.3, .7, 1.2, .1).Paint(Dark).Disc(-2.8 + k * 2.6, top + .71, z, .42, 14); break;
                case "peinture": for (int k = 0; k < Math.Min(5, level + 1); k++) o.Paint("#eef2f5", gloss: .6).Cylinder(-3.2 + k * 1.55, h, z, .5, 1.35, 14).Paint(Pots[k], gloss: .8).Cylinder(-3.2 + k * 1.55, h + .75, z, .53, .4, 14).Sphere(-3.2 + k * 1.55, h + 1.33, z, .5, .18, 14); break;
                case "habitacle": o.Paint("#a4643a").Box(-2.4, top - .1, z, 1.7, .4, 1.3, .15).Box(-3.1, top + .1, z, .36, 1.2, 1.3, .15).Paint("#c98a5a").Box(-2.3, top + .28, z, 1.3, .16, 1.1, .07); if (level > 2) o.Paint(Steel).Box(2.2, top, z, 1.4, .6, 1.2, .1); break;
                case "vitrages": for (int k = 0; k < Math.Min(4, level); k++) o.Paint("#8fd3e8", gloss: 1, glow: .12).Box(-2.8 + k * 1.3, top - .1, z, .09, 1.35, 1.7, .03).Paint(Dark).Box(-2.8 + k * 1.3, top - .14, z, .3, .16, 1.8, .03); break;
                case "electronique": o.Paint(Steel).Cylinder(-2.6, h, z, .08, 2, 8).Paint(White, gloss: .5).Sphere(-2.6, h + 2, z, .75, .32, 16, Math.PI / 2).Paint("#7fe3ff", glow: .9).Sphere(-2.6, h + 2.32, z, .13, .13, 8); for (int k = 0; k < level; k++) o.Paint("#1f3f74", gloss: 1).Box(-.6 + k * .95, top + .1, z, .8, .08, 1.5, .02); break;
                case "controle": o.Paint("#ffffff").Box(-2.4, top - .2, z, 1.8, 1.2, 1.5, .12).Paint(Glass, gloss: 1).Box(-2.4, top + .3, z, 1.86, .45, 1.56, .04).Paint("#2c9b5b", glow: .3).Beam((1.2, top + .7, z - .9), (1.8, top + .2, z - .9), .24).Beam((1.8, top + .2, z - .9), (2.9, top + 1.35, z - .9), .24); break;
                case "soufflerie": o.Paint("#eef4f8", gloss: .5).Roll(-2, top + .75, z, 1.0, 2.2, 'x', 20).Paint("#3b8fd9").Roll(-2, top + .75, z, 1.05, .3, 'x', 20).Roll(-3, top + .75, z, 1.05, .2, 'x', 20).Paint(Dark).Roll(-3.12, top + .75, z, .8, .02, 'x', 20); break;
            }
            if (level >= 5) o.Paint(Steel).Cylinder(w / 2 - .5, h, z, .05, 2.6, 7).Paint(Gold, gloss: 1).Sphere(w / 2 - .5, h + 2.65, z, .12, .12, 8).Paint(f.color, sway: .6).Box(w / 2 - 1.1, h + 1.75, z, 1.1, .7, .04, .01);
        }

        // L'équipement fixe d'un poste. Les parties mobiles sont dans Work().
        static void Bench(Shape o, Facility f, double x, double y, double z)
        {
            void Gantry(string color, double h, params double[] xs) { const double w = 1.02; foreach (double gx in xs) o.Paint(color).Box(gx, y, z - w, .13, h, .13, .03).Box(gx, y, z + w, .13, h, .13, .03).Box(gx, y + h - .06, z, .15, .14, w * 2 + .13, .03); }
            switch (f.id)
            {
                case "moteurs": Gantry("#f0a02e", 2.0, -.75, 1.05); o.Paint(Steel).Box(.15, y + 1.98, z, 2.1, .12, .16, .03); break;
                case "peinture": Gantry("#ffffff", 1.85, -1.55, 0, 1.55); o.Paint("#f7d9ec", gloss: 1).Box(0, y + 1.83, z + .5, 3.2, .06, 1.0, .02).Paint("#c04a9b").Box(0, y, z + 1.06, 3.2, .5, .07, .03); break;
                case "habitacle": Gantry("#a4643a", 1.95, -1.2); o.Paint("#d9a06b").Box(1.55, y, z + 1.08, 1.0, .5, .5, .06).Paint("#7a4a2b").Box(1.55, y + .5, z + 1.08, .5, .2, .36, .06); break;
                case "vitrages": for (int j = 0; j < 3; j++) o.Paint("#8fd3e8", gloss: 1, glow: .1).Box(1.35 + j * .17, y + .1, z + 1.12, .04, .82, .66, .01); o.Paint(Dark).Box(1.5, y, z + 1.12, .7, .12, .74, .03); break;
                case "electronique": Gantry("#6a5bd0", 1.7, 0); foreach (double q in new[] { -1.5, 1.5 }) o.Paint(Dark).Box(q, y, z + 1.08, .08, .8, .08, .02).Box(q, y + .75, z + 1.08, .72, .48, .08, .03).Paint("#7fe3ff", glow: .8).Box(q, y + .8, z + 1.03, .6, .37, .02, .005); break;
                case "controle": foreach (double q in new[] { -1.3, 0, 1.3 }) o.Paint("#ffffff").Box(q, y, z - 1.0, .16, 1.75, .12, .03).Box(q, y, z + 1.0, .16, 1.75, .12, .03).Box(q, y + 1.7, z, .16, .1, 2.1, .03).Paint("#fdffe8", glow: .9).Box(q, y + 1.66, z, .1, .04, 1.8, .01); break;
                case "soufflerie": o.Paint("#3b8fd9").Roll(0, y + 1.02, z + 1.22, 1.04, .2, 'z', 24, false).Paint("#234f7a").Roll(0, y + 1.02, z + 1.3, .98, .02, 'z', 24).Paint("#3b8fd9").Box(-.8, y, z + 1.22, .2, .35, .3, .04).Box(.8, y, z + 1.22, .2, .35, .3, .04); break;
                default: o.Paint(Steel).Box(0, y, z + 1.18, 2.9, .1, .36, .03); break;
            }
        }

        Shape Showroom(Facility f, int desks, int level, int fare)
        {
            var o = new Shape().At(f.x, .06, f.z); string t = f.color; const double w = 13, front = -3.5, back = 4.4; double h = 2.9 + level * .16;
            o.Paint("#f7f1e3").Slab(-w / 2, front, w / 2, back, 0, .03, .4).Paint(Tone.Mix(t, "#ffffff", .72f)).Slab(-w / 2 + .5, front + .5, w / 2 - .5, back - .3, .03, .004, .3);
            o.Paint("#e8c46e").Slab(-.85, front - 1.9, .85, front + 2.6, .034, .006, .1);                             // tapis vers les guichets
            // Un vrai bâtiment, ouvert comme une maison de poupée : quatre murs, une entrée, une sortie, un toit en volume sur le salon.
            o.Paint(Cream).Box(0, 0, back, w, h, .3, .08).Paint(t).Box(0, 0, back - .06, w + .1, .4, .34, .05);
            o.Paint(Glass, gloss: 1, glow: .1); for (int k = 0; k < 6; k++) o.Box(-5.3 + k * 2.12, .55, back - .17, 1.85, h - 1.7, .06, .03);
            o.Paint(White).Box(0, h, back - .7, w + .7, .2, 2.2, .09).Paint(t).Box(0, h + .02, back - 1.82, w + .8, .3, .16, .06);
            o.Paint(Tone.Mix(t, "#ffffff", .1f)).Frustum(0, h + .2, back - .62, w + .5, 2.0, 1.15, w - 1.6, .5, 0).Paint(Tone.Mix(t, "#1c2430", .22f)); for (int k = 0; k < 7; k++) o.Beam((-5.4 + k * 1.8, h + 1.34, back - .62), (-6 + k * 2, h + .24, back + .36), .09);
            o.Paint(White).Box(0, h + 1.33, back - .62, w - 1.4, .1, .62, .04);
            // Murs de côté : pleins en bas, vitrés en haut, deux teintes. À l'est, la porte par où l'on rejoint sa voiture.
            void Wall(double x, double z0, double z1)
            {
                double zc = (z0 + z1) / 2, d = z1 - z0; o.Paint(Cream).Box(x, 0, zc, .18, 1.0, d, .04).Paint(Sand).Box(x, 0, zc, .22, .34, d + .02, .03).Paint(Glass, gloss: 1, glow: .08).Box(x, 1, zc, .07, h - 1.3, d - .1, .02).Paint(t).Box(x, h - .32, zc, .2, .32, d, .04);
                foreach (double z in new[] { z0, z1 }) o.Paint(White).Box(x, 0, z, .24, h, .2, .05);
            }
            const double side = w / 2 - .1; Wall(-side, front + .1, -.2); Wall(-side, -.2, back - .1); Wall(side, front + .1, -2.45); Wall(side, -.75, back - .1);
            o.Paint(t).Box(side, 2.1, -1.6, .26, h - 2.1, 1.7, .05);
            // Façade : muret et vitrine basse, pour voir les guichets, et le portique d'entrée avec l'enseigne.
            foreach (int e in new[] { -1, 1 })
            {
                double xc = e * (w / 2 + 1.5) / 2, half = w / 2 - 1.5; o.Paint(Cream).Box(xc, 0, front + .1, half, .5, .18, .04).Paint(Sand).Box(xc, 0, front + .08, half, .2, .22, .03).Paint(Glass, gloss: 1, glow: .08).Box(xc, .5, front + .1, half - .1, .42, .06, .02).Paint(White).Box(xc, .9, front + .1, half, .08, .14, .02);
                o.Paint(t).Box(e * 1.5, 0, front + .1, .26, 2.5, .3, .05).Paint("#e8c46e").Box(e * 1.5, 0, front + .1, .34, .24, .38, .04);
                if (level >= 2) o.Paint(Dark).Box(e * 1.5, 1.7, front - .12, .1, .24, .14, .03).Paint("#fff3c4", glow: .9).Sphere(e * 1.5, 1.66, front - .16, .1, .12, 8);
            }
            const double sw = 6.9; o.Paint(t).Box(0, 2.42, front + .1, sw + .2, 1.18, .3, .08).Paint(White).Box(0, 2.49, front - .06, sw, 1.04, .04, .02);
            boards[f.id] = new Board { x = f.x, y = .06 + 3.01, z = f.z + front - .1, w = sw - .3, h = .92 };
            // Le nom du lieu, sur le toit : c'est lui qu'on lit d'abord.
            const double nw = 10.4; foreach (double x in new[] { -3.6, 3.6 }) o.Paint(Steel).Box(x, h + .2, back - 1.3, .12, .5, .12, .02);
            o.Paint("#ffbe2e").Box(0, h + .42, back - 1.5, nw + .24, 1.42, .2, .1).Paint("#123f4a").Box(0, h + .53, back - 1.62, nw, 1.2, .04, .03);
            boards["lieu"] = new Board { x = f.x, y = .06 + h + 1.13, z = f.z + back - 1.66, w = nw - .5, h = 1.02 };
            for (int j = 0; j < desks; j++)
            {
                double x = -24.6 + j * 2 - f.x;
                o.Paint("#ffffff").Box(x, .03, .55, 1.5, .62, .5, .1).Paint(t).Box(x, .1, .29, 1.3, .4, .05, .02).Paint("#e8c46e").Box(x, .64, .55, 1.6, .06, .6, .03).Paint(Dark).Box(x + .35, .7, .62, .34, .26, .04, .02).Paint("#7fe3ff", glow: .6).Box(x + .35, .73, .65, .28, .2, .01, .002);
            }
            // Plateaux d'exposition : un de plus par niveau, les voitures sont posées par Salon().
            plates.Clear();
            for (int k = 0; k < Math.Min(4, level); k++) { double x = -4.6 + k * 3.05; plates.Add(new P2(f.x + x, f.z + 2.75)); o.Paint(Steel).Cylinder(x, .03, 2.75, 1.32, .14, 30).Paint(White, gloss: .8).Cylinder(x, .17, 2.75, 1.24, .04, 30).Paint(Gold, glow: .35).Cylinder(x, .12, 2.75, 1.34, .03, 30, 1.34, false); }
            for (int k = 0; k < fare - 1; k++) Planter(o, k < 2 ? -5.6 + k * 1.7 : 3.9 + (k - 2) * 1.7, 0, front + .1, 1.3, k + 1);
            if (level >= 3) foreach (double x in new[] { -w / 2 - .05, w / 2 + .05 }) o.Paint(Steel).Cylinder(x, 0, front + .4, .06, 4.2, 8).Paint(t, sway: .5).Box(x + .42, 2.5, front + .4, .75, 1.6, .05, .02).Paint(Gold).Sphere(x, 4.25, front + .4, .13, .13, 8);
            if (level >= 4) foreach (double x in new[] { -5.9, 5.9 }) o.Paint(Glass, gloss: 1, glow: .15).Sphere(x, h + .35, back - .9, .55, .6, 12, 0, Math.PI / 2);
            if (level >= 5) o.Paint(Gold, gloss: 1).Box(0, h + 1.86, back - 1.5, nw + .4, .12, .3, .05).Sphere(0, h + 2.2, back - 1.5, .28, .28, 14);
            return o;
        }

        Shape Circuit(Facility f, int slots, int level, int fare)
        {
            var o = new Shape();
            o.Paint("#f2f2ec").Ribbon(loop, 3.7, .07).Paint("#4c5661").Ribbon(loop, 3.2, .084);
            foreach (int side in new[] { 1, -1 })
            {
                int k = 0;
                for (double d = 0; d < loop.length - .5; d += 1, k++)                                       // vibreurs
                {
                    var q = loop.Point(d + .5); var r = loop.Dir(d + .5, .5); double x = q.x, z = q.z, a = r.x, b = r.z, e = side * 1.72;
                    if (Math.Max(Math.Abs(a), Math.Abs(b)) > .985 && level < 2) continue;
                    o.Paint(k % 2 != 0 ? "#e5383b" : "#ffffff").Flat((x - b * (e - .16) - a * .52, .095, z + a * (e - .16) - b * .52), (x - b * (e + .16) - a * .52, .095, z + a * (e + .16) - b * .52), (x - b * (e + .16) + a * .52, .095, z + a * (e + .16) + b * .52), (x - b * (e - .16) + a * .52, .095, z + a * (e - .16) + b * .52));
                }
            }
            for (int k = 0; k < slots; k++) { double d = 26 - k * site.grid + 1.35; var q = loop.Point(d); var r = loop.Dir(d); o.Paint("#ffffff").Beam((q.x - r.z * .8, .1, q.z + r.x * .8), (q.x + r.z * .8, .1, q.z - r.x * .8), .07); }
            var (gx, gz) = loop.Point(28.2);
            for (int i = 0; i < 8; i++) for (int j = 0; j < 2; j++) o.Paint((i + j) % 2 != 0 ? "#ffffff" : "#20262e").Box(gx - 1.4 + i * .4, .088, gz - .2 + j * .4, .4, .012, .4, .001);
            o.Paint("#d8433b").Box(gx - 2.1, .06, gz, .3, 3.6, .3, .06).Box(gx + 2.1, .06, gz, .3, 3.6, .3, .06).Box(gx, 3.2, gz, 4.8, .9, .36, .1).Paint(White).Box(gx, 3.3, gz - .2, 4.4, .7, .04, .02);
            boards[f.id] = new Board { x = gx, y = 3.65, z = gz - .24, w = 4, h = .6 };
            // Paddock au centre, tribune au nord, pneus dans les virages.
            o.At(-62, 0, 15).Paint(Cream).Box(0, .06, 1.6, 10 + level, 2, 3, .12).Paint(Sand).Box(0, .06, 1.6, 10.1 + level, .5, 3.1, .05); for (int k = 0; k < 5 + level; k++) o.Box((k - (4 + level) / 2.0) * 1.6, .06, .1, .24, 1.9, .1, .02); o.Paint(f.color).Box(0, 2, 1.6, 10.3 + level, .28, 3.3, .08).Paint(Dark); for (int k = 0; k < 4 + level; k++) o.Box((k - (3 + level) / 2.0) * 1.6, .06, .08, 1.2, 1.4, .1, .03);
            o.Paint(Concrete).Slab(-6.6, -3.2, 6.6, 0, .06, .02, .5);
            if (level >= 4) o.Paint(Glass, gloss: 1).Box(0, 2.25, 1.8, 5, 1.1, 2, .1).Paint(White).Box(0, 3.35, 1.8, 5.5, .16, 2.4, .07);
            Glade(o.At()); o.At(-60, 0, 28.6);
            crowd = 0;
            if (level >= 3)
            {
                double len = crowd = 12 + (level - 3) * 5;
                for (int r = 0; r < 4; r++) o.Paint(r % 2 != 0 ? "#e9e2d4" : "#d8cfbd").Box(0, .06, r * .95, len, .45 + r * .5, .95, .04);
                // Fond et côtés fermés, toit en pente à deux teintes : une tribune, pas un auvent.
                o.Paint(Cream).Box(0, .06, 3.95, len + .3, 3.5, .2, .05).Paint(Sand).Box(0, .06, 3.84, len + .3, .9, .1, .03); foreach (int e in new[] { -1, 1 }) o.Paint(Cream).Box(e * (len / 2 + .1), .06, 2.4, .16, 2.3, 3.1, .04).Paint(f.color).Box(e * (len / 2 + .1), 2.3, 2.4, .2, .16, 3.2, .04);
                for (int k = 0; k < (int)len; k++) { double a = -len / 2 - .25 + k * (len + .5) / (int)len, b = a + (len + .5) / (int)len; o.Paint(k % 2 == 0 ? f.color : "#f4ece0").Box((a + b) / 2, 3.72, 2.6, b - a, .14, 3.7, .02); }
                o.Paint(f.color).Box(0, 3.56, .78, len + .5, .3, .14, .05); for (int k = 0; k <= 4; k++) o.Paint(Steel).Cylinder(-len / 2 + .3 + k * (len - .6) / 4, .06, 3.9, .1, 3.6, 8);
            }
            o.At();
            foreach (var (cx, cz, a0) in new[] { (-72, 18, 1), (-72, 12, 2), (-52, 12, 3), (-52, 18, 0) }) for (int k = 0; k < 7; k++)
            {
                double t = (a0 + k / 6.0) * Math.PI / 2; const double r = 8.7;
                for (int j = 0; j < 2; j++) o.Paint(j != 0 ? k % 2 != 0 ? "#ffffff" : "#e5383b" : "#2b3440").Cylinder(cx + Math.Cos(t) * r, .02 + j * .24, cz + Math.Sin(t) * r, .32, .24, 10);
            }
            for (int k = 0; k < fare - 1; k++) Planter(o, -67 + k * 3.2, .06, 10.6, 1.6, k);
            if (level >= 5) foreach (double x in new[] { -79.5, -44.6 }) o.Paint(Steel).Cylinder(x, 0, 27, .1, 6, 8).Paint("#fffbe0", glow: .9).Box(x, 5.8, 26.8, 1.8, .7, .2, .05);
            return o;
        }

        // ------------------------------------------------------------ enseignes
        void Signs(FactorySession g)
        {
            letters.Begin();
            for (int i = 0; i < site.facilities.Length; i++)
            {
                var f = site.facilities[i];
                if (Lot(g, i)) letters.Write(f.sign, Tone.Mix(f.color, "#141c28", .35f), f.x, 1.88, f.z + 2.29, Math.Min(2 * LotHalf(f) - .9, 2.7 + f.sign.Length * .3), .6);
                if (g.Level(i) != 0 && boards.TryGetValue(f.id, out var b)) { letters.Write(f.sign, Tone.Mix(f.color, "#141c28", .35f), b.x, b.y, b.z, b.w, b.h); ink[f.id] = b.h * letters.fit; }
            }
            if (g.state.zones < site.zones.Length) { var z = site.zones[g.state.zones]; var p = Billboard(g.state.zones); letters.Write(z.label.ToUpperInvariant(), Tone.Rgb("#0b5b56"), p.x, 2.12, p.z - .12, Wide(z.label) - .5, .74); }
            if (boards.TryGetValue("lieu", out var place)) { letters.Write(name, Tone.Rgb("#fff6df"), place.x, place.y, place.z, place.w, place.h); ink["lieu"] = place.h * letters.fit; }
            letters.Write("LIVRAISON", Color.white, -5, 2.72, -8.12, 2.9, .5);
            gl.SetSigns(letters.End(), letters.Atlas);
        }

        bool NearRoad(double x, double z) { for (double d = 0; d < road.length; d += 2) { var p = road.Point(d); if (Js.Hypot(p.x - x, p.z - z) < 5.6) return true; } return false; }

        // ------------------------------------------------------------ à chaque image
        CameraRig eye;
        // Dans l'image, à « margin » mètres près : de quoi garder les ombres et les objets hauts du bord.
        bool Near(double x, double z, double margin = 7) { var p = eye.Project(x, 0, z); double m = margin * eye.Scale; return p.x > -m && p.y > -m && p.x < eye.width + m && p.y < eye.height + m * 1.3; }

        public void Draw(FactorySession g, double t, double dt, double time, CameraRig camera, bool particles, bool calm = false)
        {
            var s = g.state; eye = camera; still = calm; bool wide = camera.size > 19;
            gl.Begin();
            loop = g.layout.loop;
            Sync(g);
            foreach (var q in trees) if ((q.zone < 0 || q.zone >= s.zones) && Near(q.x, q.z)) gl.Put((wide ? m.lightTrees : m.trees)[q.kind], q.x, q.y, q.z, Math.Cos(q.turn), Math.Sin(q.turn), null, q.s);
            foreach (var (mx, mz) in Mills) if (Near(mx, mz, 16)) gl.Put(m.rotor, mx, Rise(mx, mz) + 10.3, mz - .9, 1, 0, null, 1, 1, time * .7 + mx);
            poses?.Clear();
            foreach (var v in s.clients) if (v.car != 0) drivers[v.car] = v.look;
            foreach (var c in s.cars)
            {
                var p = g.PlaceCar(c, t); if (!p.ok || !Near(p.x, p.z)) continue;
                m.DrawCar(c.look, c.hue, c.parts, p.x, RoadY, p.z, p.dx, p.dz);
                if (c.phase == CarPhase.Hand) Boarding(g, c, p, t, dt); else if (c.phase == CarPhase.Away && (c.parts & 32) == 0) m.DrawDriver(Driver(c), p.x, RoadY, p.z, p.dx, p.dz);
            }
            if (drivers.Count > 400) drivers.Clear();
            foreach (var v in s.clients)
            {
                var p = g.PlaceClient(v, t); if (!p.ok || !Near(p.x, p.z)) continue;
                if (p.moving) { m.DrawPerson(v.look, p.x, .1, p.z, p.dx, p.dz, p.at, true, 0, v.sad ? -.16 : 0, v.look % 4 == 0); continue; }
                var idle = v.phase == ClientPhase.Desk ? Gesture.Talk : v.phase == ClientPhase.Wait ? Waiters[v.spot % Waiters.Length] : v.phase == ClientPhase.Board ? Gesture.Look : Waiters[Manner(v.id)];
                Body(v.look, p.x, .1, p.z, p.dx, p.dz, idle, (int)(v.id % 9973), time, carries: v.look % 4 == 0);
            }
            for (int i = 0; i < site.facilities.Length; i++)
            {
                var f = site.facilities[i]; if (s.facilities[i].level == 0 || !Near(f.x, f.z + 5, f.role == "batch" ? 34 : 18)) continue;
                if (f.role == "showroom") Salon(g, i, time); else if (f.role == "batch") Track(g, i, time); else Work(g, i, f, time, dt, particles);
            }
            Sites(g, time);
            Traffic(g, time);
            Dust(dt);
        }

        // ------------------------------------------------------------ gestes
        // Chacun a son geste, son rythme et son moment ; deux voisins ne tirent jamais le même. « Mouvements réduits » fige chacun dans sa pose.
        enum Gesture { Screw, Hammer, Check, Polish, Signal, Lift, Phone, Watch, Hips, Stretch, Look, Talk, Type, Wave }
        static readonly Gesture[] Trades = { Gesture.Screw, Gesture.Check, Gesture.Hammer, Gesture.Polish, Gesture.Signal, Gesture.Lift }, Pauses = { Gesture.Hips, Gesture.Look, Gesture.Phone, Gesture.Stretch, Gesture.Watch }, Waiters = { Gesture.Phone, Gesture.Look, Gesture.Watch, Gesture.Hips, Gesture.Wave };
        static readonly Color Iron = Tone.Rgb("#aeb8c2"), Paper = Tone.Rgb("#fffdf4"), Screen_ = Tone.Rgb("#2b3440");
        bool still; public List<(string who, double x, double z, double left, double right, double lean, double turn)> poses;   // lu par l'épreuve
        readonly Dictionary<long, int> manners = new Dictionary<long, int>(); int lastManner;
        int Manner(long id) { if (manners.Count > 300) manners.Clear(); if (!manners.TryGetValue(id, out int k)) manners[id] = k = lastManner = (lastManner + 1 + (int)(id % 3)) % Waiters.Length; return k; }
        void Body(int look, double x, double y, double z, double dx, double dz, Gesture kind, int seed, double time, Color? shirt = null, Color? pants = null, Color? hat = null, bool carries = false)
        {
            double q = (still ? 0 : time * (.75 + .5 * Noise(seed, 7))) + Noise(seed, 8) * 40, a = 0, b = 0, lean = 0, turn = 0, hop = 0; Color? tool = null;
            double S(double k, double o = 0) => Math.Sin(q * k + o);
            switch (kind)
            {
                case Gesture.Screw: b = 1.35 + .07 * S(15); a = .85 + .08 * S(1.1); lean = -.13 + .03 * S(1.3); tool = Iron; break;
                case Gesture.Hammer: b = 1.1 + 1.0 * Math.Abs(S(3)); a = .7; lean = -.08 - .05 * Math.Abs(S(3, 1.2)); tool = Iron; break;
                case Gesture.Check: a = 1.2; b = 1.3 + .12 * S(5); turn = .55 * S(.8); tool = Paper; break;
                case Gesture.Polish: a = 1.25 + .35 * S(3.6); b = 1.25 + .35 * S(3.6, 1.6); lean = -.17 + .05 * S(1.8); break;
                case Gesture.Signal: b = 2.6 + .3 * S(4.4); a = .15 + .1 * S(1.2); turn = .25 * S(.9); break;
                case Gesture.Lift: a = b = 1.5 + .45 * S(1.5); lean = -.02 - .08 * S(1.5); tool = ArmOrange; break;
                case Gesture.Phone: b = 2.0 + .08 * S(1.7); a = .12 * S(1.1); turn = .3 * S(.6); lean = .02 * S(1.1); tool = Screen_; break;
                case Gesture.Watch: a = S(.55) > 0 ? 1.45 : .15 + .1 * S(2); b = .12 * S(1.3); lean = -.03 + .03 * S(.9); turn = .2 * S(.5, 1); break;
                case Gesture.Hips: a = b = -.55 + .06 * S(1.4); lean = .04 + .035 * S(1.2); turn = .35 * S(.45); break;
                case Gesture.Stretch: { double u = Math.Max(0, S(.7)); a = b = 2.9 * u * u; lean = .07 * u; turn = .15 * S(.5); break; }
                case Gesture.Look: a = .1 * S(1.6); b = -.1 * S(1.6); turn = .75 * S(.7); hop = .015 * Math.Max(0, S(2.1)); break;
                case Gesture.Talk: b = .9 + .45 * S(2.9); a = .45 + .35 * S(2.1, 1); lean = -.04 + .03 * S(1.7); turn = .12 * S(1.1); break;
                case Gesture.Type: a = 1.3 + .1 * S(11); b = 1.3 + .1 * S(13, 1); lean = -.07 + .02 * S(.9); turn = .15 * S(.5); break;
                case Gesture.Wave: b = 2.5 + .35 * S(6); a = .1 * S(1.5); hop = .04 * Math.Max(0, S(4)); break;
            }
            double c = Math.Cos(turn), d = Math.Sin(turn); poses?.Add((kind.ToString(), x, z, a, b, lean, turn));
            m.DrawPerson(look, x, y, z, dx * c - dz * d, dz * c + dx * d, 0, false, hop, lean, carries, shirt, pants, hat, a, b, tool);
        }
        readonly Dictionary<long, int> drivers = new Dictionary<long, int>(); long handed; double ajar; public double Ajar => ajar;
        int Driver(Car c) => drivers.TryGetValue(c.id, out int look) ? look : (int)(c.buyer % 997);
        // La remise des clés : la portière s'ouvre à l'arrêt, le client monte, elle se referme, la voiture part.
        void Boarding(FactorySession g, Car c, Placement p, double t, double dt)
        {
            if (handed != c.id) { handed = c.id; ajar = 0; }
            double left = (c.until - g.Tick - t + 1) / 15; bool shut = c.until != 0 && left < .56;                       // ouverte le temps de monter, puis refermée avant le départ
            ajar = Math.Min(1, Math.Max(0, ajar + (shut ? -dt / .24 : dt / .16)));
            m.DrawDoor(c.look, c.hue, c.parts, p.x, RoadY, p.z, p.dx, p.dz, ajar * ajar * (3 - 2 * ajar));
            if (c.until == 0) return;
            double q = Math.Min(1, (1 - left) * 2.2);                          // le temps de s'asseoir
            if (q < 1) m.DrawPerson(Driver(c), p.x + .1 * (1 - q) + p.dx * -.3 * q, .1 + .1 * Math.Sin(q * Math.PI), p.z + .8 - .72 * q, 0, -1, q * .8, true);
            else if ((c.parts & 32) == 0) m.DrawDriver(Driver(c), p.x, RoadY, p.z, p.dx, p.dz);
        }

        static readonly Color ArmOrange = Tone.Rgb("#ff8a2a"), ArmTeal = Tone.Rgb("#23a6a0");
        // Les postes au travail.
        void Work(FactorySession g, int i, Facility f, double time, double dt, bool particles)
        {
            const double y = .06; var st = g.state.facilities[i]; int n = g.Slots(i), dir = f.dir, crew = Math.Min(n * 2, n - 1 + st.speed); bool windy = f.id == "soufflerie";
            for (int k = 0; k < n; k++)
            {
                var c = g.taken[i][k]; bool on = c != null && c.phase == CarPhase.Work && g.Tick < c.until;
                double p = on ? Math.Min(1, (g.Tick - c.since) / (double)Math.Max(1, c.until - c.since)) : 0, z = f.z + k * site.bay, x = f.x;
                bool Chance(double rate) => on && particles && Any() < dt * rate;
                switch (f.id)
                {
                    case "chassis": case "carrosserie": case "vitrages":
                        bool glass = f.id == "vitrages";
                        for (int j = 0; j < (glass ? 1 : 2); j++)
                        {
                            double ax = j == 0 ? -.95 : .95, sway = on ? Math.Sin(time * 2.6 + j * 2 + k) * .16 : 0, a = on ? 1.15 + sway : 2.0, b = on ? -.62 - sway * 1.3 : -.95;
                            var tip = m.DrawArm(x + ax * dir, y, z + 1.2, sway * 1.4, -1, a, b, glass ? ArmTeal : ArmOrange, .92);
                            if (glass) { if (!on || p < .8) gl.Put(m.pane, tip.x, tip.y - .08, tip.z, dir, 0); }
                            else if (Chance(14)) Spark(tip.x, tip.y, tip.z, j != 0 ? new Color(1, .85f, .4f) : new Color(1, .7f, .2f));
                        }
                        break;
                    case "moteurs": { double h = on ? 1.75 - Math.Min(1, p * 1.7) * 1.05 : 1.75; if (p < .78) gl.Put(m.motor, x + .62 * dir, y + h, z, dir, 0); gl.Put(m.cable, x + .62 * dir, y + h, z, 1, 0, null, 1, 1.95 - h); break; }
                    case "habitacle": { double h = on ? 1.6 - Math.Min(1, p * 1.6) * .85 : 1.6; if (p < .8) gl.Put(m.seat, x - .3 * dir, y + h, z, dir, 0); gl.Put(m.cable, x - .3 * dir, y + h, z, 1, 0, null, 1, 1.9 - h); break; }
                    case "peinture":
                    {
                        double bar = x + Math.Sin(time * 1.7 + k) * (on ? 1.05 : 0); Color hue = c != null ? Models.Hues[c.hue] : Color.white;
                        gl.Put(m.scan, bar, y + .35, z + .86, 1, 0, on ? hue : new Color(.8f, .8f, .85f), 1.6, 1.2);
                        if (Chance(16)) Puff(bar, .5 + Any() * .5, z + .7, hue, .34, -.6);
                        break;
                    }
                    case "electronique": if (on) foreach (double q in new[] { -.5, .5 }) gl.Put(m.scan, x + Math.Sin(time * 2.2 + k + q) * .9, y + .3, z + q * 1.35, 1, 0, new Color(.45f, .9f, 1), 1, .8); break;
                    case "controle": if (on) { double q = x + (p * 2.6 - 1.3); foreach (double e in new[] { -.7, .7 }) gl.Put(m.scan, q, y + .15, z + e, 1, 0, new Color(.35f, 1, .55f), 1.2, 1.25); } break;
                    case "soufflerie":
                        gl.Put(m.fan, x, y + 1.02, z + 1.12, 1, 0, null, .96, .96, time * (on ? 11 : 1.5));
                        if (Chance(14)) Puff(x + (Any() - .5) * 1.7, .4 + Any(), z + .95, new Color(.86f, .95f, 1), .16, -3.2);
                        break;
                }
                for (int j = 0; j < 2; j++) if (k + j * n < crew)
                    Body(i * 37 + k * 11 + j * 5, x + (j != 0 ? 1.78 : -1.78) * dir, .08, z + (windy ? .85 : 1.0), (j != 0 ? -1 : 1) * dir * .75, -.66, on || still ? Trades[(k * 2 + j + i) % Trades.Length] : Pauses[(k * 2 + j + i) % Pauses.Length], i * 101 + k * 13 + j * 7, time, colors[i], new Color(.25f, .3f, .38f), f.id == "peinture" ? Color.white : new Color(1, .78f, .2f));
            }
            if (f.id == "chassis" && particles && Any() < dt * 1.6) Puff(f.x - 3.4 + Math.Floor(Any() * Math.Min(3, g.Level(i))) * .95, 4.6, f.z + depth[i] + 2.1, new Color(.95f, .95f, .93f), .5, 0, .9);
        }

        static readonly Color Slacks = new Color(.2f, .24f, .3f);
        static readonly int[] PlateHues = { 0, 5, 2, 4 }, TruckHues = { 2, 0, 5, 8 };
        void Salon(FactorySession g, int i, double time)
        {
            for (int j = 0; j < g.Slots(i); j++)
            {
                var v = g.desks[j]; bool busy = v != null && v.phase == ClientPhase.Desk;
                Body(401 + j * 13, g.layout.Desk(j).x - .1, .1, -13.75, 0, -1, busy || still ? j % 2 == 0 ? Gesture.Talk : Gesture.Type : Pauses[(j * 2) % Pauses.Length], 700 + j * 17, time, colors[i], Slacks);
            }
            int parts = 0; for (int j = 0; j < g.line; j++) if (g.Level(j) != 0) parts |= 1 << j;
            for (int k = 0; k < plates.Count; k++) { double a = time * .35 + k * 1.7; m.DrawCar(k % 3, PlateHues[k], parts, plates[k].x, .27, plates[k].z, Math.Cos(a), Math.Sin(a)); }
        }

        void Track(FactorySession g, int i, double time)
        {
            var st = g.state.facilities[i]; var (gx, gz) = loop.Point(28.2);
            bool go = st.runUntil != 0 && g.Tick - st.runFrom < 60;
            Body(77, gx - 2.6, .08, gz - 1.1, 1, .4, go || still ? Gesture.Signal : Gesture.Look, 77, time, Color.white);
            gl.Put(m.chip, gx - 2.45, 1.5 + (go ? Math.Sin(time * 14) * .25 : 0), gz - 1.1, 1, 0, go ? new Color(.2f, .75f, .35f) : new Color(.9f, .2f, .2f), .34, .26);
            for (int k = 0; k < Math.Min(st.speed + 1, 6); k++) Body(500 + k * 17, -66 + k * 1.7, .08, 13.2 - k % 2 * .9, .2, -1, st.runUntil != 0 && !still ? Pauses[k % Pauses.Length] : Trades[k % Trades.Length], 500 + k, time, colors[i], Slacks, new Color(.95f, .95f, .95f));
            // Dans la tribune, pas de spectateurs sortis de nulle part : les équipes de l'usine en pause, par couleur d'atelier.
            int teams = 0; for (int j = 0; j < g.line; j++) if (g.Level(j) != 0) teams++;
            for (int k = 0; k < crowd * .9; k++)
            {
                int r = k % 4, team = k * 5 / 4 % Math.Max(1, teams); double x = -60 - crowd / 2 + .7 + (k / 4 + .5 * (r % 2)) * 4 * (crowd - 1.4) / (crowd * .9);
                Body(k * 29 + 3, x, .5 + r * .5, 28.6 + r * .95, 0, -1, st.runUntil != 0 && !still ? (k + r) % 3 == 0 ? Gesture.Wave : (k + r) % 3 == 1 ? Gesture.Stretch : Gesture.Look : Pauses[(k + r) % Pauses.Length], 900 + k, time, colors[team], Slacks, k % 3 == 0 ? new Color(1, .78f, .2f) : (Color?)null);
            }
        }

        // Chantiers : grue, caisses, cônes. Le bâtiment n'apparaît que terminé.
        void Sites(FactorySession g, double time)
        {
            void Crane(double x, double z, double w)
            {
                double a = Math.Sin(time * .5 + x) * 1.2 + 1.6, cx = x + Math.Cos(a) * 2.6, cz = z + Math.Sin(a) * 2.6;
                gl.Put(m.mast, x, .06, z, 1, 0, null, .8); gl.Put(m.jib, x, 5.0, z, Math.Cos(a), Math.Sin(a), null, .8);
                gl.Put(m.cable, cx, 2.6, cz, 1, 0, null, 1, 2.4); gl.Put(m.crate, cx, 2.1, cz);
                for (int k = 0; k < 4; k++) gl.Put(m.cone, x - w / 2 + k * w / 3, .07, z - 1.9);
                gl.Put(m.crate, x + 1.5, .06, z - .4, .9, .4); gl.Put(m.crate, x + 1.5, .6, z - .4, .8, -.5, null, .8);
                for (int k = 0; k < 2; k++) Body(91 + k * 8, x - 1.5 + k * 3.6, .08, z - 1.2, k != 0 ? -1 : 1, 0, k != 0 ? Gesture.Signal : Gesture.Hammer, 91 + k, time, new Color(1, .5f, .15f), null, new Color(1, .75f, .15f));
            }
            for (int i = 0; i < site.facilities.Length; i++)
            {
                if (!g.Building(i)) continue;
                var f = site.facilities[i]; bool open = g.Level(i) != 0;
                double z = f.role == "showroom" ? f.z + 6 : f.role == "batch" ? 20.5 : f.z + (open ? depth[i] + 1.4 : 4);
                if (Near(f.x, z, 12)) Crane(f.role == "batch" ? -55 : open ? f.x + 3.3 : f.x, z, 5);
            }
            if (g.state.parkingAt != 0) Crane(1 + Math.Min(20, g.StallCount) * site.parking.stall + 1.5, -12, 4);
        }

        // La route : quelques passages, le car de clients, le porte-voitures quand une offre attend.
        void Traffic(FactorySession g, double time)
        {
            for (int k = 0; k < 2; k++)                                       // voie sud, vers l'est
            {
                double d = road.length - Mod(time * 5.2 + k * 97, road.length); var q = road.Point(d); var e = road.Dir(d, 1.4); double px = q.x - e.z * 1.6, pz = q.z + e.x * 1.6;
                if (Near(px, pz)) m.DrawCar(k * 2, 5 + k * 4, 255, px, .06, pz, -e.x, -e.z, 1.05);
            }
            var s = g.state; var w = s.wallet;
            double Ease(double q) => q * q * (3 - 2 * q);
            if (s.coachArrival != 0) { double q = Ease(g.CoachProgress), x = s.coachEnd > 0 ? -27 - (1 - q) * 40 : -27 + (1 - q) * 46; gl.Put(m.coach, x, .06, -26.75, -1, 0, null, .95); }
            offer = null;
            if (w.offer != null)
            {
                bool prime = w.offer == "prime";
                double q = Ease(Math.Min(1, (w.clock - w.shownAt + g.Tick % 30 / 30.0) / 3)), x = 2 - (1 - q) * 44, z = -34.3 + Math.Min(1, (1 - q) * 5) * 2.7;
                gl.Put(prime ? m.truck : m.coach, x, .06, z);
                if (prime) for (int k = 0; k < 4; k++) m.DrawCar(k % 3, TruckHues[k], 255, x - 1.9 + k % 2 * 2.4, k < 2 ? .78 : 2.14, z, 1, 0, .92);
                offer = new Stop { x = x, z = z, kind = w.offer };
            }
        }

        // ------------------------------------------------------------ particules
        void Spark(double x, double y, double z, Color c) { double a = Any() * Tau; grains.Add(new Grain { x = x, y = y, z = z, vx = Math.Cos(a) * 1.5, vy = 1.5 + Any() * 1.6, vz = Math.Sin(a) * 1.5, g = 8, c = c, s = .07, life = .45, chip = true }); }
        void Puff(double x, double y, double z, Color c, double s, double vz = 0, double vy = .25) => grains.Add(new Grain { x = x, y = y, z = z, vx = (Any() - .5) * .3, vy = vy, vz = vz, c = c, s = s, life = .9 + Any() * .4 });
        public void Burst(double x, double z, Color[] tones, int n = 46)
        {
            for (int k = 0; k < n; k++) { double a = Any() * Tau, v = 1.5 + Any() * 3.4; grains.Add(new Grain { x = x, y = 1.4, z = z, vx = Math.Cos(a) * v, vy = 4 + Any() * 4, vz = Math.Sin(a) * v, g = 9, c = tones[k % tones.Length], s = .13, life = 1.5, chip = true }); }
            for (int k = 0; k < 14; k++) Puff(x + (Any() - .5) * 6, .3, z + (Any() - .5) * 4, new Color(.93f, .89f, .82f), .8, 0, .7);
        }
        public void ClearParticles() => grains.Clear();
        void Dust(double dt)
        {
            if (grains.Count > 500) grains.RemoveRange(0, grains.Count - 500);
            grains.RemoveAll(p =>
            {
                p.age += dt; if (p.age >= p.life) return true;
                p.vy -= p.g * dt; p.x += p.vx * dt; p.y += p.vy * dt; p.z += p.vz * dt;
                if (p.y < .08) { p.y = .08; p.vy *= -.3; p.vx *= .6; p.vz *= .6; }
                double q = p.age / p.life, s = p.chip ? p.s * (1 - q * .6) : p.s * Math.Sin(Math.PI * Math.Min(1, .15 + q * .85));
                gl.Put(p.chip ? m.chip : m.puff, p.x, p.y, p.z, Math.Cos(p.age * 9), Math.Sin(p.age * 9), p.c, s, s, p.chip ? p.age * 7 : 0);
                return false;
            });
        }

        // ------------------------------------------------------------ ce qu'on touche
        // Rend l'index du bâtiment, PARC, Offer ou Nothing. On essaie le toit avant le sol.
        public int Pick(FactorySession g, CameraRig camera, double px, double py)
        {
            if (offer is Stop o) { var q = camera.Project(o.x, 1.4, o.z); double r = 3.4 * camera.Scale; if (Math.Abs(px - q.x) < r && Math.Abs(py - q.y) < r * .7 + 16) return Offer; }
            foreach (double h in new[] { 2.4, 1.2, 0 })
            {
                var (x, z) = camera.Ground(px, py, h); bool up = h > 0;
                for (int i = 0; i < site.facilities.Length; i++)
                {
                    var f = site.facilities[i];
                    if (g.Level(i) == 0 && !g.Building(i)) { double w = LotHalf(f); if (Lot(g, i) && x > f.x - w && x < f.x + w && z > (up ? f.z + 1.6 : f.z - 1.4) && z < f.z + 7) return i; continue; }
                    double d = depth[i];
                    bool hit = f.role == "showroom" ? x > -26.4 && x < -12.6 && z > (up ? -13 : -19.6) && z < -10 : f.role == "batch" ? x > -80 && x < -44 && z > 4 && z < 33
                        : x > f.x - 4.7 && x < f.x + 4.7 && z > (up ? f.z + d : f.z - 1.4) && z < f.z + d + 3.6 + (d != 0 ? 0 : 5);
                    if (hit) return i;
                }
                if (!up && x > -8 && x < 2 + Math.Min(20, g.StallCount) * 1.95 && z > (g.StallCount > 20 ? -24 : -17) && z < -6.4) return PARC;
            }
            if (g.state.zones < site.zones.Length) { var b = Billboard(g.state.zones); var q = camera.Project(b.x, 1.9, b.z); double w = Wide(site.zones[g.state.zones].label) / 2 * camera.Scale; if (Math.Abs(px - q.x) < Math.Max(24, w) && Math.Abs(py - q.y) < Math.Max(24, 1.6 * camera.Scale)) return NextLand; }
            return Nothing;
        }
        // Où flottent les prix : la parcelle de la prochaine station, le panneau du prochain terrain.
        public (int station, P2 at)? NextLot(FactorySession g) { int i = NextStation(g); if (i < 0 || !Lot(g, i)) return null; var f = site.facilities[i]; return (i, new P2(f.x, f.z + 2.4)); }
        public P2? NextBoard(FactorySession g) => g.state.zones < site.zones.Length ? Billboard(g.state.zones) : (P2?)null;
        // Où se pose le cadran d'un chantier : sur la grue d'une parcelle, au-dessus du toit d'un bâtiment ouvert, jamais sur son enseigne.
        public CameraRig.V3 Crest(FactorySession g, int i)
        {
            var f = site.facilities[i]; int L = g.Level(i);
            if (f.role == "batch") return new CameraRig.V3(-55, 5.6, 20.5);
            if (f.role == "showroom") return new CameraRig.V3(f.x, 3 + L * .16 + 1.9, f.z + 2.9);
            return L != 0 ? new CameraRig.V3(f.x, 2.1 + L * .26 + .75 + L * .1, f.z + depth[i] + 1.6 + L * .06) : new CameraRig.V3(f.x, 5.6, f.z + 4);
        }
        // Ce qui doit tenir dans l'écran quand on ouvre une fiche : le bâtiment, son toit, sa grue, son cadran.
        public CameraRig.V3[] Subject(FactorySession g, int i)
        {
            var l = new List<CameraRig.V3>(); var s = g.state; void P(double x, double y, double z) => l.Add(new CameraRig.V3(x, y, z));
            void Box(double x, double half, double z0, double z1, double y) { P(x - half, y, z0); P(x + half, y, z0); P(x - half, y, z1); P(x + half, y, z1); }
            if (i == PARC)
            {
                int n = g.StallCount; bool more = s.parkingAt != 0; double x1 = 1 + (Math.Min(20, n) - .5) * site.parking.stall + (more ? 5 : .4), x0 = Math.Max(-7.8, x1 - 24), z = n > 20 ? -21.2 : -17;
                P(x0, 0, z); P(x1, 0, z); P(x0, 0, -6.4); P(x1, 0, -6.4); P(x0, 3, -8); if (more) { P(x1 - 5, 7, -12); P(x1, 6, -12); }
                return l.ToArray();
            }
            var f = site.facilities[i]; int L = s.facilities[i].level; bool on = g.Building(i);
            if (on) { var c = Crest(g, i); double up = c.y + (L != 0 ? 2.4 : 1.3); P(c.x - 1, up, c.z); P(c.x + 1, up, c.z); }
            if (f.role == "batch")
            {
                if (L != 0) { P(-80, 0, 4.5); P(-44, 0, 4.5); P(-80, 0, 26); P(-44, 0, 26); P(-75.5, 4, 14); P(-62, 5.4, 15); }
                else if (on) { P(-61, 0, 17); P(-49, 0, 17); P(-61, 0, 24); P(-49, 0, 24); }
                else Box(f.x, 9.3, f.z - 1.5, f.z + 7, 0);
            }
            else if (f.role == "showroom")
            {
                double h = 3 + L * .16; Box(f.x, 6.9, f.z - 4.4, f.z + 4.5, 0); Box(f.x, 6.9, f.z + 3, f.z + 4.4, h + .2); Box(f.x, 5.4, f.z + 2.8, f.z + 3, h + (L > 4 ? 2.5 : 1.9)); if (on) P(f.x + 5.9, 6, f.z + 6);
            }
            else if (L == 0) { Box(f.x, 4.8, f.z - 1.5, f.z + 7, 0); Box(f.x, 4, f.z + 5, f.z + 6, 1.6); if (on) { P(f.x - 2.7, 5.6, f.z + 4); P(f.x + 2.7, 5.6, f.z + 4); } }
            else
            {
                double back = f.z + depth[i] + .2, d = 2.7 + L * .12, h = 2.1 + L * .26;
                Box(f.x, 4.8, f.z - 1.6, back + d, 0); Box(f.x, 4.5, back, back + d, h + .4); Box(f.x, 3.9, back + d / 2, back + d / 2, h + (L > 4 ? 2.8 : 2.3)); if (on) P(f.x + 5.9, 5.6, f.z + depth[i] + 1.4);
            }
            return l.ToArray();
        }
        // Un terrain à vendre : son panneau et le début du pré derrière lui.
        public CameraRig.V3[] Plot(int zone)
        {
            var b = Billboard(zone); double w = Wide(site.zones[zone].label) / 2 + .6;
            return new[] { new CameraRig.V3(b.x - w, 0, b.z - 4), new CameraRig.V3(b.x + w, 0, b.z - 4), new CameraRig.V3(b.x - w, 4.2, b.z), new CameraRig.V3(b.x + w, 4.2, b.z), new CameraRig.V3(b.x - w, 0, b.z + 9), new CameraRig.V3(b.x + w, 0, b.z + 9) };
        }
        // Le milieu d'un bâtiment, pour les confettis d'une ouverture.
        public CameraRig.Place Anchor(FactorySession g, int i)
        {
            if (i == PARC) return new CameraRig.Place(Math.Min(14, 1 + g.StallCount * .8), -13, 11);
            var f = site.facilities[i];
            if (f.role == "showroom") return new CameraRig.Place(-19.5, -15.5, 9.5);
            if (f.role == "batch") return new CameraRig.Place(-62, 16, 19);
            return new CameraRig.Place(f.x, f.z + 3.4 + depth[i] * .3, 8.5 + depth[i] * .22);
        }
    }
}
