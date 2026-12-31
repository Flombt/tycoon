using System;
using System.Collections.Generic;
using System.Linq;

namespace Vallee
{
    // Ce que montre la carte sur chaque écran, avec le paysage de Unity, et ce que disent les fiches. Témoin JavaScript : tests/page.js.
    static class Screens
    {
        sealed class Blank : IEngine
        {
            readonly HashSet<string> meshes = new HashSet<string>();
            public bool Has(string mesh) => meshes.Contains(mesh);
            public void Upload(string name, Model m) => meshes.Add(name);
            public void Render(Look v, Sun sun, List<Batch> list, Batch halos, double time, int flakes, double pixel) { }
        }
        static readonly (int w, int h)[] SCREENS = { (486, 864), (390, 844), (360, 640), (1280, 800) };
        static readonly Site site = SiteMap.Make();
        static readonly CameraRig c = new CameraRig { south = Nature.SOUTH };
        static World world;
        static int bad;
        static string T(double v, int n = 1) => v.ToString("F" + n, Js.Inv);
        static void Need(bool ok, string what) { if (!ok) throw new Exception(what); }
        static void Check(string name, Func<string> f)
        {
            try { string more = f(); Console.WriteLine("ok      " + name + (more.Length > 0 ? " · " + more : "")); }
            catch (Exception e) { bad++; Console.WriteLine("ÉCHEC   " + name + " · " + e.Message); }
        }
        static void Show(Session s)
        {
            world = new World(new Blank(), s, true);
            c.first = c.first ?? world.Start();
            c.bounds = world.bounds;
            world.Frame(1 / 30.0, c, 0, false, 0, 1, false);
        }
        static void Screen(int w, int h) { c.width = 1; c.Resize(w, h); c.Home(); }
        static Area Free(int w, int h) => w < h ? new Area(8, w - 8, 66, h * .305 - 20) : new Area(12, w - 460, 16, h - 84);
        static Area Around(int i, int level)
        {
            var f = site.facilities[i];
            var q = new Area(1e9, -1e9, 1e9, -1e9);
            void Add(double x, double y, double z) { var p = c.Project(x, y, z); q.x0 = Math.Min(q.x0, p.x); q.x1 = Math.Max(q.x1, p.x); q.y0 = Math.Min(q.y0, p.y); q.y1 = Math.Max(q.y1, p.y); }
            void All(Model m, double z) { for (int k = 0; k < m.v.Count; k += 10) Add(f.x + m.v[k], m.v[k + 1], z + m.v[k + 2]); }
            All(Models.Building(f, level), f.z);
            if (f.mode == "manege") All(Models.Simple("manege-toit"), f.z + f.d / 2);
            if (f.mode == "spirale") foreach (var p in SiteMap.SpiralLoop(f).p) Add(f.x + p.x, p.y + 1.5, f.z + p.z);
            return q;
        }
        public static int Run()
        {
            Check("à l’ouverture, tout ce qui est ouvert tient à l’écran et les personnages restent lisibles", () =>
            {
                List<string> told = new List<string>(), wrong = new List<string>();
                foreach (var (w, h) in SCREENS)
                {
                    Show(new Session(site));
                    Screen(w, h);
                    for (int i = 0; i < site.facilities.Count; i++) if (site.facilities[i].openLevel > 0) { var q = Around(i, 1); if (q.x0 < 0 || q.x1 > w || q.y0 < 0 || q.y1 > h) wrong.Add($"{w}×{h} : {site.facilities[i].id} de {T(q.x0, 0)} à {T(q.x1, 0)} sur {w}"); }
                    double scale = h / 2.0 / c.h;
                    if (scale < 9) wrong.Add($"{w}×{h} : {T(scale)} pixels par mètre");
                    told.Add($"{w}×{h} {T(scale)}");
                }
                Need(wrong.Count == 0, string.Join(" ; ", wrong));
                return "pixels par mètre : " + string.Join(", ", told);
            });
            Check("une fiche ouverte montre le bâtiment entier, faîte et pièces mobiles compris", () =>
            {
                var wrong = new List<string>();
                int n = 0;
                foreach (var (w, h) in SCREENS)
                {
                    Show(Session.Complete(site, 0));
                    Screen(w, h);
                    var a = Free(w, h);
                    for (int i = 0; i < site.facilities.Count; i++) foreach (bool far in new[] { false, true })
                    {
                        c.Home();
                        if (far) { c.x = 30; c.z = 30; c.h = 14; }
                        var shape = world.Outline(i);
                        if (!c.Sees(shape, a)) c.Show(shape, a, c.Portrait ? Math.Min(c.h, 19) : c.h);
                        for (int k = 0; k < 400 && c.Gliding; k++) c.Update(.1, false);
                        var q = Around(i, 5);
                        double over = Math.Max(Math.Max(a.x0 - q.x0, q.x1 - a.x1), Math.Max(a.y0 - q.y0, q.y1 - a.y1));
                        n++;
                        if (over > 2) wrong.Add($"{w}×{h} {site.facilities[i].id} de {T(over, 0)} px");
                    }
                }
                Need(wrong.Count == 0, wrong.Count + " cachés : " + string.Join(", ", wrong.Take(5)));
                return n + " fiches sur " + SCREENS.Length + " écrans";
            });
            Check("un cadran n’est jamais sous un bouton, sous un autre cadran ni devant les passagers", () =>
            {
                int seen = 0, cycles = 0, onButton = 0, onDial = 0, onRider = 0;
                foreach (var (w, h) in SCREENS)
                {
                    var s = Session.Complete(site, 200);
                    Show(s);
                    Screen(w, h);
                    var solid = new List<Area> { new Area(w - 230, w - 12, 12, 58), new Area(12, w - 12, h - 66, h - 14) };
                    for (int t = 0; t < 40; t++)
                    {
                        for (int k = 0; k < 45; k++) s.Step();
                        var f = site.facilities[t % site.facilities.Count];
                        c.Hold(); c.x = f.x; c.z = f.z + f.d / 2; c.h = new[] { 12, 17, 22 }[t % 3]; c.Pan(0, 0);
                        world.Frame(1.5, c, 0, false, 0, 1, false);
                        var list = DialPlan.Place(c, world.dials, solid);
                        double size = Math.Max(6.5, Math.Min(11, 160 / c.h));
                        seen += list.Count;
                        for (int a = 0; a < list.Count; a++)
                        {
                            var o = list[a];
                            if (solid.Any(q => Js.Hypot(o.x - Js.Clamp(o.x, q.x0, q.x1), o.y - Js.Clamp(o.y, q.y0, q.y1)) < o.r)) onButton++;
                            for (int b = 0; b < a; b++) if (Js.Hypot(list[b].x - o.x, list[b].y - o.y) < (list[b].r + o.r) * .9) onDial++;
                            if (o.r < size * 1.3) continue;
                            cycles++;
                            foreach (var v in s.state.visitors) if (v.phase == Phase.usage && site.facilities[v.goal].batch) { P p = s.Where(v).at; var q = c.Project(p.x, p.y + 1, p.z); if (Js.Hypot(q.x - o.x, q.y - o.y) < o.r) { onRider++; break; } }
                        }
                    }
                }
                Need(cycles > 20, "trop peu de cycles vus : " + cycles);
                Need(onButton + onDial + onRider == 0, $"{onButton} sous un bouton, {onDial} superposés, {onRider} sur {cycles} devant un passager");
                return seen + " cadrans, dont " + cycles + " cycles";
            });
            Check("un arbre garde son espèce et ne pousse ni sur la route, ni dans une place, ni dans un passage", () =>
            {
                var s = Session.Complete(site, 0);
                var lot = site.parking;
                foreach (var f in s.state.facilities) f.level = 1;
                s.state.parkingLevel = s.state.shuttleLevel = 1;
                s.Restore(); s.Survey(); Show(s);
                var kinds = world.Forest.ToDictionary(t => (t.x, t.z), t => t.kind);
                int standing = 0;
                double Off(double x, double z, double ax, double az, double bx, double bz) { double dx = bx - ax, dz = bz - az, l = dx * dx + dz * dz, u = Js.Clamp(((x - ax) * dx + (z - az) * dz) / (l == 0 ? 1 : l), 0, 1); return Js.Hypot(x - ax - dx * u, z - az - dz * u); }
                foreach (int level in new[] { 1, 5, 10 })
                {
                    s.state.parkingLevel = level;
                    foreach (var f in s.state.facilities) f.level = (level + 1) / 2;
                    s.Restore(); s.Survey(); world.Frame(1, c, 0, false, 0, 1, false);
                    foreach (var t in world.Forest) Need(kinds[(t.x, t.z)] == t.kind, "une espèce a changé au niveau " + level);
                    foreach (var t in world.Standing)
                    {
                        standing++;
                        var road = lot.centre.p;
                        for (int k = 1; k < road.Length; k++) Need(Off(t.x, t.z, road[k - 1].x, road[k - 1].z, road[k].x, road[k].z) > 3.9, "arbre sur la route en " + T(t.x));
                        foreach (int id in lot.levels[level - 1].places) { var q = lot.spots.First(o => o.id == id); Need(Js.Hypot(t.x - q.x, t.z - q.z) > 1.6, "arbre dans la place " + id); }
                        foreach (var f in site.facilities) Need(!(Math.Abs(t.x - f.x) < f.w / 2 + .5 && t.z > f.z - 3 && t.z < f.z + f.d + .4), "arbre dans " + f.id);
                        for (int i = 0; i < site.edges.Count; i++) if (s.walked[i]) { var e = site.edges[i]; PathNode a = site.nodes[e.a], b = site.nodes[e.b]; Need(Off(t.x, t.z, a.x, a.z, b.x, b.z) > e.width / 2 + .6, "arbre sur une allée"); }
                    }
                }
                return standing + " arbres vérifiés";
            });
            Check("le nouvel hiver dit le bonus total et ce qui repart de zéro", () =>
            {
                var s = Session.Complete(site, 0);
                s.showcase = s.unlimited = false;
                s.state.season = 2;
                string all = "+ " + 3 * site.incomePercent + " %";
                string text = Pages.NouvelHiver(s);
                Need(text.Contains(all), "le total de " + all + " manque");
                foreach (string word in new[] { "terrains", "parking", "pièces", "locons" }) Need(text.Contains(word), "rien sur : " + word);
                s.state.coins = 1e6;
                s.BuyBoost(s.QuoteBoost());
                Need(Pages.NouvelHiver(s).Contains("×2"), "rien sur les gains doublés en cours");
                return all + " à la troisième fois";
            });
            Console.WriteLine(bad > 0 ? bad + " épreuve(s) en échec" : "Toutes les épreuves passent.");
            return bad > 0 ? 1 : 0;
        }
    }
}
