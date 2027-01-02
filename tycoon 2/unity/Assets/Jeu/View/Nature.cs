using System;
using System.Collections.Generic;
using System.Linq;

namespace Vallee
{
    // Le paysage propre à la version Unity : cinq secteurs reconnaissables, et des clairières là où l'on construira.
    // Rien ici ne touche aux règles. Paysage.cs, commun avec le web, décide où sont les forêts, leurs lisières et les clairières ; ici on choisit
    // les essences. World.cs l'ajoute à la forêt du web ; sans lui, l'image est celle du web, et Tests/ les compare.
    public static class Nature
    {
        const double PI = Math.PI;
        // Jusqu'où va la forêt : un peu plus loin que la vue la plus large, dans tous les sens.
        const double X0 = -150, X1 = 170, Z0 = -150, Z1 = 150;
        // La forêt du web s'arrête là ; au-delà, le décor est posé une fois pour toutes.
        const double IX0 = -104, IX1 = 128, IZ0 = -96, IZ1 = 100;
        const double LAKE_X = 90, LAKE_Z = 22, LAKE_W = 44, LAKE_D = 62;
        // Au sud de cette ligne les voitures n'existent pas encore : la caméra ne la montre jamais.
        public const double SOUTH = -94;

        static double Rnd(double n, double k) { double v = Math.Sin(n * 127.1 + k * 311.7) * 43758.5453; return v - Math.Floor(v); }
        static double Patch(double x, double z) => Paysage.Patch(x, z);

        enum Sector { futaie, bouleaux, lac, sommets, coupe }
        static Sector Of(double x, double z)
        {
            double w = Patch(x, z) * 7;
            if (z + w > 71) return Sector.sommets;
            if (x + w > 61 && z > -14) return Sector.lac;
            if (x + w < -41 && z > -12) return Sector.bouleaux;
            if (z + w < -20) return Sector.coupe;
            return Sector.futaie;
        }

        // ---------------------------------------------------------------- repères : ce qui se voit de loin, et la place qu'il lui faut
        struct Mark { public string mesh; public double x, z, yaw, k, free; }
        static readonly Mark[] MARKS = {
            new Mark { mesh = "guet", x = -48.5, z = 17, yaw = .5, k = 1.25, free = 4 },
            new Mark { mesh = "cabane", x = 72.5, z = 31, yaw = 1.9, k = 1, free = 3.6 },
            new Mark { mesh = "cabane", x = 30.5, z = -33, yaw = -.35, k = 1.25, free = 5.4 },
            new Mark { mesh = "grumes", x = 27, z = -38, yaw = .2, k = 1.2, free = 3.4 }, new Mark { mesh = "grumes", x = 34.4, z = -38.6, yaw = 1.1, k = 1, free = 3 },
            new Mark { mesh = "grumes", x = 24.4, z = -29.4, yaw = -.5, k = .9, free = 2.6 },
            new Mark { mesh = "cabane", x = -13, z = 77, yaw = .25, k = 1.35, free = 4.6 },
            new Mark { mesh = "renne", x = -29, z = -33, yaw = .7, k = 1, free = 4.4 }, new Mark { mesh = "renne", x = -31.6, z = -35.4, yaw = 2.2, k = 1.08, free = 4 },
            new Mark { mesh = "renne", x = -27.4, z = -37, yaw = -1, k = .82, free = 3.6 }
        };
        static bool InLake(double x, double z, double more) { double a = (x - LAKE_X) / (LAKE_W / 2 + more), b = (z - LAKE_Z) / (LAKE_D / 2 + more); return a * a + b * b < 1 + Patch(x, z) * .1; }
        // La place du lac et des repères : rien n'y pousse, aucun rocher ne s'y pose.
        public static bool Taken(double x, double z)
        {
            if (InLake(x, z, 1.4)) return true;
            foreach (var m in MARKS) if (Js.Hypot(m.x - x, m.z - z) < m.free) return true;
            return false;
        }

        // L'essence d'un arbre selon son secteur ; aucune ne dépasse la moitié d'un bosquet.
        static (string kind, double size) Pick(Sector where, double x, double z, double r, double q)
        {
            double p = Patch(x, z);
            switch (where)
            {
                case Sector.bouleaux: return r < .48 ? ("bouleau", 1.12) : r < .68 ? ("foret-b", .9) : r < .84 ? ("meleze", 1) : ("foret-a", .95);
                case Sector.lac: return r < .36 ? ("foret-c", .8) : r < .58 ? ("bouleau", .9) : r < .84 ? ("foret-a", .92) : ("meleze", .9);
                case Sector.sommets: return r < .42 ? ("foret-b", 1.16) : r < .74 ? ("meleze", 1.06) : ("foret-a", .8);
                case Sector.coupe: return r < .34 ? ("foret-c", .5 + q * .5) : r < .62 ? ("foret-a", 1) : r < .86 ? ("foret-b", 1.05) : ("meleze", .9);
            }
            if (p > .34) return r < .46 ? ("meleze", 1) : r < .8 ? ("foret-b", 1.02) : ("foret-a", 1);
            if (p < -.34) return r < .48 ? ("bouleau", 1.05) : r < .82 ? ("foret-c", .95) : ("foret-a", 1);
            return r < .44 ? ("foret-a", 1) : r < .7 ? ("foret-b", 1.05) : r < .88 ? ("foret-c", .95) : ("meleze", 1);
        }
        // La forêt est dense et haute ; sa lisière, basse, mêle buissons et jeunes arbres, et garde les souches là où l'on coupe.
        static (string kind, double size) Compose(Paysage.Plant? plant, double x, double z, double r, double q)
        {
            if (!(plant is Paysage.Plant g)) return (null, 0);
            var where = Of(x, z);
            if (g.zone == 0) return (q < .6 ? "buisson" : "foret-c", g.size);
            if (g.zone == 1 && r < .3) return ("buisson", .24 + q * .12);
            if (g.zone == 1 && where == Sector.coupe && r > .8) return ("souche-neige", .3);
            var (kind, size) = Pick(where, x, z, r, q);
            return (kind, size * g.size);
        }
        // Une future parcelle : une clairière basse, qui annonce déjà son quartier et se défriche au premier coup de pelle.
        static (string kind, double size) Glade(int zone, double r, double q, bool heap)
        {
            if (r > .62) return (null, 0);
            var (kind, size) = Low(zone, r, q);
            return kind == "roc" && !heap ? (null, 0) : (kind, size);          // les rochers se tiennent en tas
        }
        static (string kind, double size) Low(int zone, double r, double q)
        {
            switch (zone)
            {
                case 0: return r < .24 ? ("foret-c", .26 + q * .2) : r < .42 ? ("souche-neige", .3) : ("buisson", .26);
                case 1: return r < .22 ? ("bouleau", .5 + q * .16) : r < .5 ? ("buisson", .28) : ("roc", .22);
                case 2: return r < .34 ? ("jonc", .42) : r < .48 ? ("roc", .3) : ("buisson", .22);
                default: return r < .26 ? ("meleze", .3 + q * .24) : r < .44 ? ("roc", .4) : ("foret-b", .3);
            }
        }

        // Ce que devient un arbre de la forêt du web : une autre essence, une clairière, ou rien.
        public static (string kind, double size) Tree(Site site, double x, double z, int n, Paysage.Plant? plant)
        {
            if (Taken(x, z)) return (null, 0);
            double r = Rnd(n, 6), q = Rnd(n, 7), edge = Patch(x * 3, z * 3) * .9;
            foreach (var f in site.facilities)
                if (Math.Abs(x - f.x) < f.w / 2 + .4 + edge && z > f.z - 3 - edge && z < f.z + f.d + .4 + edge) return Glade(f.zone, r, q, Patch(x * 4, z * 4) > .1);
            return Compose(plant, x, z, r, q);
        }

        // Tout ce que personne ne défrichera jamais.
        public static List<Batch> Around(Site site)
        {
            var all = new Dictionary<string, Batch>();
            Batch In(string mesh) { if (!all.TryGetValue(mesh, out var b)) all[mesh] = b = new Batch(mesh, mesh != "disque" && mesh != "dalle"); return b; }
            var road = site.parking.centre.p;
            P Beyond(P a, P b) { double t = (Z0 - 6 - b.z) / (a.z - b.z); return new P(b.x + (a.x - b.x) * t, 0, Z0 - 6); }
            var ends = new[] { (from: road[0], to: Beyond(road[0], road[1])), (from: road[road.Length - 1], to: Beyond(road[road.Length - 1], road[road.Length - 2])) };
            double[] asphalt = Tones.Hex("#5a6675"), paint = Tones.Hex("#f3f6fa"), ice = Tones.Hex("#a9d3e8"), deep = Tones.Hex("#9bcbe4"), shore = Tones.Hex("#e4eef6");
            foreach (var (from, to) in ends)
            {
                double dx = to.x - from.x, dz = to.z - from.z, l = Js.Hypot(dx, dz), yaw = Math.Atan2(dx, dz);
                In("dalle").Add(from.x + dx / 2, .02, from.z + dz / 2, yaw, 6.6, 1, l, 0, asphalt);
                for (double d = 1.6; d < l; d += 3.2) In("dalle").Add(from.x + dx * d / l, .03, from.z + dz * d / l, yaw, .14, 1, 1.5, 0, paint);
            }
            int n = 0;
            for (double x = X0; x < X1; x += 3)
                for (double z = Z0; z < Z1; z += 2.9)
                {
                    n++;
                    if (x > IX0 - 1 && x < IX1 && z > IZ0 - 1 && z < IZ1) continue;
                    double px = x + (Rnd(n, 11) - .5) * 2, pz = z + (Rnd(n, 12) - .5) * 1.9;
                    if (Taken(px, pz) || ends.Any(e => pz < -90 && Math.Abs(px - e.from.x - (pz - e.from.z) * (e.to.x - e.from.x) / (e.to.z - e.from.z)) < 5.4)) continue;
                    var (kind, size) = Compose(Paysage.Grow(px, pz, n), px, pz, Rnd(n, 13), Rnd(n, 14));
                    if (kind == null) continue;
                    double h = (2.8 + Rnd(n, 15) * 2.2) * size, w = h * 1.05;
                    In(kind).Add(px, 0, pz, Rnd(n, 16) * 2 * PI, w, h, w);
                }
            foreach (var m in MARKS) In(m.mesh).Add(m.x, .01, m.z, m.yaw, m.k, m.k, m.k);

            // Le lac gelé : une rive claire, la glace, des fissures, des roseaux tout autour.
            In("disque").Add(LAKE_X, .008, LAKE_Z, .1, LAKE_W + 3, 1, LAKE_D + 3, 0, shore);
            In("disque").Add(LAKE_X, .014, LAKE_Z, .1, LAKE_W, 1, LAKE_D, 0, ice);
            In("disque").Add(LAKE_X + 2, .02, LAKE_Z - 3, .3, LAKE_W * .62, 1, LAKE_D * .6, 0, deep);
            for (int i = 0; i < 26; i++)
            {
                double a = Rnd(i, 21) * 2 * PI, d = Math.Sqrt(Rnd(i, 22)) * .78;
                In("dalle").Add(LAKE_X + Math.Cos(a) * d * LAKE_W / 2, .026, LAKE_Z + Math.Sin(a) * d * LAKE_D / 2, Rnd(i, 23) * PI, .05 + Rnd(i, 24) * .05, 1, .8 + Rnd(i, 25) * 2, 0, shore);
            }
            for (int i = 0; i < 74; i++)
            {
                double a = i / 74.0 * 2 * PI + Rnd(i, 26) * .06, d = 1.02 + Rnd(i, 27) * .05, x = LAKE_X + Math.Cos(a) * d * LAKE_W / 2, z = LAKE_Z + Math.Sin(a) * d * LAKE_D / 2, k = 1.1 + Rnd(i, 28) * .7;
                bool rock = i % 6 == 0;
                In(rock ? "roc" : "jonc").Add(x, 0, z, i, k, rock ? k * .8 : k, k);
            }
            return all.Values.ToList();
        }

        // ---------------------------------------------------------------- modèles, à la façon de Models.cs : hauteur 1 pour ce qui pousse
        static Model Birch(Model m)
        {
            const string bark = "#f1ede4", mark = "#5b5450";
            m.Cyl(0, 0, 0, .03, .018, .66, 5, bark);
            foreach (var (y, a) in new[] { (.12, .4), (.23, 2.6), (.34, 4.4), (.43, 1.5) }) m.Box(Math.Cos(a) * .022, y, Math.Sin(a) * .022, .03, .014, .03, mark);
            m.Ball(0, .62, 0, .19, "#d9b866", 0, .24, 6).Ball(.1, .5, .05, .13, "#cfa956", 0, .15, 6).Ball(-.1, .54, -.04, .12, "#e0c47c", 0, .14, 6);
            return m.Ball(0, .78, 0, .14, Tones.snow, Model.SNOW, .1, 6).Ball(.11, .6, .05, .09, Tones.snow, Model.SNOW, .06, 6);
        }
        static Model Hut(Model m)
        {
            for (int i = 0; i < 5; i++) m.Box(0, i * .4, 0, 3.4 + i % 2 * .16, .36, 2.6 + (i + 1) % 2 * .16, i % 2 == 0 ? Tones.wood : "#9a6942");
            m.Roof(0, 2, 0, 4.2, 1.35, 3.5, Tones.dark).Box(1, 2.5, .5, .5, 1.5, .5, Tones.stone).Box(1, 4, .5, .62, .14, .62, Tones.snow, Model.SNOW);
            m.Window(-.85, .75, -1.38, .7, .7).Door(.75, .02, -1.4, .8, 1.5, Tones.green);
            return m.Box(0, 0, -1.9, 2.6, .12, 1, Tones.plank);
        }
        static Model Tower(Model m)
        {
            for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2) m.Bar(new P(x * 1.15, 0, z * 1.15), new P(x * .8, 4.6, z * .8), .11, Tones.dark);
            for (int k = 0; k < 2; k++) { double y = 1.1 + k * 1.7, w = 1.08 - k * .13; m.Bar(new P(-w, y, -w), new P(w, y + 1.3, -w), .06, Tones.wood).Bar(new P(w, y, -w), new P(w, y + 1.3, w), .06, Tones.wood); }
            m.Box(0, 4.6, 0, 2.5, .16, 2.5, Tones.plank).Box(0, 4.76, 0, 1.7, 1.5, 1.7, Tones.wood).Window(0, 5.1, -.88, .8, .7).Roof(0, 6.2, 0, 2.6, 1.05, 2.6, Tones.red);
            for (int s = -1; s <= 1; s += 2) m.Bar(new P(s * 1.18, 5.3, -1.18), new P(s * 1.18, 5.3, 1.18), .05, Tones.dark).Bar(new P(-1.18, 5.3, s * 1.18), new P(1.18, 5.3, s * 1.18), .05, Tones.dark);
            for (int i = 0; i < 9; i++) m.Box(1.6, .3 + i * .5, -1.35 + i * .06, .7, .07, .1, Tones.plank);
            return m.Bar(new P(1.25, 0, -1.4), new P(1.25, 4.7, -.85), .05, Tones.dark).Bar(new P(1.95, 0, -1.4), new P(1.95, 4.7, -.85), .05, Tones.dark);
        }
        static Model Logs(Model m)
        {
            void Log(double y, double z) => m.Bar(new P(-1.7, y, z), new P(1.7, y, z), .24, (int)Math.Round(z * 10) % 2 == 0 ? Tones.wood : "#8d5f41").Box(-1.72, y - .17, z, .05, .34, .34, "#d9b083").Box(1.72, y - .17, z, .05, .34, .34, "#d9b083");
            for (int i = 0; i < 4; i++) Log(.26, -.87 + i * .58);
            for (int i = 0; i < 3; i++) Log(.76, -.58 + i * .58);
            for (int i = 0; i < 2; i++) Log(1.26, -.29 + i * .58);
            return m.Box(0, 1.5, 0, 3, .1, .9, Tones.snow, Model.SNOW);
        }
        static Model Sign(Model m)
        {
            // Un écriteau de bois et quatre piquets : ce terrain attend son bâtiment.
            m.Box(-.7, 0, 0, .13, 1.75, .13, Tones.dark).Box(.7, 0, 0, .13, 1.75, .13, Tones.dark).Box(0, .82, -.05, 1.9, .86, .1, Tones.plank).Box(0, .9, -.11, 1.72, .7, .04, Tones.cream);
            m.Box(0, 1.68, 0, 2.05, .12, .3, Tones.snow, Model.SNOW);
            // Un marteau dessiné, lisible sans un mot.
            return m.Box(-.05, 1.0, -.15, .1, .44, .04, Tones.wood).Box(-.05, 1.36, -.16, .46, .17, .05, Tones.slate).Box(.42, 1.16, -.15, .34, .1, .04, Tones.green).Box(.54, 1.04, -.15, .1, .34, .04, Tones.green);
        }

        public static readonly (string name, Func<Model, Model> make)[] MODELS = {
            ("bouleau", Birch),
            ("meleze", m => m.Fir(0, 0, 0, 1, .29, new[] { "#c08f45", "#cfa052", "#b98540" }, true, 6)),
            ("buisson", m =>
            {
                m.Ball(0, .34, 0, .56, "#3b6f58", 0, .44, 6).Ball(.4, .26, .2, .36, "#467d64", 0, .32, 6).Ball(-.36, .24, -.14, .34, "#346450", 0, .3, 6).Ball(0, .66, 0, .38, Tones.snow, Model.SNOW, .2, 6);
                for (int i = 0; i < 7; i++) { double a = i * .9; m.Box(Math.Cos(a) * .52, .3 + i % 3 * .12, Math.Sin(a) * .5, .1, .1, .1, Tones.red); }
                return m;
            }),
            ("roc", m => m.Ball(0, .26, 0, .74, "#8f9bab", 0, .62, 6).Ball(.56, .16, .3, .46, "#a3aebd", 0, .42, 5).Ball(-.5, .12, .34, .36, "#7f8b9c", 0, .34, 5).Ball(0, .68, 0, .5, Tones.snow, Model.SNOW, .26, 6).Ball(.56, .46, .3, .3, Tones.snow, Model.SNOW, .15, 5)),
            ("souche-neige", m => m.Cyl(0, 0, 0, .5, .4, .5, 8, Tones.dark).Cyl(0, .5, 0, .38, .38, .03, 8, "#d9b083").Cyl(.08, .53, .06, .26, .2, .1, 7, Tones.snow, Model.SNOW)),
            ("jonc", m =>
            {
                for (int i = 0; i < 9; i++) { double a = i * 2.4, r = .1 + i * .045, x = Math.Cos(a) * r, z = Math.Sin(a) * r, h = .7 + i % 4 * .12; m.Bar(new P(x, 0, z), new P(x * 1.5, h, z * 1.5), .022, i % 2 == 0 ? "#c9a964" : "#b8934f"); if (i % 3 == 0) m.Box(x * 1.5, h - .06, z * 1.5, .07, .2, .07, Tones.dark); }
                return m;
            }),
            ("cabane", Hut), ("guet", Tower), ("grumes", Logs), ("ecriteau", Sign),
            ("piquet", m => m.Box(0, 0, 0, .1, .7, .1, Tones.wood).Box(0, .5, 0, .13, .14, .13, Tones.red))
        };
        // Les essences qui remplacent celles de la forêt du web, et l'écriteau des parcelles : World.cs les pose et les défriche.
        public static readonly string[] GROWS = { "bouleau", "meleze", "buisson", "roc", "souche-neige", "jonc", "ecriteau", "piquet" };
    }
}
