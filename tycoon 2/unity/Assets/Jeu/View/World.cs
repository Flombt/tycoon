using System;
using System.Collections.Generic;
using System.Linq;

namespace Vallee
{
    public struct Dial { public double x, y, z, t; public bool big; public P? low; public Row? row; }
    public struct Row { public double z, y, top; }                 // la rangée où travaille une équipe, aux pieds et à la tête
    public struct Plate { public double x, z, w, y0, y1; }         // une enseigne : un rectangle debout
    public struct Hand { public double x, y, z, k; }
    public sealed class Hit { public string kind; public int index = -1; }

    // La vue : elle lit la partie et ne la modifie jamais. La forêt couvre tout, et le sol pousse avec chaque construction.
    // Traduite de js/view/world.js, sans UnityEngine : Tests/ compare chaque instance au web.
    public sealed class World
    {
        const double TAU = Math.PI * 2;
        const int HZ = Session.HZ;
        static double Smooth(double t) { t = Js.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
        static double Mix(double a, double b, double t) => a + (b - a) * t;
        static double[] Mix3(double[] a, double[] b, double t) => new[] { Mix(a[0], b[0], t), Mix(a[1], b[1], t), Mix(a[2], b[2], t) };
        static double Rnd(double n, double k) { double v = Math.Sin(n * 127.1 + k * 311.7) * 43758.5453; return v - Math.Floor(v); }
        static double[][] Hexes(params string[] c) => c.Select(Tones.Hex).ToArray();
        static readonly double[][] COATS = Hexes("#d8493c", "#2f80c9", "#2f9a6c", "#f0a13a", "#8a63c9", "#e2718f", "#2b4f78", "#3cb3b0", "#b5533a", "#f2c14b");
        static readonly double[][] PANTS = Hexes("#3d4a5e", "#5b4b46", "#2f3a4b", "#6a5a7a", "#47604f"), SKIN = Hexes("#ffd9bd", "#f0bd97", "#c98f66", "#8f5d3f", "#e8ab82"), HAIR = Hexes("#4a2f22", "#8a5a33", "#d9a55a", "#26201e", "#a34a2c", "#9a9a9a");
        static readonly double[][] CARS = Hexes("#e0523f", "#3b8fd1", "#f3f5f8", "#f2b43c", "#38a07a", "#7a8798"), SEATS = Hexes("#e0523f", "#2f9a6c", "#3b8fd1", "#f2b43c", "#8a63c9", "#e2718f");
        static readonly double[][] CABIN = Hexes("#cf4334", "#2fa59a");
        static readonly double[] PATH = Tones.Hex("#d9c6a4"), EDGE = Tones.Hex("#b7a27e"), ROAD = Tones.Hex("#5a6675"), LOT = Tones.Hex("#66727f"), WHITE = Tones.Hex("#f3f6fa"), WARM = { 1, .66, .3 };
        static readonly Dictionary<string, string> JOBS = new Dictionary<string, string> {
            { "caisse", "#cf4334" }, { "bucheron", "#c8402f" }, { "emballeur", "#2f8a5f" }, { "serveur", "#8a4a32" }, { "artisan", "#2f8a5f" }, { "vendeur", "#cf4334" }, { "gardien", "#2fa59a" }, { "forain", "#7a4fb5" },
            { "moniteur", "#2f80c9" }, { "chef", "#f3f5f8" }, { "verrier", "#4d5d73" }, { "chef-gare", "#24415c" }, { "noel", "#cf4334" }, { "guide", "#cf4334" } };
        static readonly string[] APRONS = { "serveur", "emballeur", "artisan", "verrier" };
        static readonly string[] FIXED = { "sol", "tapis", "neige", "dalle", "disque", "lampe", "kiosque", "porte", "banc", "bonhomme", "rocher", "foret-a", "foret-b", "foret-c", "massif", "bloc", "sommet-a", "sommet-b", "enseigne" };
        static readonly string[] FLAT = { "sol", "tapis", "neige", "dalle", "disque" };

        sealed class Tree { public double x, z, h, a, cut; public string k; }
        struct Clear { public bool line; public double ax, az, bx, bz, w; }   // un segment et sa largeur, ou une boîte : ax..bx, az..bz
        struct Lamp { public double x, z; public string key; }
        sealed class Lot { public List<Stall> spots; public List<double> modules = new List<double>(); public List<(double z, double x0, double x1)> walks = new List<(double, double, double)>(); public double deep; }
        struct Coin { public double x, y, z, t; }
        // Ce que la vue retient d'un visiteur d'une image à l'autre.
        sealed class Seen { public Spot a, b; public bool ready, turned; public double x, y, z, yaw; public bool placed; public int saw = -1; public Who who; }
        internal sealed class Who
        {
            public double id, t, k = 1;
            public string pose, cap = "bonnet";
            public double[] coat, pants, skin, hair, hat;
            public bool apron, beard, saw, skates, net;
            public int tree;
        }

        readonly IEngine e;
        public Session s;
        Site site;
        Session heard;
        public double time;
        public readonly List<Dial> dials = new List<Dial>();
        public readonly List<Hand> crew = new List<Hand>();       // l'équipe de l'image en cours
        string named;
        public Bounds2 bounds;
        public (double x, double y, double z)? gift;
        internal readonly Dictionary<string, Batch> moving = new Dictionary<string, Batch>();
        readonly List<Batch> order = new List<Batch>(), list = new List<Batch>();
        readonly Dictionary<string, Batch> still_ = new Dictionary<string, Batch>();
        readonly Batch halos = new Batch(null, false);
        readonly Dictionary<string, double> births = new Dictionary<string, double>();
        readonly Dictionary<int, double> pops = new Dictionary<int, double>(), sawing = new Dictionary<int, double>();
        readonly List<Coin> coins = new List<Coin>();
        List<Tree> trees;
        List<Lamp> lamps;
        bool fresh, growing;
        bool? stillSeen;
        internal bool still;
        long stamp, raisedSeen;
        int opening, parkingSeen;
        double growUntil;

        readonly bool nature;        // le paysage de Nature.cs ; sans lui, l'image est celle du web
        readonly List<Batch> around = new List<Batch>();

        public World(IEngine engine, Session session, bool nature = false)
        {
            e = engine;
            this.nature = nature;
            foreach (string n in Models.Names) e.Upload(n, Models.Simple(n));
            e.Upload("enseigne", Models.Name(session.site.title));
            foreach (string n in FIXED) still_[n] = new Batch(n, !FLAT.Contains(n));
            if (nature)
            {
                foreach (var (name, make) in Nature.MODELS) e.Upload(name, make(new Model()));
                foreach (string n in Nature.GROWS) still_[n] = new Batch(n, true);
                around = Nature.Around(session.site);
            }
            Bind(session);
        }
        public void Bind(Session session)
        {
            s = session;
            site = session.site;
            births.Clear(); pops.Clear(); coins.Clear(); sawing.Clear();
            fresh = false;
            opening = -1;
            stamp = -1;
            Seed();
            Layout();
            fresh = true;
            if (session == heard) return;           // une nouvelle saison garde la même partie, donc le même abonnement
            heard = session;
            session.On(n =>
            {
                if (n.kind == "ouvert") pops[n.index] = time;
                if (n.kind == "vente" && coins.Count < 24)
                {
                    var v = session.state.visitors.Find(o => o.id == n.visitor);
                    if (v != null) { P w = session.Where(v).at; coins.Add(new Coin { x = w.x, y = w.y + 2, z = w.z, t = time }); }
                }
                if (n.kind == "saison") Bind(session);
            });
        }

        // ---------------------------------------------------------------- la forêt : une grille très dérangée, que Paysage.cs compose
        void Seed()
        {
            trees = new List<Tree>();
            int n = 0, row = 0;
            for (double x = -104; x < 128; x += 2.55)
            {
                row++;
                for (double z = -96 + row % 2 * 1.2; z < 100; z += 2.4)
                {
                    n++;
                    var t = new Tree { x = x + (Rnd(n, 1) - .5) * 2.5, z = z + (Rnd(n, 2) - .5) * 2.3, h = 2.7 + Rnd(n, 3) * 2.1, a = Rnd(n, 5) * TAU };
                    var g = Paysage.Grow(t.x, t.z, n);
                    if (nature) { var (kind, size) = Nature.Tree(site, t.x, t.z, n, g); if (kind == null) continue; t.k = kind; t.h *= size; }
                    else if (g is Paysage.Plant p) { t.k = p.k; t.h *= p.size; }
                    else continue;
                    trees.Add(t);
                }
            }
            foreach (var r in Paysage.Crags()) if (!nature || !Nature.Taken(r.x, r.z)) trees.Add(new Tree { x = r.x, z = r.z, h = r.h, k = r.k, a = r.a });
        }
        // Pour les épreuves : la forêt entière, et ce qui en reste debout.
        public IEnumerable<(double x, double z, string kind)> Forest => trees.Select(t => (t.x, t.z, t.k));
        internal IEnumerable<(double x, double z, double h, string kind)> Upright => trees.Where(t => t.cut == 0).Select(t => (t.x, t.z, t.h, t.k));
        public IEnumerable<(double x, double z, string kind)> Standing => trees.Where(t => t.cut == 0).Select(t => (t.x, t.z, t.k));
        // La silhouette d'un bâtiment, avec ses pièces mobiles et les premiers de la file : ce que la caméra doit montrer entier.
        readonly Dictionary<int, Reach> outlines = new Dictionary<int, Reach>();
        public Reach Outline(int i, bool plan = false)
        {
            var f = site.facilities[i];
            int level = Math.Max(1, s.state.facilities[i].level), key = plan ? -1 - i : i * 16 + level;
            if (outlines.TryGetValue(key, out var known)) return known;
            var pts = new List<P> { new P(f.x - f.w / 2, 0, f.z - 1), new P(f.x + f.w / 2, 0, f.z - 1), new P(f.x - f.w / 2, 0, f.z + f.d), new P(f.x + f.w / 2, 0, f.z + f.d) };
            void All(Model m, double z) { for (int k = 0; k < m.v.Count; k += 10) pts.Add(new P(m.v[k] + f.x, m.v[k + 1], m.v[k + 2] + z)); }
            if (!plan)
            {
                All(Models.Building(f, level), f.z);
                if (f.mode == "manege") All(Models.Simple("manege-toit"), f.z + f.d / 2);
                if (f.mode == "spirale") foreach (var p in SiteMap.SpiralLoop(f).p) pts.Add(new P(f.x + p.x, p.y + 1.6, f.z + p.z));
            }
            return outlines[key] = CameraRig.Extent(pts);
        }
        // Les enseignes et les entrées des bâtiments ouverts, et la porte du parc : aucun repère ne se pose dessus.
        public IEnumerable<Reach> Doors()
        {
            for (int i = 0; i < site.facilities.Count; i++) if (s.state.facilities[i].level > 0) { var f = site.facilities[i]; yield return Front(f.x, f.z, 2.4, f.mode == "champ" ? 3.4 : 5.6); }
            yield return Front(0, -3.9, 3.1, 7.4);
        }
        static Reach Front(double x, double z, double half, double top) => CameraRig.Extent(new[] { new P(x - half, 0, z - .8), new P(x + half, 0, z - .8), new P(x - half, top, z + .8), new P(x + half, top, z + .8) });
        // Ce qui est ouvert au départ, la première parcelle à bâtir et la route devant l'entrée.
        public Reach Start()
        {
            var list = new List<Reach> { CameraRig.Extent(new[] { new P(-8, 0, -15.5), new P(6, 0, -15.5) }) };
            int next = -1;
            for (int i = 0; i < site.facilities.Count; i++)
            {
                var f = site.facilities[i];
                if (f.openLevel > 0) list.Add(Outline(i));
                else if (f.zone == 0 && (next < 0 || f.levels[0].cost < site.facilities[next].levels[0].cost)) next = i;
            }
            list.Add(Outline(next, true));
            return Reach.Union(list);
        }
        // Tout ce qui est dégagé : segments de chemin, façades, route et parking.
        List<Clear> Clearings()
        {
            var r = new List<Clear>();
            void Seg(double ax, double az, double bx, double bz, double w) => r.Add(new Clear { line = true, ax = ax, az = az, bx = bx, bz = bz, w = w });
            void Box(double x0, double x1, double z0, double z1) => r.Add(new Clear { ax = x0, bx = x1, az = z0, bz = z1 });
            for (int i = 0; i < site.edges.Count; i++) if (s.walked[i]) { var e = site.edges[i]; PathNode a = site.nodes[e.a], b = site.nodes[e.b]; Seg(a.x, a.z, b.x, b.z, e.width / 2 + 1.5); }
            var pts = site.parking.centre.p;
            for (int i = 1; i < pts.Length; i++) Seg(pts[i - 1].x, pts[i - 1].z, pts[i].x, pts[i].z, 4.7);
            for (int i = 0; i < site.facilities.Count; i++) if (s.Raised(i)) { var f = site.facilities[i]; Box(f.x - f.w / 2 - 1.5, f.x + f.w / 2 + 1.5, f.z - 4.6, f.z + f.d + 1.2); }
            Box(-21, 15, -12, -6);
            var lot = LotShape();
            foreach (double m in lot.modules) { Box(-18.4, 18.4, m - 3.6, m + 3.6); Box(-18.4, -11.6, m, -14); Box(11.6, 18.4, m, -14); }
            foreach (var q in lot.spots) Box(q.x - 2.2, q.x + 2.2, Math.Min(q.z, q.z + q.nose * 4.6) - 2.6, Math.Max(q.z, q.z + q.nose * 4.6) + 1.2);
            Box(-2.6, 2.6, lot.deep - 1.5, -14);
            return r;
        }
        Lot LotShape()
        {
            var ids = site.parking.levels[s.state.parkingLevel - 1].places;
            var lot = new Lot { spots = site.parking.spots.Where(q => ids.Contains(q.id)).ToList() };
            foreach (var q in lot.spots) { double m = q.id < 20 ? -26.8 : -41.6; if (!lot.modules.Contains(m)) lot.modules.Add(m); }
            foreach (var q in lot.spots)
            {
                double w = q.id < 10 ? -19.4 : q.id < 30 ? -34.2 : -49;
                int at = lot.walks.FindIndex(o => o.z == w);
                if (at < 0) { at = lot.walks.Count; lot.walks.Add((w, 0, 0)); }
                var l = lot.walks[at];
                lot.walks[at] = (w, Math.Min(l.x0, q.x - 1), Math.Max(l.x1, q.x + 1.3));
            }
            lot.deep = lot.walks.Min(o => o.z);
            return lot;
        }
        static bool Inside(List<Clear> c, double x, double z)
        {
            foreach (var q in c)
                if (q.line)
                {
                    double dx = q.bx - q.ax, dz = q.bz - q.az, l = dx * dx + dz * dz, t = Js.Clamp(((x - q.ax) * dx + (z - q.az) * dz) / (l == 0 ? 1 : l), 0, 1), ex = x - q.ax - dx * t, ez = z - q.az - dz * t;
                    if (ex * ex + ez * ez < q.w * q.w) return true;
                }
                else if (x > q.ax && x < q.bx && z > q.az && z < q.bz) return true;
            return false;
        }
        long RaisedMask() { long m = 0; for (int i = 0; i < site.facilities.Count; i++) if (s.Raised(i)) m |= 1L << i; return m; }

        void Layout()
        {
            var c = Clearings();
            foreach (var t in trees)
            {
                bool open = Inside(c, t.x, t.z);
                if (open && t.cut == 0) t.cut = fresh ? time + .01 + Rnd(t.x, t.z) * .18 : -9;
                else if (!open) t.cut = 0;
            }
            opening = s.openings;
            parkingSeen = s.state.parkingLevel;
            raisedSeen = RaisedMask();
            growUntil = time + 4.5;
            // Limites de la caméra : ce qui est construit, avec un peu de forêt autour.
            double x0 = -14, x1 = 14, z0 = -30, z1 = 6;
            void See(double x, double z) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); z0 = Math.Min(z0, z); z1 = Math.Max(z1, z); }
            for (int i = 0; i < site.edges.Count; i++) if (s.walked[i]) { PathNode a = site.nodes[site.edges[i].a], b = site.nodes[site.edges[i].b]; See(a.x, a.z); See(b.x, b.z); }
            for (int i = 0; i < site.facilities.Count; i++) if (s.Raised(i)) { var f = site.facilities[i]; See(f.x - f.w / 2, f.z); See(f.x + f.w / 2, f.z + f.d); }
            See(0, LotShape().deep);
            bounds = new Bounds2 { x0 = x0 + 3, x1 = x1 - 3, z0 = z0 + 5, z1 = z1 - 2 };
            PlaceLamps();
            Build();
        }
        // Un élément du sol naît une fois et pousse en une seconde.
        double Age(string key, double wait = 0)
        {
            if (!births.TryGetValue(key, out double b)) births[key] = b = fresh ? time + .3 + wait : -9;
            return still ? 1 : Smooth((time - b) / .9);
        }
        void PlaceLamps()
        {
            lamps = new List<Lamp>();
            bool Blocked(double x, double z)
            {
                for (int i = 0; i < site.facilities.Count; i++) { var f = site.facilities[i]; if (s.Raised(i) && Math.Abs(x - f.x) < f.w / 2 + .5 && z > f.z - 3.4 && z < f.z + f.d + .5) return true; }
                return site.nodes.Any(n => Js.Hypot(n.x - x, n.z - z) < 1.9);
            }
            for (int i = 0; i < site.edges.Count; i++)
            {
                if (!s.walked[i]) continue;
                var e = site.edges[i];
                PathNode a = site.nodes[e.a], b = site.nodes[e.b];
                double l = Js.Hypot(b.x - a.x, b.z - a.z);
                int n = (int)Math.Floor(l / 6.5 + .6);
                for (int k = 0; k < n; k++)
                {
                    double t = (k + .5) / n, w = e.width / 2 + .5;
                    bool flat = Math.Abs(b.x - a.x) > Math.Abs(b.z - a.z);
                    double x = Mix(a.x, b.x, t) + (flat ? 0 : (k + i) % 2 != 0 ? w : -w), z = Mix(a.z, b.z, t) - (flat ? w : 0);
                    if (!Blocked(x, z) && z > -9 && !lamps.Any(o => Js.Hypot(o.x - x, o.z - z) < 4.4)) lamps.Add(new Lamp { x = x, z = z, key = "l" + i + "." + k });
                }
            }
        }
        void Build()
        {
            var p = site.parking;
            foreach (var b in still_.Values) b.Clear();
            Batch sol = still_["sol"], tapis = still_["tapis"], neige = still_["neige"], dalle = still_["dalle"], disque = still_["disque"], lampe = still_["lampe"], banc = still_["banc"], bonhomme = still_["bonhomme"];
            sol.Add(8, -.004, 0, 0, 320, 1, 320);
            void Strip(Batch batch, double ax, double az, double bx, double bz, double w, double y, double[] tint, double g)
            {
                double dx = bx - ax, dz = bz - az, l = Js.Hypot(dx, dz) * g;
                if (l > .01) batch.Add(ax + dx * g / 2, y, az + dz * g / 2, Math.Atan2(dx, dz), w, 1, l, 0, tint);
            }
            void Disc(double x, double z, double d, double y, double[] tint) => disque.Add(x, y, z, 0, d, 1, d, 0, tint);
            void Way(PathNode a, PathNode b, double w, double g)
            {
                if (g <= 0) return;
                Strip(tapis, a.x, a.z, b.x, b.z, w + 3.4, .006, null, g);
                Strip(dalle, a.x, a.z, b.x, b.z, w + .4, .016, EDGE, g); Strip(dalle, a.x, a.z, b.x, b.z, w, .026, PATH, g);
                foreach (var (x, z) in new[] { (a.x, a.z), (Mix(a.x, b.x, g), Mix(a.z, b.z, g)) }) { neige.Add(x, .006, z, 0, w + 3.4, 1, w + 3.4); Disc(x, z, w + .4, .016, EDGE); Disc(x, z, w, .026, PATH); }
            }
            double Dist(int n) => Js.Hypot(site.nodes[n].x, site.nodes[n].z + 7);
            double start = 1e9;
            for (int i = 0; i < site.edges.Count; i++) if (s.walked[i] && !births.ContainsKey("e" + i)) start = Math.Min(start, Math.Min(Dist(site.edges[i].a), Dist(site.edges[i].b)));
            for (int i = 0; i < site.edges.Count; i++)
            {
                if (!s.walked[i]) continue;
                var e = site.edges[i];
                double da = Dist(e.a), db = Dist(e.b);
                bool near = da < db;
                // Un tronçon attend que le précédent l'ait rejoint.
                double g = Age("e" + i, (Math.Min(da, db) - start) / 14);
                Way(site.nodes[near ? e.a : e.b], site.nodes[near ? e.b : e.a], e.width, g);
            }
            // Parvis : de la rue à la façade, sur toute la largeur du bâtiment.
            for (int i = 0; i < site.facilities.Count; i++)
            {
                if (!s.Raised(i)) continue;
                var k = site.facilities[i];
                double g = Age("f" + i, 1), w = k.w * .94;
                bool gate = i == s.gate;
                double a = gate ? -14.2 : k.x - w / 2, b = gate ? -1 : k.x + w / 2, c = gate ? -6.2 : k.street, d = gate ? -1.6 : k.z + .4;
                double x = (a + b) / 2, W = (b - a) * g, D = (d - c) * g, z = (c + d) / 2;
                if (g <= 0) continue;
                tapis.Add(k.x, .007, k.z + k.d / 2 - 1.4, 0, (k.w + 2.6) * g, 1, (k.d + 5.4) * g);
                dalle.Add(x, .015, z, 0, W + .4, 1, D + .4, 0, EDGE); dalle.Add(x, .025, z, 0, W, 1, D, 0, PATH);
            }
            // La place des arrivées : navette à droite, traîneau à gauche.
            dalle.Add(-2, .015, -8, 0, 33.4, 1, 4.6, 0, EDGE); dalle.Add(-2, .025, -8, 0, 33, 1, 4.2, 0, PATH);
            tapis.Add(-2, .006, -8.4, 0, 37, 1, 6.4);
            // Route.
            var pts = p.centre.p;
            for (int i = 1; i < pts.Length; i++)
            {
                P a = pts[i - 1], b = pts[i];
                Strip(tapis, a.x, a.z, b.x, b.z, 9.6, .004, null, 1); Strip(dalle, a.x, a.z, b.x, b.z, 6.6, .02, ROAD, 1);
                if (i < pts.Length - 1) { neige.Add(b.x, .004, b.z, 0, 9.6, 1, 9.6); Disc(b.x, b.z, 6.6, .02, ROAD); }
            }
            for (double d = 1; d < p.centre.length; d += 3.2) { P a = p.centre.At(d), h = p.centre.Heading(d); if (Math.Abs(a.x) > 2.6 || a.z < -15) dalle.Add(a.x, .03, a.z, Math.Atan2(h.x, h.z), .14, 1, 1.5, 0, WHITE); }
            // Parking : allées, places et passages, qui s'étendent avec le niveau.
            var lot = LotShape();
            foreach (double m in lot.modules)
            {
                double g = Age("m" + Js.Text(m)), top = m == -26.8 ? -14 : -26.8;
                if (g <= 0) continue;
                tapis.Add(0, .004, m, 0, 38 * g, 1, 9 * g);
                dalle.Add(0, .0195, m, 0, 34.4 * g, 1, 4.8, 0, LOT);
                foreach (int x in new[] { -15, 15 }) { tapis.Add(x, .004, (m + top) / 2, 0, 7, 1, (top - m + 4) * g); dalle.Add(x, .0195, (m - 2.4 + top) / 2, 0, 4.4, 1, (top - m + 2.4) * g, 0, LOT); }
                foreach (int x in new[] { -9, 6 }) dalle.Add(x, .03, m, Math.PI / 2, .16, 1, 1.4 * g, 0, WHITE);
            }
            var walk = new List<(double ax, double az, double bx, double bz, double g)>();
            foreach (var (z, x0, x1) in lot.walks) { double g = Age("w" + Js.Text(z) + "." + Js.Text(Js.Round(x0))); walk.Add((0, z, x0, z, g)); walk.Add((0, z, x1, z, g)); }
            walk.Add((0, -17.6, 0, lot.deep, Age("d" + Js.Text(lot.deep))));
            foreach (var (ax, az, bx, bz, g) in walk) if (g > 0) { Strip(tapis, ax, az, bx, bz, 4.6, .005, null, g); Strip(dalle, ax, az, bx, bz, 1.9, .0205, EDGE, g); Strip(dalle, ax, az, bx, bz, 1.6, .0275, PATH, g); }
            foreach (var q in lot.spots)
            {
                double g = Age("s" + q.id);
                if (g <= 0) continue;
                tapis.Add(q.x, .0045, q.z, 0, 4.6 * g, 1, 7 * g);
                dalle.Add(q.x, .0197, q.z - q.nose * .4, 0, 2.36 * g, 1, 5 * g, 0, LOT);
                foreach (double o in new[] { -1.175, 1.175 }) dalle.Add(q.x + o, .0285, q.z, 0, .1, 1, 4 * g, 0, WHITE);
            }
            void Zebra(double z) { for (int k = -2; k <= 2; k++) dalle.Add(k * .62, .033, z, 0, .36, 1, z == -14 ? 6 : 4.4, 0, WHITE); }
            Zebra(-14);
            foreach (double m in lot.modules) if (lot.deep < m) { dalle.Add(0, .0296, m, 0, 3.2, 1, 4.8, 0, LOT); Zebra(m); }
            for (int i = 0; i < Paysage.PEAKS.Count; i++) { var q = Paysage.PEAKS[i]; still_[i % 2 != 0 ? "sommet-b" : "sommet-a"].Add(q.x, -.2, q.z, i * 1.7, q.w, q.h, q.w); }
            // Forêt.
            foreach (var t in trees)
            {
                double k = 1;
                if (t.cut != 0) { k = still || t.cut < 0 ? 0 : 1 - Smooth((time - t.cut) / .45); if (k <= 0) continue; }
                double w = t.h * (.94 + .16 * k);
                still_[t.k].Add(t.x, 0, t.z, t.a, w * k, t.h * k, w * k);
            }
            foreach (var l in lamps) { double g = Age(l.key, .8); if (g > 0) lampe.Add(l.x, 0, l.z, 0, g, g, g); }
            still_["kiosque"].Add(3.5, .03, -5.2, 0, 1.25, 1.25, 1.25);
            still_["porte"].Add(0, 0, -3.9);
            string text = Title;
            if (text != named) { named = text; e.Upload("enseigne", Models.Name(text)); }
            still_["enseigne"].Add(0, 0, -3.9);
            bonhomme.Add(3.3, 0, 1.6, 2.7); bonhomme.Add(-19.6, 0, -9.4, 2.6, .9, .9, .9);
            banc.Add(9, .02, -6.2, Math.PI); banc.Add(-13.4, .02, -6.3, Math.PI);
            foreach (var (x, z, k) in new[] { (5.2, .8, 1.0), (-19, -7, 1.2), (15.4, -7.4, .9) }) still_["rocher"].Add(x, 0, z, x, k, k, k);
            if (s.state.zones > 1) { bonhomme.Add(3.2, 0, 26.6, 3.4); banc.Add(-3, .02, 21.4); }
            if (s.state.zones > 2) bonhomme.Add(59.4, 0, 15, -1.9);
            if (s.state.zones > 3) banc.Add(3.4, .02, 41.4);
            if (nature)
                foreach (var f in site.facilities.Where((f, i) => f.zone < s.state.zones && !s.Raised(i)))
                {
                    still_["ecriteau"].Add(f.x, 0, f.z - .6, .12, 1.15, 1.15, 1.15);
                    foreach (int a in new[] { -1, 1 }) foreach (double z in new[] { f.z - .4, f.z + f.d - .2 }) still_["piquet"].Add(f.x + a * (f.w / 2 - .3), 0, z);
                }
            growing = time < growUntil && !still;
        }

        // Le nom sur l'arche : celui que la personne a donné, sinon celui du lieu.
        string Title { get { string t = (s.state.name ?? "").Trim(); return t.Length > 0 ? t : site.title; } }

        // ---------------------------------------------------------------- instances de chaque image
        internal Batch Get(string name)
        {
            if (moving.TryGetValue(name, out var b)) return b;
            moving[name] = b = new Batch(name, true);
            order.Add(b);
            return b;
        }
        readonly Dictionary<int, string> built = new Dictionary<int, string>();
        string Mesh(int i, int level)
        {
            if (built.TryGetValue(i * 16 + level, out var name)) return name;
            var f = site.facilities[i];
            name = f.id + "-" + level;
            if (!e.Has(name)) e.Upload(name, Models.Building(f, level));
            return built[i * 16 + level] = name;
        }
        static readonly string[] SAPIN = { "sapin0", "sapin1", "sapin2" }, EMBALLE = { "emballe0", "emballe1", "emballe2" };

        // Une personne en neuf pièces : le pivot de chaque membre tourne, le reste suit.
        internal void Person(double x, double y, double z, double yaw, Who o)
        {
            double k = o.k, c = Math.Cos(yaw), sn = Math.Sin(yaw), t = o.t;
            P Q(double dx, double dy, double dz) => new P(x + (dx * c + dz * sn) * k, y + dy * k, z + (dz * c - dx * sn) * k);
            // Chacun a son geste (`way`) et son rythme (`T`) ; deux voisins n'ont jamais le même. « Mouvements réduits » garde la posture et la calme.
            long own = (long)Math.Floor(Math.Abs(o.id)), way = (own * 2 + own / 5) % 5;
            double soft = still ? .15 : 1, T = time * (.85 + own * 53 % 7 * .07) * (still ? .35 : 1) + own * 1.9;
            double legA = 0, legB = 0, armA = .06, armB = -.06, lean = 0, up = 0, gaze = 0;
            switch (o.pose)
            {
                case "marche": { double a = Math.Sin(t * 5.2 / k); legA = a * .62; legB = -legA; armA = -a * .55; armB = a * .55; up = Math.Abs(Math.Cos(t * 5.2 / k)) * .03; break; }
                case "assis":
                    legA = legB = -1.45; up = -.36; armA = armB = -.55; gaze = Math.Sin(T * .7) * .45 * soft;
                    if (way == 0) armA = -.85 + Math.Sin(T * 2.6) * .32 * soft;
                    else if (way == 1) { armB = -.9 + Math.Sin(T * 2.1) * .28 * soft; lean = .05; }
                    else if (way == 2) lean = .03 + Math.Sin(T * 1.3) * .06 * soft;
                    else if (way == 3) armA = -.5 - Math.Max(0, Math.Sin(T * .8)) * 1.7 * soft;
                    else { armA = -.75; armB = -.35 + Math.Sin(T * 1.7) * .2 * soft; }
                    break;
                case "travail": legA = legB = -1.45; up = -.1; armA = -1.05 + Math.Sin(T * (5 + way * .6)) * .25 * soft; armB = -1.05 - Math.Sin(T * (5 + way * .6) + way) * .25 * soft; gaze = Math.Sin(T * .6) * .3 * soft; break;
                case "scie": lean = .42; armA = armB = -1.15 + Math.Sin(time * 9 + o.id) * .32; break;
                case "glisse": { double a = Math.Sin(time * 3.4 + o.id); legA = a * .5; legB = -a * .5; armA = -.7 + a * .3; armB = -.7 - a * .3; lean = .16; break; }
                case "monte":
                    legA = legB = -.55; armA = armB = -1; up = .02; gaze = Math.Sin(T * .8) * .5 * soft; lean = Math.Sin(T * 2.4) * .07 * soft;
                    if (way == 1) armA = -2.3 + Math.Sin(T * 6) * .35 * soft; else if (way == 3) armB = -2.1 + Math.Sin(T * 5) * .3 * soft; else if (way == 4) armA = -.6;
                    break;
                case "sert": armA = -.85 + Math.Sin(T * (3.2 + way * .5)) * .3 * soft; armB = (way % 2 != 0 ? -.5 : -.95) + Math.Cos(T * (2.6 + way * .4)) * .28 * soft; gaze = Math.Sin(T * .9) * .35 * soft; lean = way == 2 ? .1 : .02; break;
                default:
                    // Attendre dans le froid : changer de jambe, regarder autour, se frotter les mains, taper des pieds, faire signe.
                    up = Math.Sin(T * 1.7) * .006;
                    gaze = Math.Sin(T * (.5 + way * .09)) * .55 * soft;
                    if (way == 0) { double a = Math.Sin(T * .8) * .5 * soft; legA = a * .2 + .06; legB = -a * .2; armA = .12 + a * .16; armB = -.12 - a * .1; }
                    else if (way == 1) { armA = -1.05 + Math.Sin(T * 7) * .12 * soft; armB = -1.05 - Math.Sin(T * 7) * .12 * soft; lean = .05; }
                    else if (way == 2) { legA = -Math.Max(0, Math.Sin(T * 4)) * .34 * soft; legB = -Math.Max(0, -Math.Sin(T * 4)) * .34 * soft; armA = .1; armB = -.3; }
                    else if (way == 3) { double u = Math.Sin(T * .55); armA = u > .35 ? -.06 - (2.3 + Math.Sin(T * 8) * .3) * Math.Min(1, (u - .35) * 5) * soft : -.06; armB = .1; }
                    else { armB = -1.35 + Math.Sin(T * .9) * .12 * soft; armA = -.1; lean = -.04; gaze *= .4; }
                    break;
            }
            if (o.tree != 0) { armA = -2.2; armB = -2.2; }
            double hy = .5 + up, ln = Math.Sin(lean), lc = Math.Cos(lean);
            void Put(string name, double dx, double dy, double dz, double pitch, double[] tint = null, double side = 0) { P p = Q(dx, dy, dz); Get(name).Add(p.x, p.y, p.z, yaw + side, k, k, k, pitch, tint); }
            double spread = o.pose == "monte" ? .17 : .085;
            Put("jambe", -spread, hy, 0, legA, o.pants); Put("jambe", spread, hy, 0, legB, o.pants);
            Put("buste", 0, hy - .02, 0, lean, o.coat);
            double Y(double d) => hy - .02 + d * lc;
            double Z(double d) => d * ln;
            double shy = Y(.42), shz = Z(.42), hey = Y(.49), hez = Z(.49), hay = Y(.73), haz = Z(.73);
            Put("bras", -.22, shy, shz, armA, o.coat); Put("bras", .22, shy, shz, armB, o.coat);
            Put("tete", 0, hey, hez, lean * .4, o.skin, gaze);
            Put(o.cap, 0, hay, haz, lean * .4, o.hat, gaze);
            if (!o.beard) Put("cheveux", 0, hey + .02, hez, lean * .4, o.hair, gaze); else Put("barbe", 0, hey, hez, 0, null, gaze);
            if (o.apron) Put("tablier", 0, hy, .0, 0);
            if (o.skates) { Put("patins", -.085, .02, 0, 0); Put("patins", .085, .02, 0, 0); }
            if (o.saw) Put("scie", 0, Y(.18), .32 + Math.Sin(time * 9 + o.id) * .12, 0);
            if (o.tree != 0) { P p = Q(.17, shy + .1, -.62); double g = 1.5 * k, w = g * (o.net ? 1 : .8); Get((o.net ? EMBALLE : SAPIN)[o.tree - 1]).Add(p.x, p.y, p.z, yaw, w, g, w, 1.42); }
        }
        static Who LookOf(Visitor v)
        {
            int n = v.look;
            bool kid = n % 10 < 3;
            return new Who { id = v.id, k = kid ? .94 : 1.24 + n % 7 * .016, coat = COATS[n % 10], hat = COATS[(n * 7 + 3) % 10], pants = PANTS[(n >> 2) % 5], skin = SKIN[(n >> 3) % 5], hair = HAIR[(n >> 1) % 6] };
        }

        public void Frame(double dt, CameraRig camera, double alpha, bool calm, int flakes, double pixel, bool present)
        {
            var st = s.state;
            time += dt;
            if (stillSeen != calm) { stillSeen = still = calm; Build(); }
            if (Title != named) Build();
            if (s.openings != opening || st.parkingLevel != parkingSeen || RaisedMask() != raisedSeen) Layout();
            else if (growing) Build();
            foreach (var b in order) b.Clear();
            halos.Clear();
            dials.Clear();
            crew.Clear();
            double now = (s.Tick - 1 + alpha) * Session.STEP;

            // Les positions simulées trente fois par seconde sont lissées entre deux pas.
            if (stamp != s.Tick)
            {
                bool one = s.Tick - stamp == 1;
                foreach (var v in st.visitors)
                {
                    var w = s.Where(v);
                    var o = v.seen as Seen;
                    if (o == null) v.seen = o = new Seen();
                    o.a = one && o.ready ? o.b : w; o.b = w; o.ready = true;
                }
                stamp = s.Tick;
            }
            Buildings(now);
            foreach (var v in st.visitors) Visit(v, alpha);
            Cabins(dt);
            Traffic(now, dt);
            Sleighs(present);
            for (int i = coins.Count - 1; i >= 0; i--)
            {
                var c = coins[i];
                double a = (time - c.t) / .8;
                if (a >= 1) { coins.RemoveAt(i); continue; }
                double k = still ? 1 : Math.Min(1, a * 5) * (1 - Smooth((a - .7) / .3));
                Get("piece").Add(c.x, c.y + (still ? .4 : a * 1.1), c.z, time * 7, k, k, k, Math.PI / 2);
            }
            double night = Night(now);
            foreach (var l in lamps) halos.Add(l.x, .05, l.z, 4.6, 1, 1, 1, 0, WARM, .52);
            list.Clear();
            foreach (string n in FIXED) list.Add(still_[n]);
            if (nature) { foreach (string n in Nature.GROWS) list.Add(still_[n]); list.AddRange(around); }
            foreach (var b in order) if (b.n > 0) list.Add(b);
            e.Render(camera.View, Light(night), list, halos, time, flakes, pixel);
        }
        // Cinq minutes par journée, dont une petite moitié de soirée illuminée.
        double Night(double now) => still ? .16 : Smooth((-Math.Cos((now + 25) / 300 * TAU) + .05) / .9);
        static Sun Light(double n)
        {
            double dusk = Math.Max(0, 1 - Math.Abs(n - .42) / .42), l = Js.Hypot(-.56, .78, -.42);
            double[] color = Mix3(new[] { .66, .6, .5 }, new[] { .10, .13, .25 }, n), sky = Mix3(new[] { .5, .555, .65 }, new[] { .21, .26, .43 }, n), bounce = Mix3(new[] { .44, .46, .54 }, new[] { .17, .19, .32 }, n);
            color[0] += .2 * dusk; color[1] += .03 * dusk; sky[0] += .05 * dusk; bounce[0] += .1 * dusk; bounce[1] += .02 * dusk;
            return new Sun { dir = new[] { -.56 / l, .78 / l, -.42 / l }, color = color, sky = sky, bounce = bounce, night = n, clear = Mix3(new[] { .83, .9, .95 }, new[] { .16, .2, .33 }, n) };
        }

        void Buildings(double now)
        {
            for (int i = 0; i < site.facilities.Count; i++)
            {
                var f = site.facilities[i];
                var st = s.state.facilities[i];
                if (st.level > 0)
                {
                    double pop = still ? 1 : (time - (pops.TryGetValue(i, out double at) ? at : -9)) / .5, k = pop >= 1 ? 1 : .55 + .45 * Smooth(pop) + Math.Sin(pop * Math.PI) * .09;
                    Get(Mesh(i, st.level)).Add(f.x, .005, f.z, 0, 1, k, 1);
                    halos.Add(f.x, .055, f.z + (f.mode == "guichet" ? .4 : f.d * .4), f.w * .82, 1, 1, 1, 0, WARM, .62);
                    Life(f, i, st, now);
                }
                if (st.finishAt != 0)
                {
                    double g = s.BuildProgress(i), h = f.id == "grand-sapin" ? 9 : 4.4;
                    Get("chantier").Add(f.x, 0, f.z + f.d / 2, 0, f.w + .5, .8 + h * g, f.d + .5);
                    if (st.level == 0)
                    {
                        dials.Add(new Dial { x = f.x, y = 2.5 + h * g, z = f.z + f.d / 2, t = g, big = true });
                        for (int k = 0; k < 2; k++) Person(f.x + (k - .5) * f.w * .5, 0, f.z - .5, 0, new Who { id = i + k * 3, pose = "scie", k = 1.28, coat = COATS[3], pants = PANTS[0], skin = SKIN[k], hair = HAIR[0], cap = "casquette", hat = COATS[9], saw = true });
                    }
                    else dials.Add(new Dial { x = f.x, y = 4.6, z = f.z + 1, t = g, big = true });
                }
            }
        }
        double Cycle(int i, double now)
        {
            var f = s.state.facilities[i];
            if (f.runUntil == 0) return 0;
            double d = Math.Max(1, Js.Round(s.Seconds(i, f.level, f.speed) * HZ));
            return Js.Clamp((now * HZ - f.runUntil + d) / d, 0, 1);
        }
        // La rangée où travaille l'équipe d'un bâtiment, aux pieds et à la tête : un cadran de client passe au-dessus, quel que soit le geste.
        static Row? RowOf(Facility f)
        {
            if (f.mode == "guichet") return new Row { z = .98, y = .02, top = 1.98 };
            if (f.mode == "poste") return f.job == "noel" ? new Row { z = f.d - 2.8, y = .3, top = 2.4 } : new Row { z = f.d - 2.55, y = .12, top = 2.08 };
            return null;
        }
        // Les enseignes : aucun cadran ne s'y pose. Chaque panneau est un rectangle debout.
        public List<Plate> Signs()
        {
            var r = new List<Plate> { new Plate { x = 0, z = -4, w = 3.05, y0 = 3.86, y1 = 6.34 } };
            for (int i = 0; i < site.facilities.Count; i++)
            {
                var f = site.facilities[i];
                int l = s.state.facilities[i].level;
                void Add(double x, double z, double w, double y0, double y1) => r.Add(new Plate { x = f.x + x, z = f.z + z, w = w, y0 = y0, y1 = y1 });
                if (l == 0) continue;
                if (f.id == "accueil") Add(0, 1.2, 2.45, Models.HallHeight(l), Models.HallHeight(l) + 1.06);
                else if (f.mode == "guichet") Add(0, 1.75, .85, 4.3 + l * .24, 6 + l * .24);
                else if (f.mode == "champ") Add(f.w * .1, 0, 1.35, 2.5, 3.3);
                else if (f.mode == "cabine") Add(0, .3, .75, 3.6, 4.4);
                else if (f.id == "auberge") Add(0, f.d - 2.2, 1.7, 4.75, 5.65);
                else if (f.mode == "poste") Add(0, f.d - 1.5, .7, f.id == "pere-noel" ? 6 : 4.3, f.id == "pere-noel" ? 7.4 : 6);
            }
            // Le visage et le buste de chaque employé : un cadran monté au-dessus de sa rangée peut en rencontrer une autre.
            foreach (var p in crew) r.Add(new Plate { x = p.x, z = p.z, w = .2 * p.k, y0 = p.y + .5 * p.k, y1 = p.y + 1.5 * p.k });
            return r;
        }
        void Staff(Facility f, double x, double z, double yaw, int id, string pose = "sert", double y = .02, double k = 1.28, string cap = "casquette", double[] hat = null, double[] coat = null)
        {
            var job = Tones.Hex(JOBS[f.job]);
            crew.Add(new Hand { x = f.x + x, y = y, z = f.z + z, k = k });
            Person(f.x + x, y, f.z + z, yaw, new Who { id = id + f.w, pose = pose, k = k, coat = coat ?? job, pants = PANTS[0], skin = SKIN[id * 3 % 5], hair = HAIR[id % 6], cap = cap, hat = hat ?? job, apron = APRONS.Contains(f.job) });
        }
        void Life(Facility f, int i, Works st, double now)
        {
            var spec = f.levels[st.level - 1];
            var places = spec.places;
            switch (f.mode)
            {
                case "guichet": for (int k = 0; k < places.Length; k++) Staff(f, places[k].ride[0].x, .98, Math.PI, k); break;
                case "champ":
                {
                    string m = SAPIN[f.tree];
                    for (int k = 0; k < places.Length; k++)
                    {
                        var p = places[k];
                        double g = s.Growth(i, k), x = f.x + p.tree[0], z = f.z + p.tree[1], h = 2.5 + Rnd(k, f.w) * .6;
                        Get("souche").Add(x, .05, z, k);
                        if (g < .1) continue;
                        double b = g >= 1 ? 1 : .16 + .8 * Math.Pow((g - .1) / .9, .8), fall = sawing.TryGetValue(i * 64 + k, out double v) && v > .86 ? Smooth((v - .86) / .14) * 1.35 : 0;
                        Get(m).Add(x, .05, z, fall != 0 ? Math.PI / 2 : k * 1.7, h * b * .84, h * b, h * b * .84, fall);
                    }
                    // De jeunes pousses annoncent les rangs des prochains niveaux.
                    var last = f.levels[f.levels.Length - 1].places;
                    for (int j = 0; j < last.Length; j++)
                    {
                        var p = last[j].tree;
                        bool free = true;
                        foreach (var q in places) if (!(Js.Hypot(q.tree[0] - p[0], q.tree[1] - p[1]) > 1.5)) { free = false; break; }
                        if (free) Get(m).Add(f.x + p[0], .05, f.z + p[1], j, .8, .72 + Rnd(j, 3) * .2, .8);
                    }
                    double far = double.NegativeInfinity;
                    foreach (var p in last) far = Math.Max(far, p.tree[1]);
                    for (double z = far + 1.7; z < f.d - .8; z += 1.5) for (double x = -f.w / 2 + 1.3; x < f.w / 2 - 2.4; x += 1.45) Get(m).Add(f.x + x, .05, f.z + z, x * 3, .62, .62 + Rnd(x, z) * .22, .62);
                    Staff(f, f.w / 2 - 2.4, -.7, Math.PI + .3, 1, "debout", cap: "bonnet", hat: COATS[0]);
                    break;
                }
                case "poste":
                {
                    double back = f.d - 2.2;
                    if (f.job == "noel")
                    {
                        Person(f.x, .5, f.z + back - .6, Math.PI, new Who { id = 5, pose = "assis", k = 1.6, coat = COATS[0], pants = COATS[0], skin = SKIN[0], hair = WHITE, hat = COATS[0], beard = true });
                        for (int k = -1; k <= 1; k += 2) if (st.speed > (k > 0 ? 2 : 0)) Staff(f, k * 2, back - .5, Math.PI, 2 + k, y: .12, k: .95, coat: COATS[2], hat: COATS[2], cap: "bonnet");
                    }
                    else
                        for (int k = 0; k < Math.Min(4, 1 + (st.speed >> 1) + (st.level >> 2)); k++)
                        {
                            double t = Math.Sin(time * .35 + k * 2.1) * .5 + .5, x = still ? (k - 1) * 2 : (t - .5) * (f.w - 3) * .8;
                            Staff(f, x * (k % 2 != 0 ? 1 : -1), back - .35 - k * .02, Math.PI, k, y: .12, cap: f.job == "chef" ? "toque" : "casquette");
                        }
                    if (f.id == "verrerie") halos.Add(f.x, .16, f.z + f.d - 3, 3.6, 1, 1, 1, 0, OVEN, .8);
                    break;
                }
                default: Staff(f, f.mode == "cabine" ? f.w / 2 - .4 : f.w * .1 + 1.5, f.mode == "cabine" ? -.4 : -.9, Math.PI, 2, "debout"); break;
            }

            if (f.mode == "manege")
            {
                double t = Cycle(i, now), turn = t * 4 * TAU;
                Get("manege-toit").Add(f.x, 0, f.z + f.d / 2, -turn);
                for (int k = 0; k < places.Length; k++)
                {
                    double a = places[k].angle + turn, x = f.x + Math.Cos(a) * 3.5, z = f.z + f.d / 2 + Math.Sin(a) * 3.5, y = .36 + (t > 0 && t < 1 && !still ? Math.Sin(time * 3.2 + k * 1.7) * .13 : 0);
                    Get("renne").Add(x, y, z, -a, .92, .92, .92);
                    Get("barre-renne").Add(x, .1, z);
                }
                if (t > 0) dials.Add(new Dial { x = f.x, y = 7.4, z = f.z + f.d / 2, t = t, big = true });
            }
            else if (f.mode == "train")
            {
                var loop = SiteMap.TrainLoop(f);
                double t = Cycle(i, now), run = t * 2 % 1 * loop.length;
                int cars = (int)Math.Ceiling(spec.slots / 2.0);
                for (int k = -1; k < cars; k++)
                {
                    double d = (11.2 - k * 1.5 + run + loop.length * 2) % loop.length;
                    P p = loop.At(d), a = loop.At((d + .5) % loop.length), b = loop.At((d - .5 + loop.length) % loop.length);
                    Get(k < 0 ? "loco" : "wagon").Add(f.x + p.x, 0, f.z + p.z, Math.Atan2(a.x - b.x, a.z - b.z), 1, 1, 1, 0, SEATS[(k + 6) % 6]);
                    if (k < 0 && t > 0 && !still) Smoke(f.x + p.x, 1.6, f.z + p.z, .6);
                }
                if (t > 0) dials.Add(new Dial { x = f.x, y = 4.4, z = f.z + f.d - .5, t = t, big = true });
            }
            else if (f.mode == "spirale")
            {
                var loop = SiteMap.SpiralLoop(f);
                double L = loop.length, t = Cycle(i, now);
                for (int k = 0; k < Math.Ceiling(spec.slots / 2.0); k++)
                {
                    double d = (SiteMap.Gondola(k) + t * L) % L;
                    P p = loop.At(d), a = loop.At((d + .5) % L), b = loop.At((d - .5 + L) % L);
                    double n = Js.Hypot(a.x - b.x, a.z - b.z);
                    Get("nacelle").Add(f.x + p.x, p.y + .08, f.z + p.z, Math.Atan2(a.x - b.x, a.z - b.z), 1, 1, 1, -Math.Atan2(a.y - b.y, n), SEATS[k % 6]);
                }
                halos.Add(f.x, .13, f.z + f.d / 2, 15, 1, 1, 1, 0, WARM, .6);
                if (t > 0) dials.Add(new Dial { x = f.x, y = 19.4, z = f.z + f.d / 2, t = t, big = true, low = new P(f.x + 6, 1.2, f.z + .8) });
            }
            else if (f.mode == "patin") halos.Add(f.x, .09, f.z + f.d / 2, 9, 1, 1, 1, 0, COLD, .5);
            if (still) return;
            if (f.id == "chocolat") Smoke(f.x + 1.6, 5.3 + st.level * .2, f.z + 3.7, .8);
            if (f.id == "gaufres") Smoke(f.x - 2, 5.3 + st.level * .2, f.z + 3.9, .8);
            if (f.id == "auberge") Smoke(f.x + 3.6, 7.2, f.z + 8.8, 1);
            if (f.id == "verrerie") Smoke(f.x - 3.4, 6, f.z + 7.8, 1.1);
        }
        static readonly double[] OVEN = { 1, .42, .12 }, COLD = { .55, .8, 1 }, BEAM = { 1, .9, .65 };
        void Smoke(double x, double y, double z, double k)
        {
            for (int j = 0; j < 4; j++) { double t = (time * .28 + j / 4.0 + x * .13) % 1, r = k * (.35 + t * .9) * (1 - Math.Max(0, t - .7) / .3); Get("fumee").Add(x + t * .9, y + t * 2.6, z, j, r, r, r); }
        }

        // Une cabine reste fermée pendant l'usage ; sa porte s'ouvre pour qui arrive ou repart, puis se referme derrière lui.
        readonly HashSet<int> ajar = new HashSet<int>();
        internal readonly Dictionary<int, double> hinge = new Dictionary<int, double>();
        void Pass(Visitor v, double z) { if (v.goal >= 0 && v.slot >= 0 && z - site.facilities[v.goal].z > -1.15 && v.phase != Phase.file && v.phase != Phase.marche && v.phase != Phase.retrait) ajar.Add(v.goal * 64 + v.slot); }
        void Cabins(double dt)
        {
            for (int i = 0; i < site.facilities.Count; i++)
            {
                var f = site.facilities[i];
                int l = s.state.facilities[i].level;
                if (f.mode != "cabine" || l == 0) continue;
                var places = f.levels[l - 1].places;
                for (int k = 0; k < places.Length; k++)
                {
                    int key = i * 64 + k;
                    double want = ajar.Contains(key) ? 1 : 0, was = hinge.TryGetValue(key, out double h) ? h : want, now = still ? want : Js.Clamp(was + Js.Clamp(want - was, -dt * 3.5, dt * 3.5), 0, 1);
                    hinge[key] = now;
                    Get("battant").Add(f.x + places[k].ride[0].x - .36, .205, f.z + .27, 1.75 * Smooth(now), 1, 1, 1, 0, CABIN[k % 2]);
                }
            }
            ajar.Clear();
        }

        void Visit(Visitor v, double alpha)
        {
            var q = v.seen as Seen;
            if (q == null || !q.ready) return;
            Spot a = q.a, b = q.b;
            if (v.goal >= 0 && v.phase == Phase.usage && site.facilities[v.goal].role == "field") { q.saw = v.goal * 64 + v.slot; sawing[q.saw] = b.progress; }
            else if (q.saw >= 0) { sawing.Remove(q.saw); q.saw = -1; }
            bool far = Math.Abs(a.at.x - b.at.x) + Math.Abs(a.at.z - b.at.z) > 1.5;
            double t = far ? 1 : alpha, x = Mix(a.at.x, b.at.x, t), y = Mix(a.at.y, b.at.y, t), z = Mix(a.at.z, b.at.z, t);
            q.x = x; q.z = z; q.y = y; q.placed = true;
            if (b.pose == "cache") { if (b.progress < .03 || b.progress > .965) Pass(v, z); return; }
            double want = Math.Atan2(b.face.x, b.face.z);
            if (!q.turned) { q.yaw = want; q.turned = true; }
            double turn = (want - q.yaw) % TAU;
            if (turn > Math.PI) turn -= TAU;
            if (turn < -Math.PI) turn += TAU;
            q.yaw += turn * (b.pose == "marche" || b.moving ? .25 : .4);
            var o = q.who ?? (q.who = LookOf(v));
            o.pose = b.pose == "debout" && b.moving ? "marche" : b.pose;
            o.t = v.walked;
            o.tree = v.tree; o.net = v.net;
            o.skates = b.pose == "glisse";
            o.saw = b.pose == "scie" && b.progress < .9;
            if (v.phase == Phase.assis && b.pose == "glisse") o.pose = "debout";
            Person(x, y + .02, z, q.yaw, o);
            if (v.goal >= 0 && site.facilities[v.goal].mode == "cabine") Pass(v, z);
            if (v.phase == Phase.usage && !site.facilities[v.goal].batch)
            {
                var f = site.facilities[v.goal];
                var row = RowOf(f);
                if (row is Row r) { r.z += f.z; row = r; }
                dials.Add(new Dial { x = x, y = y + 1.85 * o.k, z = z, t = b.progress, row = row });
            }
        }
        // Où la vue a dessiné ce visiteur, pour la caméra qui le suit.
        public static bool Position(Visitor v, out double x, out double z) { var q = v.seen as Seen; x = q?.x ?? 0; z = q?.z ?? 0; return q != null && q.placed; }

        void Traffic(double now, double dt)
        {
            foreach (var c in s.state.cars)
            {
                var p = s.CarPose(c, now);
                double yaw = Math.Atan2(p.nose.x, p.nose.z);
                Get("voiture").Add(p.at.x, .03, p.at.z, yaw, 1, 1, 1, 0, CARS[c.look % 6]);
                double open = s.DoorOpen(c) ? 1 : 0;
                c.door = still || c.door < 0 ? open : Js.Clamp(c.door + Js.Clamp(open - c.door, -dt * 3.2, dt * 3.2), 0, 1);
                // Les passagers descendent à droite quand la voiture regarde l'entrée, à gauche dans l'autre sens : toujours vers l'est.
                if (c.door > 0) { int e = p.nose.z >= 0 ? 1 : -1; Get("portiere").Add(p.at.x + p.nose.z * e * .75 + p.nose.x * .42, .35, p.at.z - p.nose.x * e * .75 + p.nose.z * .42, yaw - e * 1.15 * Smooth(c.door), 1, 1, 1, 0, CARS[c.look % 6]); }
                for (int k = 0; k < Math.Min(2, c.trees); k++)
                {
                    double o = k != 0 ? .26 : c.trees > 1 ? -.26 : 0;
                    Get((c.net ? EMBALLE : SAPIN)[Math.Max(0, c.kind)]).Add(p.at.x + p.nose.z * o - p.nose.x * 1.25, 1.55, p.at.z - p.nose.x * o - p.nose.z * 1.25, yaw, 1.3, 2.3, 1.3, Math.PI / 2);
                }
                if (c.phase != CarPhase.garee) halos.Add(p.at.x + p.nose.x * 3, .06, p.at.z + p.nose.z * 3, 2.6, 1, 1, 1, 0, BEAM, .5);
            }
            if (s.Shuttle(now) is Drive bus) { Get("navette").Add(bus.at.x, .03, bus.at.z, Math.Atan2(bus.nose.x, bus.nose.z)); halos.Add(bus.at.x + bus.nose.x * 4.6, .06, bus.at.z + bus.nose.z * 4.6, 3.4, 1, 1, 1, 0, BEAM, .5); }
        }
        void Sleigh(double x, double y, double z, double yaw, double k, double pitch = 0)
        {
            Get("traineau").Add(x, y, z, yaw, k, k, k, pitch);
            double c = Math.Cos(yaw), sn = Math.Sin(yaw);
            for (int r = 0; r < 3; r++)
                foreach (double o in new[] { -.5, .5 })
                {
                    double d = (4 + r * 1.9) * k;
                    Get("renne").Add(x + sn * d + c * o * k * 1.3, y - Math.Tan(pitch) * d + (y > .5 && !still ? Math.Sin(time * 7 + r) * .08 : 0), z + c * d - sn * o * k * 1.3, yaw, k, k, k, pitch);
                }
            Person(x + sn * 1.1 * k, y + 1.05 * k, z + c * 1.1 * k, yaw, new Who { id = 1, pose = "assis", k = 1.5 * k, coat = COATS[0], pants = COATS[0], skin = SKIN[0], hair = WHITE, hat = COATS[0], beard = true });
        }
        void Sleighs(bool present)
        {
            double p = s.CoachProgress;
            if (p > 0) { double u = 1 - Smooth(p); bool leaving = s.state.coachEnd > 0; Sleigh(-17.6 + (leaving ? 34 : -34) * u, .02 + 20 * Math.Pow(u, .6), -9.5 + 5 * u, Math.PI / 2, .86, still ? 0 : (leaving ? -.3 : .3) * Math.Sin(u * Math.PI)); }
            gift = null;
            if (!present) return;
            // Le petit traîneau tourne au-dessus de l'entrée tant que son cadeau attend.
            double a = still ? -1.2 : time * .32, x = 1 + Math.Cos(a) * 9, z = -1 + Math.Sin(a) * 8.5;
            Sleigh(x, 7.2, z, Math.Atan2(-Math.Sin(a) * 9, Math.Cos(a) * 8.5), .62);
            gift = (x, 7.8, z);
        }

        // Ce qui se trouve sous le doigt.
        public Hit Pick(CameraRig camera, double px, double py)
        {
            bool Near(double x, double y, double z, double r) { var q = camera.Project(x, y, z); return Js.Hypot(q.x - px, q.y - py) < r; }
            if (gift is (double, double, double) h && Near(h.x, h.y, h.z, 58)) return new Hit { kind = "traineau" };
            if (Near(3.5, 1.2, -5.2, 26)) return new Hit { kind = "parc" };
            double best = double.PositiveInfinity;
            int found = -1;
            for (int i = 0; i < site.facilities.Count; i++)
            {
                if (!s.Raised(i)) continue;
                var f = site.facilities[i];
                double top = f.id == "grand-sapin" ? 13 : f.mode == "champ" ? 2.2 : f.mode == "patin" ? 1.4 : 3.8, inset = f.id == "grand-sapin" ? 3.4 : 0, t = camera.Hit(px, py, f.x - f.w / 2 + inset, f.x + f.w / 2 - inset, top, f.z - .6, f.z + f.d - inset);
                if (t < best) { best = t; found = i; }
            }
            if (found >= 0) return new Hit { kind = "batiment", index = found };
            // Une parcelle libre se touche aussi : sa fiche montre ce qu'on y construira, sans rien dépenser.
            if (nature)
                for (int i = 0; i < site.facilities.Count; i++)
                {
                    var f = site.facilities[i];
                    if (f.zone < s.state.zones && !s.Raised(i) && camera.Hit(px, py, f.x - f.w / 2, f.x + f.w / 2, .6, f.z - 1, f.z + f.d) < double.PositiveInfinity) return new Hit { kind = "batiment", index = i };
                }
            var g = camera.Ground(px, py);
            var lot = LotShape();
            if (g.z < -17.4 && g.z > lot.deep - 1.5 && Math.Abs(g.x) < 17.4 || Math.Abs(g.x - 12) < 4 && g.z < -6.4 && g.z > -11.6) return new Hit { kind = "parking" };
            return null;
        }
    }
}
