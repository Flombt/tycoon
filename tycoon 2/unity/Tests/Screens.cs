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
        // Les quatre coins et le toit, tous à l'écran.
        static bool Whole(P at, P nose, int w, int h)
        {
            foreach (double a in new[] { -Session.CAR_LENGTH / 2, Session.CAR_LENGTH / 2 }) foreach (double b in new[] { -.75, .75 }) foreach (double y in new[] { 0, 1.35 })
            {
                var q = c.Project(at.x + nose.x * a + nose.z * b, y, at.z + nose.z * a - nose.x * b);
                if (q.x < 0 || q.x > w || q.y < 0 || q.y > h) return false;
            }
            return true;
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
                        var list = DialPlan.Place(c, world.dials, solid, world.Signs());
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
            // ---------------------------------------------------------------- le monde du 1er janvier : arrivée, intimité, gestes, enseignes, paysage
            Check("la première voiture n’est pas là à la première image, puis entre tout entière à l’écran en moins de cinq secondes", () =>
            {
                var told = new List<string>();
                foreach (var (w, h) in SCREENS) foreach (uint seed in new uint[] { 2463534242, 77 })
                {
                    var s = new Session(site);
                    s.state.seed = seed;
                    Show(s); Screen(w, h);
                    s.sight = (at, nose) => c.Shows(at, nose, Session.CAR_LENGTH / 2);
                    Need(s.state.cars.Count == 0 && s.state.visitors.Count == 0, $"{w}×{h} : du monde à la première image");
                    double when = 0;
                    for (int k = 1; k <= 300 && when == 0; k++) { s.Step(); foreach (var car in s.state.cars) { var p = s.CarPose(car, s.Tick / (double)Session.HZ); if (Whole(p.at, p.nose, w, h)) when = k / (double)Session.HZ; } }
                    Need(when > 0 && when < 5, $"{w}×{h} : entière après {T(when)} s");
                    if (seed == 77) told.Add($"{w}×{h} {T(when)} s");
                }
                return string.Join(", ", told);
            });
            Check("le cadran d’un client ne couvre ni l’employé qui le sert, ni une enseigne", () =>
            {
                int seen = 0, onStaff = 0, onSign = 0;
                var where = new HashSet<string>();
                foreach (var (w, h) in SCREENS) foreach (int level in new[] { 1, 3, 5 })
                {
                    var s = Session.Complete(site, 0);
                    if (level < 5) { foreach (var f in s.state.facilities) f.level = level; s.Restore(); s.Survey(); }
                    Show(s); Screen(w, h);
                    for (int k = 0; k < 9000; k++) s.Step();
                    foreach (var f in site.facilities)
                    {
                        c.Hold(); c.x = f.x; c.z = f.z + 1; c.h = 15; c.Pan(0, 0);
                        for (int t = 0; t < 4; t++)
                        {
                            for (int k = 0; k < 40; k++) s.Step();
                            world.Frame(1.3, c, 0, false, 0, 1, false);
                            var signs = world.Signs();
                            foreach (var o in DialPlan.Place(c, world.dials, new List<Area>(), signs))
                            {
                                seen++;
                                // Un employé : son visage et son buste, la partie que l'on doit voir.
                                if (world.crew.Any(p => { var a = c.Project(p.x, p.y + 1.5 * p.k, p.z); var b = c.Project(p.x, p.y + .5 * p.k, p.z); return Js.Hypot(Math.Max(0, Math.Abs(o.x - a.x) - .2 * p.k * h / 2 / c.h), o.y - Js.Clamp(o.y, a.y, b.y)) < o.r; })) { onStaff++; where.Add(f.id + " " + level); }
                                if (signs.Any(q => { var a = c.Project(q.x - q.w, q.y0, q.z); var b = c.Project(q.x + q.w, q.y1, q.z); return o.x > a.x && o.x < b.x && o.y > b.y && o.y < a.y; })) { onSign++; where.Add("enseigne " + f.id + " " + level); }
                            }
                        }
                    }
                }
                Need(seen > 300, "trop peu de cadrans : " + seen);
                Need(onStaff + onSign == 0, $"{onStaff} sur un employé, {onSign} sur une enseigne, sur {seen} : " + string.Join(", ", where.Take(8)));
                return seen + " cadrans aux niveaux 1, 3 et 5";
            });
            Check("les toilettes : porte en face de chaque place, ouverte au passage, fermée pendant l’usage, du premier au dernier niveau", () =>
            {
                int i = site.facilities.FindIndex(f => f.mode == "cabine"), used = 0, open = 0, through = 0;
                var wc = site.facilities[i];
                for (int level = 1; level <= 5; level++)
                {
                    var v = Models.Building(wc, level).v;
                    double far = 0;
                    for (int k = 0; k < v.Count; k += 10) far = Math.Max(far, v[k]);
                    Need(far <= wc.w / 2 + .5, "niveau " + level + " : le bâtiment dépasse la parcelle");
                    foreach (var p in wc.levels[level - 1].places) Need(Enumerable.Range(0, v.Count / 10).Any(k => Math.Abs(v[k * 10] - (p.ride[0].x - .36)) < .02 && Math.Abs(v[k * 10 + 2] - .33) < .05), "niveau " + level + " : aucune embrasure devant la place " + T(p.ride[0].x, 2));
                    var s = Session.Complete(site, 0);
                    s.state.facilities[i].level = level; s.Restore(); s.Survey(); Show(s); Screen(486, 864);
                    for (int t = 0; t < 30 * 240; t++)
                    {
                        s.Step();
                        world.Frame(1 / 30.0, c, 0, false, 0, 1, false);
                        foreach (var o in s.state.visitors)
                        {
                            if (o.goal != i || o.slot < 0) continue;
                            var w = s.Where(o);
                            double door = world.hinge[i * 64 + o.slot];
                            if (w.pose == "cache" && w.progress > .12 && w.progress < .9) { used++; Need(door < .01, "niveau " + level + " : porte ouverte de " + T(door, 2) + " pendant l’usage"); }
                            if (w.pose != "cache" && Math.Abs(w.at.z - wc.z - .3) < .15 && o.phase != Phase.file) { through++; if (door > .5) open++; }
                        }
                    }
                }
                Need(used > 500 && through > 20, "trop peu de passages : " + used + ", " + through);
                Need(open > through * .9, "porte fermée pour " + (through - open) + " passages sur " + through);
                return used + " images d’usage porte close, " + open + " passages sur " + through + " porte ouverte";
            });
            Check("personne n’est figé : deux voisins n’ont pas le même geste, et « Mouvements réduits » les calme", () =>
            {
                var one = new double[] { 1, 1, 1 };
                List<List<double[]>> Poses(bool calm, string pose)
                {
                    world.still = calm;
                    var all = new List<List<double[]>>();
                    for (int id = 0; id < 12; id++)
                    {
                        var track = new List<double[]>();
                        for (int t = 0; t < 60; t++)
                        {
                            world.time = 50 + t * .1;
                            foreach (var b in world.moving.Values) b.Clear();
                            world.Person(0, 0, 0, 0, new World.Who { id = id, pose = pose, k = 1.28, coat = one, pants = one, skin = one, hair = one, hat = one });
                            track.Add(world.moving.Values.Where(b => b.n > 0).OrderBy(b => b.mesh, StringComparer.Ordinal).SelectMany(b => Enumerable.Range(0, b.n).SelectMany(k => new double[] { b.data[k * 12 + 3], b.data[k * 12 + 7] })).ToArray());
                        }
                        all.Add(track);
                    }
                    return all;
                }
                double Swing(List<double[]> t) => Enumerable.Range(0, t[0].Length).Max(j => t.Max(q => q[j]) - t.Min(q => q[j]));
                double Apart(List<double[]> a, List<double[]> b) => Enumerable.Range(0, a.Count).Max(t => Enumerable.Range(0, a[t].Length).Max(j => Math.Abs(a[t][j] - b[t][j])));
                var told = new List<string>();
                foreach (string pose in new[] { "debout", "sert", "assis", "monte", "travail" })
                {
                    List<List<double[]>> live = Poses(false, pose), calm = Poses(true, pose);
                    double least = live.Min(Swing), near = Enumerable.Range(1, 11).Min(k => Apart(live[k], live[k - 1])), most = calm.Max(Swing);
                    Need(least > .15, pose + " : un personnage ne bouge que de " + T(least, 3));
                    Need(near > .25, pose + " : deux voisins presque pareils, " + T(near, 3));
                    Need(most < .35 && most < least * 2, pose + " : encore " + T(most, 2) + " en mouvements réduits");
                    told.Add(pose + " " + T(least, 2));
                }
                world.still = false;
                return "plus petite amplitude : " + string.Join(", ", told);
            });
            Check("le nom de la vallée se lit sur l’arche, et rien ne passe devant lui à l’ouverture", () =>
            {
                var told = new List<string>();
                foreach (var (w, h) in SCREENS) foreach (string name in new[] { site.title, "Chez Noël", "Là-haut sur la montagne" })
                {
                    var s = new Session(site);
                    s.state.name = name; Show(s); Screen(w, h);
                    var v = Models.Name(name).v;
                    double x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9;
                    Need(v.Count > 1000, "enseigne vide");
                    for (int k = 0; k < v.Count; k += 10)
                    {
                        var p = c.Project(v[k], v[k + 1], -3.9 + v[k + 2]);
                        x0 = Math.Min(x0, p.x); x1 = Math.Max(x1, p.x); y0 = Math.Min(y0, p.y); y1 = Math.Max(y1, p.y);
                        Need(Math.Abs(v[k]) < 2.95 && v[k + 1] > 3.95 && v[k + 1] < 6.1, "« " + name + " » déborde du panneau");
                    }
                    Need(x0 > 0 && x1 < w && y0 > 0 && y1 < h, $"{w}×{h} : « {name} » hors de l’écran");
                    double tall = (y1 - y0) / 19 * 7;
                    if (name == site.title) { Need(tall > 5, $"{w}×{h} : lettres de {T(tall)} points"); told.Add($"{w}×{h} {T(tall)}"); }
                    foreach (var t in world.Upright) { if (t.z > -3.9) continue; var p = c.Project(t.x, t.h, t.z); var b = c.Project(t.x, 0, t.z); Need(!(p.x > x0 && p.x < x1 && p.y < y1 && b.y > y0), "un arbre passe devant le nom"); }
                }
                // Un accent aigu monte vers la droite, un accent grave vers la gauche.
                double Lean(string text) { var v = Models.Name(text).v; double top = -1e9, x = 0; int n = 0; for (int k = 0; k < v.Count; k += 10) top = Math.Max(top, v[k + 1]); for (int k = 0; k < v.Count; k += 10) if (v[k + 1] > top - .01) { x += v[k]; n++; } return x / n; }
                Need(Lean("É") > .05 && Lean("È") < -.05 && Math.Abs(Lean("Ê")) < .05, $"accents : é {Lean("É"):0.00}, è {Lean("È"):0.00}, ê {Lean("Ê"):0.00}");
                return "hauteur des lettres en points : " + string.Join(", ", told);
            });
            Check("le paysage est composé : massifs denses, clairières, rochers groupés, aucun grand vide", () =>
            {
                var told = new List<string>();
                var low = new[] { "massif", "bloc", "roc", "buisson", "souche-neige" };
                foreach (var (stage, s) in new[] { ("départ", new Session(site)), ("maximum", Session.Complete(site, 0)) })
                {
                    Show(s); Screen(486, 864);
                    var up = world.Upright.ToArray(); var tall = up.Where(t => !low.Contains(t.kind)).ToArray(); var rocks = up.Where(t => t.kind == "massif" || t.kind == "bloc").ToArray();
                    // Densité par carré de huit mètres, loin des rues : un semis régulier donne presque la même partout.
                    var cells = new List<double>();
                    for (double x = -88; x < 110; x += 8) for (double z = 50; z < 84; z += 8) cells.Add(tall.Count(t => t.x >= x && t.x < x + 8 && t.z >= z && t.z < z + 8));
                    double mean = cells.Average(), spread = Math.Sqrt(cells.Average(a => (a - mean) * (a - mean))) / mean;
                    Need(spread > .3, stage + " : forêt trop régulière, " + T(spread, 2));
                    foreach (var r in rocks) Need(r.kind == "massif" || rocks.Any(o => (o.x != r.x || o.z != r.z) && Js.Hypot(o.x - r.x, o.z - r.z) < 8), "un rocher isolé en " + T(r.x, 0) + ", " + T(r.z, 0));
                    double gap = 0; string at = "";
                    for (double x = world.bounds.x0; x <= world.bounds.x1; x += 3) for (double z = Math.Max(4, world.bounds.z0); z <= 84; z += 3)
                    {
                        if (site.facilities.Where((f, i) => s.Raised(i) && x > f.x - f.w / 2 - 1 && x < f.x + f.w / 2 + 1 && z > f.z - 3 && z < f.z + f.d + 1).Any() || Nature.Taken(x, z)) continue;
                        double d = 99;
                        foreach (var t in up) d = Math.Min(d, Js.Hypot(t.x - x, t.z - z));
                        for (int i = 0; i < site.facilities.Count; i++) { var f = site.facilities[i]; if (s.Raised(i)) d = Math.Min(d, Js.Hypot(Math.Max(0, Math.Abs(x - f.x) - f.w / 2), Math.Max(0, Math.Max(f.z - 3 - z, z - f.z - f.d)))); }
                        if (d > gap) { gap = d; at = T(x, 0) + ", " + T(z, 0); }
                    }
                    Need(gap < 9, stage + " : un vide de " + T(gap) + " m de rayon en " + at);
                    told.Add(stage + " " + tall.Length + " arbres, " + rocks.Length + " rochers, irrégularité " + T(spread, 2) + ", plus grand vide " + T(gap) + " m");
                }
                return string.Join(" ; ", told);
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
