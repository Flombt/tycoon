using System;
using System.Collections.Generic;
using System.Linq;

namespace Vallee
{
    // La carte, les bâtiments et les prix de la Vallée des Sapins : js/config/site.js.
    // x va vers la droite, z vers le haut de l'écran. Les façades regardent vers -z, vers la caméra.
    public static class SiteMap
    {
        const double ROAD = -14, SET = 4;               // axe de la route ; recul des façades depuis la rue
        static P V(double x, double y, double z) => new P(x, y, z);

        public static double Rond(double c)
        {
            if (c < 100) return Js.Round(c);
            double p = Js.Pow(10, Math.Floor(Math.Log10(c)) - 1);
            return Js.Round(c / p) * p;
        }

        // ------------------------------------------------------------ les places, une par usager
        static Func<int, double> Span(int n, double w, double step) => i => (i - (n - 1) / 2.0) * Math.Min(step, (w - 1.6) / Math.Max(1, n));
        static P[] Out(Facility f) => new[] { V(f.w / 2 - .4, 0, -1.15) };
        static P[] Join(IEnumerable<P> a, IEnumerable<P> b) => a.Concat(b).ToArray();
        static Place[] Times(int n, Func<int, Place> make) { var r = new Place[n]; for (int i = 0; i < n; i++) r[i] = make(i); return r; }

        static Place[] Guichet(Facility f, int n)
        {
            var x = Span(n, f.w, 1.7);
            return Times(n, i => new Place { lane = i, pose = "debout", access = new P[0], ride = new[] { V(x(i), 0, -.62) }, leave = Join(new[] { V(x(i), 0, -1.15) }, Out(f)) });
        }
        static Place[] Cabine(Facility f, int n)
        {
            var x = Span(n, f.w, 1.12);
            return Times(n, i => new Place { lane = i, pose = "cache", access = new[] { V(x(i), 0, -.7) }, ride = new[] { V(x(i), .1, .7) }, leave = Join(new[] { V(x(i), 0, -.7) }, Out(f)) });
        }
        // Tables autour d'une allée centrale ; chacun s'installe derrière la sienne, tourné vers la caméra.
        static Place[] Poste(Facility f, int n)
        {
            double hx = f.w * .1, y = .12;
            var spots = new List<double[]>();
            for (int r = 0; r < 4 && spots.Count < n; r++)
            {
                double z = 1.25 + r * 2.05;
                var row = new List<double>();
                for (int k = 0; k < 8; k++)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        double x = hx + s * (1.35 + k * 1.55);
                        if (Math.Abs(x) < f.w / 2 - .6) row.Add(x);
                    }
                foreach (double x in row) if (spots.Count < n) spots.Add(new[] { x, z });
            }
            return Times(spots.Count, i =>
            {
                double x = spots[i][0], z = spots[i][1];
                return new Place
                {
                    lane = i, pose = f.pose ?? "assis", cap = 180, table = spots[i],
                    access = new[] { V(hx, 0, -.2), V(hx, y, .1), V(hx, y, z + 1.12), V(x, y, z + 1.12) }, ride = new[] { V(x, y, z + .62) },
                    leave = Join(new[] { V(x, y, z + 1.12), V(hx, y, z + 1.12), V(hx, y, .1), V(hx, 0, -.9) }, Out(f))
                };
            });
        }
        // Rangs de sapins : l'allée du client longe son arbre par la gauche.
        static Place[] Champ(Facility f, int n)
        {
            double hx = f.w * .1;
            int cols = (int)Math.Floor((f.w - 2) / 1.9);
            var all = new List<double[]>();
            for (int r = 0; r < 5; r++) for (int c = 0; c < cols; c++) all.Add(new[] { -f.w / 2 + 2 + c * 1.9, 2 + r * 1.75, r });
            var near = all.OrderBy(a => a[2]).ThenBy(a => Math.Abs(a[0] - hx)).Take(n).ToArray();
            return Times(near.Length, i =>
            {
                double x = near[i][0], z = near[i][1];
                return new Place
                {
                    lane = i, pose = "scie", cap = 90, tree = new[] { x, z },
                    access = new[] { V(hx, 0, .6), V(x - .85, 0, .6) }, ride = new[] { V(x - .85, 0, z) },
                    leave = new[] { V(x - .85, 0, .6), V(f.w / 2 - .7, 0, .6), V(f.w / 2 - .7, 0, -1.1) }
                };
            });
        }
        static Place[] Patin(Facility f, int n)
        {
            double cx = 0, cz = f.d / 2 + .2;
            return Times(n, i =>
            {
                int k = i % 4;
                double rx = f.w / 2 - 1.5 - k * .85, rz = f.d / 2 - 1.3 - k * .85;
                var ride = new P[49];
                for (int a = 0; a <= 48; a++) { double t = -Math.PI / 2 + a / 48.0 * 2 * Math.PI; ride[a] = V(cx + Math.Cos(t) * rx, .1, cz + Math.Sin(t) * rz); }
                return new Place { lane = i % 3, pose = "glisse", laps = 3 + i % 2, access = new[] { V(f.w * .1, 0, .2) }, ride = ride, leave = Join(new[] { V(1.2, 0, .1) }, Out(f)) };
            });
        }
        static Place[] Manege(Facility f, int n)
        {
            P c = V(0, 0, f.d / 2);
            const double R = 3.5, edgeR = 4.7;
            return Times(n, i =>
            {
                double a0 = -Math.PI / 2 + (i + .5) / n * 2 * Math.PI;
                var ride = new P[49];
                for (int a = 0; a <= 48; a++) { double t = a0 + a / 48.0 * 2 * Math.PI; ride[a] = V(c.x + Math.Cos(t) * R, .95, c.z + Math.Sin(t) * R); }
                double turn = a0 + Math.PI / 2;
                if (turn > Math.PI) turn -= 2 * Math.PI;
                int k = Math.Max(1, (int)Math.Ceiling(Math.Abs(turn) / .35));
                var arc = new P[k + 1];
                for (int j = 0; j <= k; j++) { double t = -Math.PI / 2 + turn * j / k; arc[j] = V(c.x + Math.Cos(t) * edgeR, 0, c.z + Math.Sin(t) * edgeR); }
                return new Place { lane = i, pose = "monte", laps = 4, prop = "renne", angle = a0, access = arc, ride = ride, leave = Join(Enumerable.Reverse(arc), Out(f)) };
            });
        }
        static Place[] Train(Facility f, int n)
        {
            var loop = TrainLoop(f);
            double L = loop.length;
            return Times(n, i =>
            {
                double d0 = 11.2 - i / 2 * 1.5, side = i % 2 != 0 ? .27 : -.27;
                var ride = new P[121];
                for (int k = 0; k <= 120; k++) { double d = (d0 + k / 120.0 * L) % L; P p = loop.At(d), h = loop.Heading(d); ride[k] = V(p.x + h.z * side, .62, p.z - h.x * side); }
                return new Place { lane = i, pose = "assis", laps = 2, access = new[] { V(ride[0].x, 0, -.75) }, ride = ride, leave = Join(new[] { V(ride[0].x, 0, -.75) }, Out(f)) };
            });
        }
        // Une seule courbe pour le rail, les nacelles et les passagers.
        static Place[] Spirale(Facility f, int n)
        {
            var loop = SpiralLoop(f);
            double L = loop.length;
            return Times(n, i =>
            {
                double d0 = Gondola(i >> 1), side = i % 2 != 0 ? .34 : -.34;
                var ride = new P[261];
                for (int k = 0; k <= 260; k++) { double d = (d0 + k / 260.0 * L) % L; P p = loop.At(d), h = loop.Heading(d); ride[k] = V(p.x + h.x * side, p.y + .22, p.z + h.z * side); }
                P s = ride[0];
                return new Place
                {
                    lane = i, pose = "assis", laps = 1, access = new[] { V(f.w * .1, 0, -.4), V(s.x, 0, -.4 + Math.Max(0, s.z - 1.9)) }, ride = ride,
                    leave = Join(new[] { V(s.x, 0, -.5 + Math.Max(0, s.z - 1.9)) }, Out(f))
                };
            });
        }
        static Place[] Places(Facility f, int n)
        {
            switch (f.mode)
            {
                case "guichet": return Guichet(f, n);
                case "cabine": return Cabine(f, n);
                case "poste": return Poste(f, n);
                case "champ": return Champ(f, n);
                case "patin": return Patin(f, n);
                case "manege": return Manege(f, n);
                case "train": return Train(f, n);
                case "spirale": return Spirale(f, n);
                default: throw new ArgumentException("Mode inconnu · " + f.mode);
            }
        }

        // ------------------------------------------------------------ courbes partagées par la simulation et le rendu (repère du bâtiment)
        static Line Closed(List<P> pts) { pts.Add(pts[0]); return new Line(pts); }
        static Line train, spiral;
        public static Line TrainLoop(Facility f)
        {
            if (train != null) return train;
            double x = f.w / 2 - 1.4, z0 = .95, z1 = f.d - 1.2;
            const double r = 2.6;
            var pts = new List<P>();
            void Arc(double cx, double cz, double a0) { for (int k = 0; k <= 8; k++) { double a = a0 + k / 8.0 * Math.PI / 2; pts.Add(V(cx + Math.Cos(a) * r, .3, cz + Math.Sin(a) * r)); } }
            pts.Add(V(-x + r, .3, z0));
            Arc(x - r, z0 + r, -Math.PI / 2); Arc(x - r, z1 - r, 0); Arc(-x + r, z1 - r, Math.PI / 2); Arc(-x + r, z0 + r, Math.PI);
            pts.RemoveAt(pts.Count - 1);
            return train = Closed(pts);
        }
        public static double TrunkRadius(double y) => 5.3 * (1 - y / 15.5);
        public static double Gondola(int k) => 9.6 - k * 1.75;       // abscisse de départ de chaque nacelle, à quai
        public static Line SpiralLoop(Facility f)
        {
            if (spiral != null) return spiral;
            var pts = new List<P>();
            double turns = 2.5, top = 10.6, cz = f.d / 2 + .3, flat = .86;
            double Smooth(double t) => t * t * (3 - 2 * t);
            void Put(double a, double y, double gap) { double r = TrunkRadius(y) + gap; pts.Add(V(Math.Cos(a) * r, y, cz + Math.Sin(a) * r)); }
            double start = -Math.PI / 2 - flat;
            const int n = 150;
            for (int k = 0; k <= 16; k++) Put(start + 2 * flat * k / 16, .42, 2.3);          // quai
            for (int k = 1; k <= n; k++) { double t = (double)k / n; Put(start + 2 * flat + t * turns * 2 * Math.PI, .42 + (top - .42) * Smooth(t) * .5 + (top - .42) * t * .5, 2.3 - 1.4 * Math.Min(1, t * 5)); }
            double a1 = start + 2 * flat + turns * 2 * Math.PI, rest = Math.Ceiling((a1 - start) / (2 * Math.PI) + .6) * 2 * Math.PI + start - a1;
            for (int k = 1; k < n; k++) { double t = (double)k / n; Put(a1 + t * (rest + 2 * Math.PI), .42 + (top - .42) * (1 - t * .5 - Smooth(t) * .5), .9 + 1.4 * Math.Min(1, t * 6)); }
            return spiral = Closed(pts);
        }

        // ------------------------------------------------------------ la carte
        static readonly double[][] Curves = { new[] { 1, 1.45, 3, 6, 11 }, new[] { 1, 1.4, 2.6, 4.6, 7.6 }, new[] { 1, 1.3, 2.2, 3.6, 5.5 }, new[] { 1, 1.05, 1.4, 1.9, 2.5 } };

        // prix de base et pente par quartier : les mêmes leviers que makeSite(prix)
        public static Site Make(double basePrice = 1, double slope = 1)
        {
            var nodes = new List<PathNode>();
            var edges = new List<Edge>();
            var index = new Dictionary<string, int>();
            int Node(double x, double z, bool pause = false)
            {
                string k = Js.Round(x * 100) + "," + Js.Round(z * 100);
                if (!index.TryGetValue(k, out int i)) { i = nodes.Count; index[k] = i; nodes.Add(new PathNode { x = x, z = z, pause = pause }); }
                if (pause) { var n = nodes[i]; n.pause = true; nodes[i] = n; }
                return i;
            }
            void Link(int a, int b, int zone, double width = 3) { if (a != b) edges.Add(new Edge { a = a, b = b, zone = zone, width = width }); }

            var zones = new[]
            {
                new Zone { id = "hameau", label = "Le Hameau", cost = 0, needOpen = 0 },
                new Zone { id = "clairiere", label = "La Clairière", cost = 700, needOpen = 5 },
                new Zone { id = "lac", label = "Le Lac Gelé", cost = 5500, needOpen = 9 },
                new Zone { id = "etoile", label = "La Grande Étoile", cost = 20000, needOpen = 12 }
            };

            // ------------------------------------------------------------ les bâtiments
            // n : places par niveau, s : durée, q : file ; headway : intervalle entre deux départs, ou repousse d'un sapin
            var facilities = new List<Facility>();
            void Add(string id, int zone, double x, double street, double w, double d, double h, Facility f)
            {
                f.id = id; f.zone = zone; f.x = x; f.z = street + SET; f.w = w; f.d = d; f.h = h; f.street = street;
                f.queue = f.queue ?? new[] { V(x + w * .1, 0, f.z - 1.7), V(x - w / 2 + .5, 0, f.z - 1.7), V(x - w / 2 + .5, 0, f.z - 2.6), V(x - w * .06, 0, f.z - 2.6) };
                f.door = f.doorAt != null ? Node(f.doorAt[0], f.doorAt[1]) : Node(x - w * .06, street);
                f.leave = f.leaveAt != null ? Node(f.leaveAt[0], f.leaveAt[1]) : Node(x + w / 2 - .4, street);
                double open = f.cost * basePrice * Js.Pow(slope, zone), up = f.up != 0 ? f.up : open;
                var curve = Curves[zone];
                f.levels = new Level[f.n.Length];
                for (int k = 0; k < f.n.Length; k++)
                {
                    int n = f.n[k];
                    var places = Places(f, n);
                    if (f.mode == "guichet" && id == "accueil") foreach (var p in places) p.leave = new[] { V(p.ride[0].x, 0, -1.2), V(-x - 1.4, 0, -1.2) };
                    f.levels[k] = new Level
                    {
                        slots = n, seconds = k < f.s.Length ? f.s[k] : f.s[f.s.Length - 1], queue = f.q[k], headway = f.headway.Length > 1 ? f.headway[k] : f.headway[0],
                        workSeconds = k == 0 ? 3 : 3 + k * 1.5, cost = Rond(k == 0 && f.openLevel != 0 ? 0 : (f.openLevel != 0 || k != 0 ? up : open) * (k != 0 ? curve[k] : 1)), places = places
                    };
                }
                // Une amélioration coûte toujours nettement plus que ce que laisse un seul client (11 pièces au départ).
                double u = f.up != 0 ? f.up : open * new[] { .55, .5, .42, .35 }[zone];
                f.speedCosts = new[] { 1, 1.9, 3.6, 6.8 }.Select(k => Rond(u * k)).ToArray();
                f.fareCosts = new[] { 1.2, 2.3, 4.6, 8.6 }.Select(k => Rond(u * k)).ToArray();
                facilities.Add(f);
            }
            double[] D(params double[] v) => v;
            int[] I(params int[] v) => v;

            Add("accueil", 0, -8, -6, 9, 5, 5, new Facility
            {
                label = "Accueil", unit = "entrées", role = "entrance", mode = "guichet", openLevel = 1, appeal = 1, fare = 3, up = 18,
                n = I(1, 2, 2, 3, 4), s = D(7, 7.6, 6.4, 7.2, 7.4), q = I(8, 11, 15, 19, 23), icon = "ticket", job = "caisse", speedLabel = "Caissiers", fareLabel = "Entrée",
                queue = new[] { V(-7.1, 0, -3.7), V(-12.6, 0, -3.7), V(-12.6, 0, -4.7), V(-3.6, 0, -4.7), V(-3.6, 0, -5.6) }, doorAt = D(-3.6, -6.8), leaveAt = D(0, .5)
            });
            Add("epicea", 0, -11, 6, 13.4, 10.4, 2, new Facility
            {
                label = "Champ d’épicéas", unit = "sapins", role = "field", mode = "champ", openLevel = 1, appeal = 3, fare = 8, up = 20, tree = 0,
                n = I(3, 5, 8, 11, 15), s = D(9), q = I(5, 7, 10, 13, 16), headway = D(30, 32, 34, 36, 38), icon = "sapin", job = "bucheron", speedLabel = "Pousse", fareLabel = "Qualité"
            });
            Add("filet", 0, 7.6, 6, 8, 5.5, 4, new Facility
            {
                label = "Mise en filet", unit = "sapins emballés", role = "pack", mode = "guichet", appeal = 1, fare = 4, cost = 45,
                n = I(1, 2, 2, 3, 4), s = D(7, 8, 6.8, 7.6, 8), q = I(5, 6, 8, 10, 12), icon = "filet", job = "emballeur", speedLabel = "Machines", fareLabel = "Forfait"
            });
            Add("chocolat", 0, 17.4, 6, 7.6, 5, 4.5, new Facility
            {
                label = "Chocolat chaud", unit = "tasses", role = "drink", mode = "guichet", appeal = 1.4, fare = 5, cost = 80,
                n = I(1, 1, 2, 2, 3), s = D(9, 7, 9.5, 8, 9), q = I(4, 6, 8, 10, 12), icon = "tasse", job = "serveur", speedLabel = "Serveurs", fareLabel = "Recette"
            });
            Add("couronnes", 0, -24.5, 6, 10.5, 8.5, 5, new Facility
            {
                label = "Atelier des couronnes", unit = "couronnes", role = "activity", mode = "poste", pose = "travail", appeal = 3, fare = 9, cost = 190,
                n = I(3, 4, 6, 8, 10), s = D(34), q = I(4, 6, 8, 10, 13), headway = D(.8), icon = "couronne", job = "artisan", speedLabel = "Fleuristes", fareLabel = "Rubans"
            });

            Add("nordmann", 1, 12, 24, 15.2, 10.4, 2.4, new Facility
            {
                label = "Champ de Nordmann", unit = "sapins", role = "field", mode = "champ", appeal = 3.4, fare = 17, cost = 620, tree = 1,
                n = I(4, 6, 9, 13, 18), s = D(10), q = I(5, 7, 10, 13, 17), headway = D(36, 37, 38, 40, 42), icon = "sapin", job = "bucheron", speedLabel = "Pousse", fareLabel = "Qualité"
            });
            Add("gaufres", 1, -20, 24, 8.4, 5.5, 5, new Facility
            {
                label = "Gaufres du Hameau", unit = "gaufres", role = "food", mode = "guichet", appeal = 1.4, fare = 9, cost = 480,
                n = I(1, 1, 2, 2, 3), s = D(11, 8.5, 12, 10, 11.5), q = I(4, 6, 8, 10, 13), icon = "gaufre", job = "serveur", speedLabel = "Cuisiniers", fareLabel = "Garniture"
            });
            Add("boules", 1, -8, 24, 9, 6, 5.5, new Facility
            {
                label = "Boutique de boules", unit = "boules", role = "shop", mode = "guichet", appeal = 1.6, fare = 12, cost = 800,
                n = I(1, 2, 2, 3, 3), s = D(9, 10, 8.6, 10, 8.4), q = I(4, 6, 8, 11, 14), icon = "boule", job = "vendeur", speedLabel = "Vendeurs", fareLabel = "Collection"
            });
            Add("toilettes", 1, 25.8, 24, 7, 4.6, 4, new Facility
            {
                label = "Toilettes", unit = "passages", role = "toilet", mode = "cabine", appeal = .6, fare = 2, cost = 300,
                n = I(2, 3, 4, 5, 6), s = D(20), q = I(4, 5, 6, 8, 9), headway = D(.5), icon = "toilettes", job = "gardien", speedLabel = "Entretien", fareLabel = "Tarif"
            });
            Add("manege", 1, -33, 24, 11.6, 10.6, 7, new Facility
            {
                label = "Manège des rennes", unit = "tours", role = "activity", mode = "manege", batch = true, boardSeconds = 8, appeal = 4, fare = 15, cost = 1500,
                n = I(5, 6, 8, 10, 12), s = D(30), q = I(8, 10, 13, 16, 19), headway = D(.4), icon = "renne", job = "forain", speedLabel = "Équipe", fareLabel = "Tarif"
            });

            Add("patinoire", 2, 33.5, 6, 16.4, 12, 3, new Facility
            {
                label = "Patinoire", unit = "séances", role = "activity", mode = "patin", appeal = 4, fare = 26, cost = 3200,
                n = I(5, 7, 10, 14, 18), s = D(52), q = I(6, 9, 12, 16, 20), headway = D(1.1), icon = "patin", job = "moniteur", speedLabel = "Loueurs", fareLabel = "Séance"
            });
            Add("auberge", 2, 48.6, 6, 12, 9.5, 7, new Facility
            {
                label = "Auberge du Traîneau", unit = "repas", role = "food", mode = "poste", appeal = 2.4, fare = 28, cost = 4500,
                n = I(4, 6, 8, 11, 14), s = D(46), q = I(5, 7, 10, 13, 16), headway = D(.8), icon = "couverts", job = "chef", speedLabel = "Cuisiniers", fareLabel = "Menu"
            });
            Add("verrerie", 2, 40, 24, 11.4, 8.6, 7, new Facility
            {
                label = "Verrerie des boules", unit = "boules soufflées", role = "activity", mode = "poste", pose = "travail", appeal = 4, fare = 34, cost = 6000,
                n = I(3, 4, 6, 8, 10), s = D(38), q = I(5, 7, 10, 13, 16), headway = D(.8), icon = "verre", job = "verrier", speedLabel = "Souffleurs", fareLabel = "Finition"
            });

            Add("argente", 3, -14.5, 44, 17.2, 10.4, 2.6, new Facility
            {
                label = "Champ de sapins bleus", unit = "sapins", role = "field", mode = "champ", appeal = 4, fare = 52, cost = 8000, tree = 2,
                n = I(5, 8, 12, 16, 22), s = D(10), q = I(6, 9, 12, 15, 18), headway = D(44, 45, 46, 48, 50), icon = "sapin", job = "bucheron", speedLabel = "Pousse", fareLabel = "Qualité"
            });
            Add("train", 3, -34, 44, 16, 11, 4, new Facility
            {
                label = "Petit train", unit = "voyages", role = "activity", mode = "train", batch = true, boardSeconds = 8, appeal = 5, fare = 44, cost = 9500,
                n = I(6, 8, 10, 12, 14), s = D(34), q = I(8, 10, 13, 17, 21), headway = D(.4), icon = "train", job = "chef-gare", speedLabel = "Cheminots", fareLabel = "Billet"
            });
            Add("pere-noel", 3, 28.5, 44, 10.4, 8, 7.5, new Facility
            {
                label = "Chalet du Père Noël", unit = "photos", role = "activity", mode = "poste", pose = "debout", appeal = 5, fare = 46, cost = 11000,
                n = I(1, 2, 3, 4, 5), s = D(17), q = I(6, 9, 12, 14, 16), headway = D(.8), icon = "bonnet", job = "noel", speedLabel = "Lutins", fareLabel = "Photo"
            });
            Add("grand-sapin", 3, 10, 44, 18, 18, 17, new Facility
            {
                label = "Le Grand Sapin", unit = "ascensions", role = "activity", mode = "spirale", batch = true, boardSeconds = 8, appeal = 6, fare = 80, cost = 18000,
                n = I(4, 6, 8, 10, 12), s = D(44, 42, 40, 38, 36), q = I(9, 13, 17, 21, 25), headway = D(.4), icon = "etoile", job = "guide", speedLabel = "Guides", fareLabel = "Billet"
            });

            // ------------------------------------------------------------ rues : avenue, trois rues, une boucle à l'est
            int hall = Node(0, -9.2, true); Node(0, -6.8);
            int shuttle = Node(12, -7.6), coach = Node(-16, -7.6);
            void Trace(double[][] list, Func<double[], double[], int> zone, double width)
            { for (int i = 1; i < list.Length; i++) { int a = Node(list[i - 1][0], list[i - 1][1]), b = Node(list[i][0], list[i][1]); Link(a, b, zone(list[i - 1], list[i]), width); } }
            Func<double[], double[], int> In(int zone) => (a, b) => zone;
            Trace(new[] { D(0, -9.2), D(0, -6.8), D(0, .5), D(0, 6) }, In(0), 3.4);
            Trace(new[] { D(0, -6.8), D(-3.6, -6.8) }, In(0), 2.6);
            Trace(new[] { D(0, -7.6), D(12, -7.6) }, In(0), 2.2);
            Trace(new[] { D(-16, -7.6), D(0, -7.6) }, In(0), 2.2);
            Link(Node(0, -6.8), Node(0, -7.6), 0, 3.4);
            Link(Node(0, -7.6), hall, 0, 3.4);
            void Street(double z, double x0, double x1, Func<double, int> zoneOf)
            {
                var xs = new List<double> { 0, x0, x1 };
                foreach (var f in facilities) if (f.street == z && f.id != "accueil") { xs.Add(nodes[f.door].x); xs.Add(nodes[f.leave].x); }
                Trace(xs.Distinct().Where(x => x >= x0 && x <= x1).OrderBy(x => x).Select(x => new[] { x, z }).ToArray(), (a, b) => zoneOf((a[0] + b[0]) / 2), 3);
            }
            Node(0, 6, true); Node(0, 24, true); Node(0, 44, true); Node(24, 6, true); Node(56.6, 15, true);
            Street(6, -28, 56.6, x => x > 24 ? 2 : 0);
            Trace(new[] { D(0, 6), D(0, 24) }, In(1), 3.2);
            Street(24, -36, 45.6, x => x > 30 ? 2 : 1);
            Trace(new[] { D(45.6, 24), D(56.6, 24), D(56.6, 15), D(56.6, 6) }, In(2), 3);
            Trace(new[] { D(0, 24), D(0, 44) }, In(3), 3.2);
            Street(44, -38, 34, x => 3);

            // ------------------------------------------------------------ parking : dix niveaux, un seul sens de circulation
            var centre = new Line(new[] { V(-66, 0, -96), V(-45, 0, ROAD), V(45, 0, ROAD), V(66, 0, -96) }, 17);
            List<P> Offset(double side)
            {
                var r = new List<P>();
                for (double d = 0; d <= centre.length; d += 1.2) { P p = centre.At(d), h = centre.Heading(d); r.Add(V(p.x - h.z * side, 0, p.z + h.x * side)); }
                return r;
            }
            List<P> south = Offset(-1.55), north = Offset(1.55);
            north.Reverse();
            var spots = new List<Stall>();
            double[] aisle = { -26.8, -41.6 }, walks = { -19.4, -34.2, -34.2, -49 }, rowZ = { -22.3, -31.3, -37.1, -46.1 };
            for (int r = 0; r < 4; r++)
                for (int k = 0; k < 5; k++)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        double x = s * (2.5 + 2.35 * k), a = aisle[r >> 1], z = rowZ[r], w = walks[r];
                        double side = x + 1.175, end = z + (w > z ? 2.55 : -2.55);
                        var walk = new List<P> { V(side, 0, z), V(side, 0, end), V(side, 0, w), V(0, 0, w) };
                        if (w < -20) walk.Add(V(0, 0, -19.4));
                        walk.Add(V(0, 0, -10.4)); walk.Add(V(0, 0, -9.2));
                        spots.Add(new Stall
                        {
                            id = r * 10 + k * 2 + (s > 0 ? 1 : 0), x = x, z = z, nose = w > z ? 1 : -1,
                            arrive = Join(south.Where(p => p.x < -17.5), new[] { V(-15, 0, ROAD - 1.55), V(-15, 0, a), V(x, 0, a), V(x, 0, z) }),
                            back = new[] { V(x, 0, z), V(x, 0, a), V(x - 3.1, 0, a) },
                            leave = Join(new[] { V(x - 3.1, 0, a), V(15, 0, a), V(15, 0, ROAD - 1.55) }, south.Where(p => p.x > 17.5)),
                            walk = walk.ToArray()
                        });
                    }
            // Rangée par rangée depuis l'entrée : chaque niveau prolonge la dernière, puis ouvre sa voisine.
            var order = spots.Select(q => q.id).ToList();
            int[] counts = { 4, 6, 8, 10, 13, 16, 20, 26, 32, 40 }, seats = { 0, 22, 22, 24, 24, 26, 26, 28, 28, 30 }, every = { 0, 60, 58, 56, 54, 52, 50, 48, 46, 44 };
            double[] lotCost = { 0, 45, 130, 340, 900, 2400, 5000, 10000, 18000, 32000 };
            var parking = new Parking
            {
                label = "Parking", road = ROAD, centre = centre, north = north.ToArray(), node = hall, shuttleNode = shuttle, coachNode = coach, shuttleX = 12, coachX = -16, spots = spots,
                levels = counts.Select((n, k) => new ParkingLevel { stalls = n, places = order.Take(n).ToArray(), shuttleSeats = seats[k], shuttleSeconds = every[k], cost = Rond(lotCost[k] * basePrice), workSeconds = 3 + k * .7 }).ToArray()
            };

            for (int k = 0; k < zones.Length; k++) zones[k].cost = Rond(zones[k].cost * basePrice * Js.Pow(slope, k));
            Goal G(string label, string kind, string target, int count, double reward, int gems = 0) =>
                new Goal { label = label, kind = kind, target = target, count = count, reward = Rond(reward * basePrice), gems = gems };
            var goals = new[]
            {
                G("Améliorer l’accueil", "level", "accueil", 2, 30), G("Ouvrir la mise en filet", "level", "filet", 1, 40), G("Couper 30 sapins", "cut", "", 30, 70),
                G("Agrandir le parking", "parking", "", 3, 110), G("Ouvrir cinq bâtiments", "open", "", 5, 260), G("Ouvrir la Clairière", "zone", "", 2, 400, 5),
                G("Couper 250 sapins", "cut", "", 250, 700), G("Lancer le manège", "level", "manege", 1, 1000), G("Parking au niveau 5", "parking", "", 5, 1300),
                G("Ouvrir le Lac Gelé", "zone", "", 3, 3500, 10), G("Souffler des boules", "level", "verrerie", 1, 6000), G("Couper 1 200 sapins", "cut", "", 1200, 9000),
                G("Ouvrir la Grande Étoile", "zone", "", 4, 16000, 15), G("Dresser le Grand Sapin", "level", "grand-sapin", 1, 40000), G("Champ d’épicéas au maximum", "level", "epicea", 5, 30000),
                G("Parking au niveau 10", "parking", "", 10, 60000), G("Grand Sapin au maximum", "level", "grand-sapin", 5, 150000, 25)
            };

            return new Site
            {
                schema = 1, id = "vallee-des-sapins", title = "Vallée des Sapins", startingCoins = 70, offlineLimitSeconds = 7200, offlineRate = .2, walkSpeed = 1.75,
                maxVisitors = 225,
                arrival = new Arrival
                {
                    gapMin = 6, gapMax = 32, gapFull = 16, fill = 1, crowded = .9, packed = .95, busShare = .25,
                    visitStall = 26, visitMin = 330, visitMax = 540, visitKept = .8, lateSeconds = 260, appealGain = .11, groupMin = 3, groupMax = 6
                },
                eventName = "La chorale du Grand Traîneau",
                incomePercent = 50, pricePercent = 7, zones = zones, facilities = facilities, nodes = nodes, edges = edges, goals = goals, parking = parking
            };
        }
    }
}
