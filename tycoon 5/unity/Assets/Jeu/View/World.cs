// L'image suit la simulation : rien ici ne décide de l'argent ni du trajet des objets. Équivalent de js/view/world.js.
using System;
using System.Collections.Generic;
using UnityEngine;
using static System.Math;

namespace Orbitri
{
    public struct DialMark { public double X, Y, Z, F; public bool Gold; }
    public struct Target { public int What; public double[] Box; }

    public sealed class World
    {
        const double P = Math.PI;
        const int HZ = Site.HZ;
        static double Clamp(double v, double a = 0, double b = 1) => Max(a, Min(b, v));
        static double Mix(double a, double b, double t) => a + (b - a) * t;
        static double Ease(double t) { t = Clamp(t); return t * t * (3 - 2 * t); }
        static double Out3(double t) { t = 1 - Clamp(t); return 1 - t * t * t; }
        static V3 Mix(V3 a, V3 b, double t) => new V3(Mix(a.X, b.X, t), Mix(a.Y, b.Y, t), Mix(a.Z, b.Z, t));
        static double Rnd(double n) { double x = Math.Sin(n * 127.1 + 311.7) * 43758.5453; return x - Floor(x); }
        static double Dice => UnityEngine.Random.value;
        static readonly Site S = Site.Main;
        static readonly V3[] tint = Array.ConvertAll(S.Lines, l => { Col c = l.Color; return new V3(Pow(c.R, .8), Pow(c.G, .8), Pow(c.B, .8)); });
        static V3 Tray(int k) => new V3(-2.16 + (k % 2 != 0 ? .22 : -.22), .4, .78 + (k >> 1) * .45);

        struct Decor { public string Key; public double X, Y, Z, A; public int Zone; }
        static Decor D(string key, double x, double y, double z, double a, int zone) => new Decor { Key = key, X = x, Y = y, Z = z, A = a, Zone = zone };
        static readonly Decor[] decor =
        {
            D("garden", -6.55, 0, 7.2, 0, 0), D("tank", -6.7, 0, 11.3, 0, 0), D("pins", -6.55, 0, 14.4, 0, 0), D("crate", -6.7, 0, 18.3, .2, 0), D("pile", -6.55, 0, 19.35, -.1, 0), D("crate", -6.75, 0, 20.3, .05, 0), D("tank", -6.7, 0, 22, 0, 0), D("potager", 6, 0, 5.4, 0, 0), D("pile", 6.1, 0, 8.9, .1, 0), D("silo", 6.1, 0, 11.6, 0, 0), D("tank", 6.1, 0, 13, 0, 0), D("lamp", 4.5, 0, 7.6, P / 2, 0), D("lamp", -4.75, 0, 12.6, P / 2, 0), D("lamp", 4.5, 0, 13.6, P / 2, 0), D("lamp", -4.75, 0, 5.2, P / 2, 0), D("dome", 0, 0, 21.4, 0, 0), D("crate", 1.9, 0, .2, .3, 0), D("crate", 1.6, 0, 1.4, -.1, 0), D("crate", 1.75, .74, .6, .5, 0), D("wing", -7.7, .1, 13, 0, 0), D("wing", 7.1, .1, 9, P, 0),
            D("garden", 10, 0, 28.2, P / 2, 1), D("tank", 14.2, 0, 28.3, 0, 1), D("pins", 18, 0, 28.2, P / 2, 1), D("pile", 9.4, 0, 16.7, .2, 1), D("crate", 10.5, 0, 16.6, -.1, 1), D("potager", 15, 0, 16.9, P / 2, 1), D("silo", 21.2, 0, 23.6, 0, 1), D("tank", 22.7, 0, 22.2, 0, 1), D("lamp", 12.5, 0, 17.4, 0, 1), D("lamp", 12.5, 0, 27.5, 0, 1), D("wing", 20.4, .1, 15.5, -P / 2, 1),
            D("dome", 30.5, 0, 24.8, 0, 2), D("garden", 36.3, 0, 24, 0, 2), D("silo", 36.4, 0, 28.4, 0, 2), D("potager", 36.3, 0, 35.8, 0, 2), D("crate", 36.2, 0, 40.4, .2, 2), D("pile", 24.6, 0, 33, .1, 2), D("pins", 24.7, 0, 37.4, 0, 2), D("lamp", 24.7, 0, 35.2, P / 2, 2), D("lamp", 36.6, 0, 32.4, P / 2, 2), D("wing", 37.7, .1, 32, P, 2), D("wing", 23.3, .1, 41, 0, 2),
            D("dome", 28.4, 0, 53.6, 0, 3), D("pins", 14, 0, 59.2, P / 2, 3), D("silo", 18.4, 0, 59.3, 0, 3), D("garden", 23, 0, 59.2, P / 2, 3), D("tank", 10.6, 0, 53.4, 0, 3), D("potager", 14, 0, 47.9, P / 2, 3), D("pile", 19.4, 0, 47.7, .2, 3), D("lamp", 16.8, 0, 48.6, 0, 3), D("lamp", 27.5, 0, 59.2, 0, 3), D("wing", 2.5, .1, 55, 0, 3), D("wing", 38.9, .1, 54, P, 3),
        };
        // Autour de la station, sous le pont : groupes denses aux bords effilés, trouées, grands repères au loin.
        struct Afar { public string Key; public int Arg; public double X, Y, Z, A, Size, Tip; }
        static Afar A(string key, int arg, double x, double y, double z, double a, double size, double tip) => new Afar { Key = key, Arg = arg, X = x, Y = y, Z = z, A = a, Size = size, Tip = tip };
        static readonly Afar[] space =
        {
            A("rock", 0, -25, -14, 27, .3, 3.4, .1), A("rock", 1, -20.4, -15, 31.5, 1.4, 2.2, .3), A("rock", 2, -21, -13.4, 24, 2.2, 1.7, 0), A("rock", 1, -29.5, -16, 33, .8, 2.6, .2), A("rock", 0, -16.8, -14, 27.8, 2.9, 1, .4),
            A("rock", 0, -26, -14, 20.6, 4, 1.2, 0), A("rock", 1, -31, -15, 23.5, 5, 1.4, .3), A("rock", 2, -24.5, -16, 37.5, 1, 1.3, .2), A("rock", 0, -18, -15, 37.6, .5, .7, 0), A("rock", 1, -14.6, -14, 32, 2, .55, .2),
            A("relic", 0, 18, -11, 13.4, .7, 1.25, .25), A("rock", 2, 23.4, -13, 19, .4, 1.5, .1), A("rock", 0, 26, -14, 15, 1.7, 2.1, .2), A("rock", 1, 13.4, -13, 20.6, 3, 1, 0), A("rock", 1, 28.6, -14, 20.4, .2, .9, .3),
            A("rock", 0, 21.6, -13, 8.6, 2.4, .7, 0), A("anneau", 0, 20, -24, 74, .5, 1.25, .3), A("rock", 1, 8, -25, 80, 1, 2.8, .2), A("rock", 0, 3, -24, 76, 2, 1.6, 0), A("rock", 2, 33, -25, 82, .2, 2, .3),
            A("rock", 0, 37.6, -24, 77, 4, 1.1, 0), A("rock", 1, 12, -13, 49, 1.2, 2.4, .1), A("rock", 0, 17, -14, 52, .3, 1.5, .3), A("rock", 2, 8, -13, 53, 2.6, 1.2, 0), A("rock", 0, 7.4, -14, 46.4, 3.6, .8, .2),
            A("rock", 0, 27, -12, -4, 1, 2.2, .2), A("rock", 1, 31.5, -13, .6, 2.1, 1.4, 0), A("rock", 2, 23.4, -12, -7.6, .6, 1, .1), A("rock", 1, 33, -12, -7, 4, .8, .3), A("anneau", 0, 62, -26, 52, 2.4, 1.1, .35),
            A("rock", 0, 53, -20, 34, .4, 3, .1), A("rock", 1, 57, -21, 28, 1.8, 1.9, .3), A("rock", 2, 49, -20, 28.6, 3, 1.3, 0), A("rock", 0, -20, -22, 64, 1.2, 2.6, .2), A("rock", 1, -14.6, -23, 69, .2, 1.6, 0),
            A("rock", 2, -24, -22, 70, 2, 1.1, .1),
        };
        // à l'arrêt, chacun son geste : bras gauche, bras droit, écart gauche, écart droit
        static readonly Func<double, (double L, double R, double Lo, double Ro)>[] rest =
        {
            t => (.15, 2.5, .12, .3 + Sin(t * 6) * .35),                 // salue
            t => (1.15, 1.25 + Sin(t * 9) * .14, -.25, -.25),            // note sur sa tablette
            t => (.25, .25, .8, .8),                                     // regarde le tapis, bras écartés
            t => (.1, 1.5 + Sin(t * 1.5) * .12, .12, .1),                // montre du doigt
            t => (.1, 2.25, .15, -.3),                                   // scrute au loin, main en visière
            t => (2.75 + Sin(t * 2) * .2, 2.75 + Sin(t * 2) * .2, .4, .4),       // s'étire
            t => (.9, 1 + Abs(Sin(t * 5)) * .8, 0, 0),                   // tape du marteau
        };
        // rondes de l'équipe : dans les passages laissés libres par les tapis
        sealed class Walk { public int Zone; public double[] X, Z, D, W; public double Total, Speed, Halt; }
        static int paths;
        static Walk Path(int zone, params double[] p)
        {
            int who = paths++;
            int n = p.Length / 2, m = n + Max(0, n - 2);
            var w = new Walk { Zone = zone, Speed = .68 + Rnd(who + 11) * .36, Halt = 1.6 + Rnd(who + 23) * 2.4, X = new double[m], Z = new double[m], D = new double[m], W = new double[m] };
            for (int i = 0; i < m; i++) { int k = i < n ? i : 2 * n - 2 - i; w.X[i] = p[k * 2]; w.Z[i] = p[k * 2 + 1]; }
            for (int i = 0; i < m; i++) { int j = (i + 1) % m; w.D[i] = Js.Hypot(w.X[j] - w.X[i], w.Z[j] - w.Z[i]); w.W[i] = w.D[i] / w.Speed + w.Halt; w.Total += w.W[i]; }
            return w;
        }
        static readonly Walk[] walks =
        {
            Path(0, -5.35, 4.3, -5.35, 19.4), Path(0, 1.6, 2.5, 2.6, 2.6, 2.6, 4.9, 1.4, 4.9), Path(0, 4.95, 3.2, 4.95, 15.4), Path(0, -2, 18.4, 2.4, 18.4, 2.4, 24),
            Path(1, 5.2, 18, 22.6, 18), Path(1, 4, 27, 22, 27), Path(1, 12.5, 20.6, 12.5, 24.4), Path(2, 35.2, 21, 35.2, 45.6), Path(2, 25.9, 30, 25.9, 43), Path(2, 29, 28.4, 32.4, 28.2),
            Path(3, 11, 58.05, 31, 58.05), Path(3, 24.4, 51.4, 24.2, 55.6), Path(3, 11.4, 51.5, 11.8, 55.4),
        };
        static readonly V3[] suits = { new V3(1, 1, 1), new V3(1, .93, .8), new V3(.86, .95, 1) };
        static Vector3 L(double r, double g, double b) => new Vector3((float)r, (float)g, (float)b);
        public static readonly Look[] Looks =
        {
            new Look { Glow = L(.35, .62, 1), Ambient = L(.52, .58, .72), Sea = L(.03, .22, .42), Land = L(.2, .36, .13), Cloud = L(.95, .97, 1), Air = L(.3, .66, 1), Deep = L(.01, .07, .2) },
            new Look { Glow = L(1, .55, .25), Ambient = L(.64, .55, .52), Sea = L(.16, .2, .28), Land = L(.62, .29, .11), Cloud = L(1, .9, .76), Air = L(1, .6, .3), Deep = L(.06, .06, .13) },
            new Look { Glow = L(.3, .95, .68), Ambient = L(.5, .62, .6), Sea = L(.02, .3, .3), Land = L(.1, .42, .12), Cloud = L(.92, 1, .96), Air = L(.35, 1, .7), Deep = L(.01, .12, .14) },
            new Look { Glow = L(1, .6, .86), Ambient = L(.64, .56, .7), Sea = L(.42, .34, .62), Land = L(.84, .62, .74), Cloud = L(1, .97, 1), Air = L(1, .68, .92), Deep = L(.16, .12, .34) },
        };

        struct Part { public double X, Y, Z, Vx, Vy, Vz, T, Life, Size, G, A, Grow; public V3 C; }
        struct Fly { public double X, Y, Z, T, Spin; public string Key; public int Arg; }
        struct Junk { public double C, X, Y, Z, S, V, A; public int K; }
        struct Crane { public double A; }

        readonly Stage stage;
        readonly Library lib;
        readonly List<Part> parts = new List<Part>();
        readonly List<Fly> fly = new List<Fly>();
        readonly Dictionary<(string, int), Texture2D> photos = new Dictionary<(string, int), Texture2D>();
        readonly Dictionary<int, double> pop = new Dictionary<int, double>();
        readonly Junk[] junk = new Junk[170];
        readonly Crane[] cranes = new Crane[4];
        readonly double[] grabs = new double[S.Lines.Length], near = new double[S.Lines.Length];
        public bool Particles = true, Calm;
        public string Name = S.Name; string signed;
        public readonly Look Look = Looks[0].Copy();
        Session game;
        Plan plan;
        double[] grow;
        double bay, pad, dirt, T, time, delta, scanAt, burnAt = -99;
        V3 scanColor;
        long fresh;
        int chosen = What.None;
        string floorKey = "", beltKey = "";

        public World(Stage stage)
        {
            this.stage = stage; lib = new Library(stage);
            // Les débris dérivent en bancs : serrés au cœur, clairsemés au bord. Nettoyer l'orbite les éclaircit un par un.
            for (int i = 0; i < junk.Length; i++) { int c = i % 14; double r = Pow(Rnd(i + 210), 1.5) * 8, a = Rnd(i + 420) * 6.283; junk[i] = new Junk { C = Rnd(c * 3 + 1) * 170, X = Cos(a) * r * 1.9, Y = -5 - Rnd(c + 40) * 4 - Rnd(i + 500) * 2, Z = -32 + (c * 5 % 14 + Rnd(c + 60) * .6) * 8.4 + Sin(a) * r * .8, K = i % 7 * 10 + i % 3, S = 1 + (1 - r / 8) * 1.5 + Rnd(i + 70), V = .2 + Rnd(c + 33) * .3, A = Rnd(i + 5) * 6 }; }
        }
        public void Bind(Session g)
        {
            game = g; plan = g.Plan; fresh = 0;
            grow = new double[S.Zones.Length]; for (int i = 0; i < grow.Length; i++) grow[i] = i < g.State.Zones ? 1 : 0;
            bay = LastBay; pad = LastPad;
            for (int i = 0; i < grabs.Length; i++) grabs[i] = -99;
            for (int i = 0; i < 4; i++) cranes[i].A = -2.4;
            parts.Clear(); fly.Clear(); pop.Clear(); scanAt = 0; burnAt = -99;
            dirt = 1 - g.Clean; floorKey = beltKey = ""; Ground();
        }
        double LastBay => S.Bays[game.State.Bays.Count - 1];
        double LastPad => S.Pads[game.State.Pads.Count - 1];
        // Le sol et les tapis ne sont refaits que lorsque leur contour change.
        double[] shaped; double shapedBay = 1e9, shapedPad = 1e9;
        void Ground()
        {
            int z = game.State.Zones;
            bool same = floorKey != "" && Abs(bay - shapedBay) < .005 && Abs(pad - shapedPad) < .005;
            for (int i = 0; same && i < grow.Length; i++) same = Abs(grow[i] - shaped[i]) < .0005;
            if (!same) { floorKey = "ok"; shaped = (double[])grow.Clone(); shapedBay = bay; shapedPad = pad; lib.Own("floor", Station.Floor(Station.Outline(grow, bay, pad))); }
            int bays = game.State.Bays.Count, pads = game.State.Pads.Count; string b = beltKey;
            if (b.Length == 3 && b[0] == (char)z && b[1] == (char)bays && b[2] == (char)pads) return;
            beltKey = new string(new[] { (char)z, (char)bays, (char)pads });
            double first = Min(plan.Bay[bays - 1], plan.Wreck) - 1.3, last = plan.Pad[pads - 1] - .9;
            lib.Own("beltIn", Station.Belt(plan.In, first, plan.InEnd[z - 1], 1, S.Belt.Speed)); lib.Own("beltOut", Station.Belt(plan.Out, last, plan.OutEnd[z - 1], -1, S.Belt.OutSpeed));
        }

        // ------------------------------------------------------------- effets
        void Spark(double x, double y, double z, int n, V3 c, double speed = 2.4, double size = .16, double up = 2)
        {
            if (!Particles) return;
            for (int i = 0; i < n && parts.Count < 460; i++)
            {
                double a = Dice * 6.283, v = speed * (.4 + Dice * .6);
                parts.Add(new Part { X = x, Y = y, Z = z, Vx = Cos(a) * v, Vy = up * (.5 + Dice), Vz = Sin(a) * v, Life = .45 + Dice * .5, Size = size * (.6 + Dice * .8), C = c, G = 5, A = 1 });
            }
        }
        void Smoke(double x, double y, double z, double size, V3 c, double vy = .6, double life = 1.6, double a = -.3)
        {
            if (Particles && parts.Count < 460) parts.Add(new Part { X = x, Y = y, Z = z, Vx = (Dice - .5) * .5, Vy = vy, Vz = (Dice - .5) * .5, Life = life, Size = size, C = c, A = a, Grow = 1.4 });
        }
        V3 At(int i, double x, double y, double z) { var l = plan.Line[i]; return M.Put(l.X, 0, l.Z, l.Yaw).At(x, y, z); }
        void BurnerAt(out double x, out double z, out double yaw) { var e = plan.In.At(plan.InEnd[game.State.Zones - 1]); x = e.X; z = e.Z; yaw = Atan2(e.Dx, e.Dz); }
        public void Event(Event e)
        {
            long now = game.State.Tick;
            switch (e.Type)
            {
                case "scan": scanAt = now; scanColor = e.F >= 0 ? new V3(1, .85, .3) : tint[e.T]; if (e.F >= 0) Spark(-3.5, 1.2, 3.3, 14, new V3(1, .8, .3), 2); break;
                case "grab": grabs[e.T] = now; break;
                case "made": { var p = At(e.T, 2.4, .8, 0); Spark(p.X, p.Y, p.Z, 4, tint[e.T], 1.1, .13, 1.6); break; }
                case "burn": case "missed":
                    burnAt = now; BurnerAt(out double x, out double z, out double yaw);
                    for (int i = 0; i < 3; i++) Smoke(x + Sin(yaw) * 1.9, 3.2, z + Cos(yaw) * 1.9, .34, new V3(.45, .42, .44));
                    break;
                case "built":
                    pop[e.What] = now; var b = BoxOf(e.What);
                    if (b != null) Spark((b[0] + b[3]) / 2, b[4] * .6, (b[2] + b[5]) / 2, 40, What.Line(e.What) ? tint[e.What] : new V3(1, .72, .3), 4.6, .26, 4);
                    break;
                case "zone": fresh = now; break;
                case "season": Bind(game); break;
            }
        }
        // l'objet sauvé à la main file vers le doigt, puis disparaît
        public void Lift(Item it)
        {
            var p = ItemAt(it, 1);
            fly.Add(new Fly { X = p.X, Y = p.Y, Z = p.Z, Key = it.F >= 0 ? "find" : "deb", Arg = it.F >= 0 ? it.F : it.T * 10 + it.V, Spin = Rnd(it.Id) * 6 });
            Spark(p.X, p.Y + .3, p.Z, 16, it.F >= 0 ? new V3(1, .82, .3) : tint[it.T], 2.6, .18, 3);
        }
        public V3 ItemAt(Item it, double alpha) { var p = plan.In.At(it.O + (it.S - it.O) * alpha); return new V3(p.X, .46, p.Z); }

        // ------------------------------------------------------------- volumes cliquables
        static double[] Turn(double[] b, double x, double z, double yaw)
        {
            var m = M.Put(x, 0, z, yaw); V3 a = m.At(b[0], b[1], b[2]), c = m.At(b[3], b[4], b[5]);
            return new[] { Min(a.X, c.X), Min(a.Y, c.Y), Min(a.Z, c.Z), Max(a.X, c.X), Max(a.Y, c.Y), Max(a.Z, c.Z) };
        }
        public double[] BoxOf(int what)
        {
            var s = game.State;
            if (What.Line(what)) { var q = plan.Line[what]; int l = s.Lines[what].Level; return l > 0 ? Turn(lib.Box("line", what * 10 + l), q.X, q.Z, q.Yaw) : null; }
            switch (what)
            {
                case What.Scanner: return Turn(lib.Box("scanner", s.Scanner.Level), -3.5, 3.2, 0);
                case What.Burner: BurnerAt(out double x, out double z, out double yaw); return Turn(lib.Box("burner", s.Burner.Level), x, z, yaw);
                case What.Dock: { var b = lib.Box("tower", s.Dock.Level); return new[] { -6.1 + b[0], 0, 1.2 + b[2], -6.1 + b[3], b[4], 1.2 + b[5] }; }
                default: return new[] { S.Pads[0] - 1.7, 0, Station.PadZ - 1.6, LastPad + 2.9, 3 + s.Pad.Level * .15, -2.9 };
            }
        }
        // Contrôle : les rondes de l'équipe qui traversent un objet du décor, un tapis ou une machine complète.
        public List<string> Crossings()
        {
            var o = new List<string>(); var box = new List<(string name, double x0, double z0, double x1, double z1)>();
            foreach (var d in decor) if (d.Key != "wing") { var b = Turn(lib.Box(d.Key), d.X, d.Z, d.A); box.Add(($"{d.Key} {d.X} {d.Z}", b[0], b[2], b[3], b[5])); }
            for (int i = 0; i < plan.Line.Length; i++) { var q = plan.Line[i]; var b = Turn(lib.Box("line", i * 10 + 5), q.X, q.Z, q.Yaw); box.Add((S.Lines[i].Name, b[0], b[2], b[3], b[5])); }
            foreach (var path in new[] { S.InPath, S.OutPath }) for (int i = 1; i < path.Length; i++) { double[] a = path[i - 1], b = path[i]; box.Add(("tapis", Min(a[0], b[0]) - .62, Min(a[1], b[1]) - .62, Max(a[0], b[0]) + .62, Max(a[1], b[1]) + .62)); }
            for (int n = 0; n < walks.Length; n++) for (int i = 0; i < walks[n].X.Length; i++)
            {
                var w = walks[n]; int j = (i + 1) % w.X.Length;
                foreach (var b in box) for (int k = 0; k <= 60; k++)
                {
                    double x = Mix(w.X[i], w.X[j], k / 60.0), z = Mix(w.Z[i], w.Z[j], k / 60.0); if (x < b.x0 - .2 || x > b.x1 + .2 || z < b.z0 - .2 || z > b.z1 + .2) continue;
                    o.Add($"ronde {n} dans {b.name}"); break;
                }
            }
            return o;
        }
        // Le même volume, jusqu'au point le plus haut de ce qui bouge ou dépasse : piston, pétales fermés, anneaux, portique de tir.
        public double[] Whole(int what)
        {
            var b = BoxOf(what); if (b == null) return b;
            b = (double[])b.Clone(); int l = What.Line(what) ? game.State.Lines[what].Level : 0;
            b[4] = Max(b[4], what == 0 ? 3.3 + l * .22 : what == 5 ? Models.Stem(l, l >= 4 ? 1 : 0) + 1.5 : what == 6 ? 4.75 : what == What.Pad ? lib.Box("gantry", game.State.Pad.Level)[4] : 0);
            return b;
        }
        public List<Target> Targets()
        {
            var o = new List<Target>(); var s = game.State;
            for (int i = 0; i < s.Lines.Length; i++) if (s.Lines[i].Level > 0) o.Add(new Target { What = i, Box = BoxOf(i) });
            foreach (int w in new[] { What.Scanner, What.Burner, What.Dock, What.Pad }) o.Add(new Target { What = w, Box = BoxOf(w) });
            for (int i = 0; i < s.Bays.Count; i++) o.Add(new Target { What = What.Dock, Box = new[] { S.Bays[i] - 1.5, -1, Station.BayZ - 5, S.Bays[i] + 1.7, 2, -2.6 } });
            return o;
        }

        // ------------------------------------------------------------- une image
        public void Draw(double alpha, double elapsed, double dt, int selected)
        {
            var s = game.State;
            T = s.Tick - 1 + alpha; time = elapsed; delta = dt; chosen = selected;
            // agrandissements
            double k = Calm ? 1 : dt / 1.3;
            for (int i = 0; i < grow.Length; i++) if (grow[i] < 1 && i < s.Zones) grow[i] = grow[i] + k > .999 ? 1 : grow[i] + k;
            double Toward(double v, double w) => Abs(w - v) < .05 || Calm ? w : v + (w - v) * Min(1, dt * 3);
            bay = Toward(bay, LastBay); pad = Toward(pad, LastPad); Ground();
            var l = Looks[s.Season % Looks.Length];
            Look.Glow = l.Glow; Look.Ambient = l.Ambient; Look.Sea = l.Sea; Look.Land = l.Land; Look.Cloud = l.Cloud; Look.Air = l.Air; Look.Deep = l.Deep;
            dirt = Mix(dirt, 1 - game.Clean, Min(1, dt)); Look.Dirt = dirt; Look.Belt = T / HZ % 2625;
            lib.Push("floor", M.Id); lib.Push("beltIn", M.Id); lib.Push("beltOut", M.Id);

            Scenery(); Crew(); Cloud();
            Scanner(); Items(alpha); DockSide(); Buoys(); PadSide(); WreckSide(); Burner();
            for (int i = 0; i < near.Length; i++) near[i] = 9;
            foreach (var b in s.Belt) if (b.K != 0 && b.F < 0) { double d = plan.Line[b.T].S - b.S; if (d > 0 && d < near[b.T]) near[b.T] = d; }
            for (int i = 0; i < s.Lines.Length; i++) if (grow[S.Lines[i].Zone] >= 1)
            {
                if (s.Lines[i].Level > 0) Line(i, s.Lines[i], near[i]); else { var q = plan.Line[i]; lib.Push("lot", i, M.Put(q.X, 0, q.Z, q.Yaw)); }
            }
            Signboard();
            Effects(dt);
        }
        // L'enseigne porte le nom choisi dans les réglages ; elle n'est refaite que s'il change.
        void Signboard() { if (signed != Name) { signed = Name; lib.Own("sign", Models.Sign(Name)); } lib.Push("sign", M.Put(1, 0, -3.35)); }
        // Contrôle : huit coins de chaque barge dessinée, et les quatre coins du panneau de l'enseigne.
        public readonly List<(int Bay, M At, int Size)> Boats = new List<(int, M, int)>();
        static V3[] Corners(in M m, double[] b) { var o = new V3[8]; for (int i = 0; i < 8; i++) o[i] = m.At(b[(i & 1) != 0 ? 3 : 0], b[(i & 2) != 0 ? 4 : 1], b[(i & 4) != 0 ? 5 : 2]); return o; }
        public V3[] Boat(int n) => Corners(Boats[n].At, lib.Box("barge", Boats[n].Size));
        public V3[] SignCorners() => Corners(M.Put(1, 0, -3.35), lib.Box("sign"));
        double Bounce(int what)
        {
            if (Calm || !pop.TryGetValue(what, out double t)) return 1;
            double e = (T - t) / 16;
            return e > 1.4 || e < 0 ? 1 : 1 + Sin(e * 9) * .07 * Exp(-e * 3);
        }
        double Shine(int what) => chosen == what ? .035 + .03 * Sin(time * 4) : 0;
        void Works(double[] b, Facility f)
        {
            if (f.Finish == 0 || b == null) return;
            int t = (int)(time * 9);
            for (int i = 0; i < 3; i++) { int q = t * 3 + i; if (Rnd(q) > .4) stage.Glow(Mix(b[0], b[3], Rnd(q + 1)), Mix(.3, b[4], Rnd(q + 2)), Mix(b[2], b[5], Rnd(q + 3)), .34, 1, .75, .35, .9); }
            if (Rnd(t) > .8) Spark(Mix(b[0], b[3], Rnd(t + 9)), b[4] * .7, Mix(b[2], b[5], Rnd(t + 7)), 3, new V3(1, .7, .3), 1.6, .1);
        }

        void Scenery()
        {
            foreach (var d in decor)
            {
                if (grow[d.Zone] < 1) continue;
                var m = M.Put(d.X, d.Y, d.Z, d.A, fresh != 0 && d.Zone == game.State.Zones - 1 ? Mix(.2, 1, Out3((T - fresh - 40) / 14)) : 1);
                lib.Push(d.Key, m);
                if (d.Key == "garden") lib.Push("gardenG", M.Mul(m, M.Put(0, 0, 0, 0, new V3(.72, .92, 1.27))));
                else if (d.Key == "dome") lib.Push("domeG", m);
                else if (d.Key == "lamp") stage.Glow(d.X, 1.9, d.Z, .7, 1, .72, .35, .28);
            }
        }
        void Crew()
        {
            for (int n = 0; n < walks.Length; n++)
            {
                var w = walks[n];
                if (grow[w.Zone] < 1) continue;
                double t = (T / HZ + n * 7.3) % w.Total; int i = 0;
                while (t > w.W[i]) t -= w.W[i++];
                int j = (i + 1) % w.X.Length;
                double d = w.D[i]; double halt = w.Halt, pause = t - d / w.Speed; bool walk = t < d / w.Speed;
                double f = Min(1, t * w.Speed / d), x = Mix(w.X[i], w.X[j], f), z = Mix(w.Z[i], w.Z[j], f), yaw = Atan2(-(w.X[j] - w.X[i]), -(w.Z[j] - w.Z[i])), sw = walk && !Calm ? Sin(t * (7.4 + n % 3)) : 0;
                var m = M.Put(x, .02 + Abs(sw) * .035, z, walk ? yaw : yaw + Sin(pause * 3.1416 / halt) * (n % 2 != 0 ? 1 : -1) * (Calm ? .12 : .8), 1.02 + (n % 4 - 1.5) * .03); var c = suits[n % 3]; double hold = walk ? 0 : Min(1, Min(pause * 4, (halt - pause) * 4)) * (Calm ? .35 : 1); var pose = rest[n % 7](Calm ? 0 : t);
                lib.Push("body", m, c.X, c.Y, c.Z);
                for (int e = -1; e <= 1; e += 2)
                {
                    lib.Push("leg", M.Mul(m, M.Put(e * .1, .44, 0, 0, 1, e * sw * .6)), c.X, c.Y, c.Z);
                    lib.Push("arm", M.Mul(m, M.Put(e * .225, .8, 0, 0, 1, -e * sw * .5 + hold * (e > 0 ? pose.R : pose.L), e * Mix(.12, e > 0 ? pose.Ro : pose.Lo, hold))), c.X, c.Y, c.Z);
                }
            }
            // chariot qui fait la navette entre les deux tapis
            double r = T / HZ * .11 % 2, u = r < 1 ? Ease(r) : 1 - Ease(r - 1);
            lib.Push("forklift", M.Put(Mix(-1.7, .2, u), 0, Mix(.3, 3.9, u), r < 1 ? P + .45 : .45));
        }
        void Cloud()
        {
            int n = (int)Js.Round(8 + (junk.Length - 8) * dirt); double t = Calm ? 0 : time;
            for (int i = 0; i < space.Length; i++) { var q = space[i]; lib.Push(q.Key, q.Arg, M.Put(q.X, q.Y + (Calm ? 0 : Sin(time * .25 + i) * .25), q.Z, q.A + t * (i % 2 != 0 ? .006 : -.005), q.Size, q.Tip), .9, .9, .96); }
            for (int i = 0; i < n; i++) { var j = junk[i]; lib.Push("deb", j.K, M.Put((j.C + t * j.V) % 170 - 66 + j.X, j.Y, j.Z, j.A + t * .12 * j.V, j.S, j.A + t * .2 * j.V, j.A), .62, .6, .66); }
        }

        void Scanner()
        {
            var F = game.State.Scanner; double e = scanAt != 0 ? (T - scanAt) / 18 : 9, q = Clamp(1 - e);
            lib.Push("scanner", F.Level, M.Put(-3.5, 0, 3.2, 0, new V3(1, Bounce(What.Scanner), 1)), 1, 1, 1, Shine(What.Scanner)); Works(BoxOf(What.Scanner), F);
            var c = q > 0 ? scanColor : new V3(.45, 1, .92); lib.Push("beam", M.Put(-3.5, .5, 3.2 + (Calm ? 0 : Sin(time * 3) * .3)), c.X, c.Y, c.Z, .1 + q * .5);
            if (q > 0) stage.Glow(-3.5, .9, 3.2, 1.5, c.X, c.Y, c.Z, q * .7);
        }
        void Items(double alpha)
        {
            var s = game.State;
            foreach (var it in s.Belt)
            {
                var p = plan.In.At(it.O + (it.S - it.O) * alpha); double age = (T - it.B) / 9, y = age < 1 ? .46 + (1 - age) * (1 - age) * (it.W != 0 ? 3 : .9) : .46, yaw = Rnd(it.Id) * 6.28;
                if (it.F >= 0)
                {
                    double t = time * 1.8 + it.Id; lib.Push("find", it.F, M.Put(p.X, y + .05 + Abs(Sin(t)) * .1, p.Z, t * .8, 1.12), 1, 1, 1, .06);
                    stage.Glow(p.X, y + .3, p.Z, 1.15 + .15 * Sin(t * 2), 1, .74, .22, .55); if (it.K != 0) lib.Push("tag", M.Put(p.X, .43, p.Z, 0, 1.12), 1, .7, .15, .25);
                }
                else
                {
                    if (it.K != 0)
                    {
                        lib.Push("deb", it.T * 10 + it.V, M.Put(p.X, y, p.Z, yaw, 1.18));
                        var q = tint[it.T]; double up = Clamp((T - it.K) / 7); bool live = s.Lines[it.T].Level > 0; lib.Push("tag", M.Put(p.X, .43, p.Z, 0, .2 + .85 * Out3(up)), q.X, q.Y, q.Z, live ? .1 : .02);
                    }
                    else lib.Push("deb", it.T * 10 + it.V, M.Put(p.X, y, p.Z, yaw, 1.18), .62, .62, .68);
                }
            }
            foreach (var it in s.Out)
            {
                var p = plan.Out.At(it.O + (it.U - it.O) * alpha); double e = Clamp((T - it.B) / 12), side = (1 - Ease(e)) * 1.1;     // le tapis de sortie est à droite des machines
                lib.Push("prod", it.T, M.Put(p.X - p.Dz * side, .43 + Sin(e * P) * .28 + (1 - e) * .1, p.Z + p.Dx * side, Atan2(p.Dx, p.Dz), .98));
            }
        }

        void DockSide()
        {
            var s = game.State; var F = s.Dock; var D = S.Dock; int size = Min(5, (D.Load[F.Level - 1] + 3) / 4); double w = 1.5 + size * .2;
            Boats.Clear(); lib.Push("tower", F.Level, M.Put(-6.1, 0, 1.2, 0, new V3(1, Bounce(What.Dock), 1)), 1, 1, 1, Shine(What.Dock)); Works(BoxOf(What.Dock), F);
            int style = (F.Level + 1) / 2; double top = 1.22 + style * .12;
            for (int i = 0; i < s.Bays.Count; i++)
            {
                var b = s.Bays[i];
                if (S.Bays[i] < bay - .3) continue;
                double x = S.Bays[i], home = Station.BayZ - w * 1.15 - .15, q = 0, away = 0; bool show = true;
                if (b.St == 0) { double way = b.Way > 0 ? b.Way : D.Travel; q = 1 - Clamp((b.Until - T) / way); show = b.Until - T < way; away = 1 - Out3(q); } else if (b.St == 2) { q = Clamp(1 - (b.Until - T) / D.Leave); away = q * q; }
                double bz = home - away * 17, bx = x + Pow(away, 1.5) * 7, by = -away * 4 + (Calm ? 0 : Sin(time * 1.3 + i) * .06), tilt = b.St == 2 ? .12 * away : -.06 * away;
                if (show)
                {
                    // couloirs parallèles ; la barge prend et quitte sa taille tout au bout
                    double grown = Ease((1 - away) * 5); var m = M.Put(bx, by, bz, -P / 2 - Ease(away * 2) * .39, grown, 0, tilt); lib.Push("barge", size, m); Boats.Add((i, m, size));
                    int n = b.St == 2 ? 0 : b.St == 0 ? 14 : (int)Ceiling(14.0 * b.Left / (b.Full > 0 ? b.Full : 1));
                    for (int j = 0; j < n; j++)
                    {
                        bool layer = j >= 9; int c1 = layer ? j - 9 : j;
                        lib.Push("deb", (int)(Rnd(j * 3 + i * 40 + 1) * Min(7, game.OpenCount + 1)) * 10 + j % 3, M.Mul(m, M.Put(layer ? (c1 % 3 - 1) * .6 - .1 : (c1 % 3 - 1) * .8 - .1, -.12 + (layer ? .34 : 0), layer ? (c1 / 3 - .5) * .5 : (c1 / 3 - 1) * (.5 + size * .06), j, 1.25)), .74, .74, .78);
                    }
                    if (b.St != 1) for (int e = -1; e <= 1; e += 2) { var o = m.At(-w - .6, -.45, e * (1 + size * .1) * .55); stage.Glow(o.X, o.Y, o.Z, .7 * grown, .35, .75, 1, .7); }
                }
                // grue : la charge est prise dans la barge et posée au moment exact où l'objet existe
                double cx = x + 1.15, cz = -3.1, f = b.St == 1 && b.Grab >= 0 && b.Left > 0 ? Clamp((T - b.Grab) / D.Drop) : -1;
                double phase = f < 0 ? .5 : f, swing = phase < .5 ? Ease(phase * 2.2) : 1 - Ease((phase - .55) * 2.3), aim = Mix(-.62, -2.5, swing);
                ref double turn = ref cranes[i].A; turn = f < 0 ? Mix(turn, aim, Min(1, delta * 3)) : f < .04 ? Mix(turn, aim, .5) : aim;
                lib.Push("crane", style, M.Put(cx, 0, cz)); var mast = M.Put(cx, top + .16, cz, turn); lib.Push("boom", mast);
                double low = f < 0 ? .5 : Max(0, 1 - Abs(phase - .5) * 9) * 1.15 + Max(0, 1 - Abs(phase < .5 ? phase : 1 - phase) * 9) * .62 + .25; var tip = mast.At(0, -.1, 2.02);
                lib.Push("cable", M.Put(tip.X, tip.Y - low, tip.Z, 0, new V3(1, low, 1))); lib.Push("claw", M.Put(tip.X, tip.Y - low - .1, tip.Z, turn));
                if (f >= .52 && f < 1) lib.Push("deb", (int)(Rnd(s.Id + i) * 7) * 10, M.Put(tip.X, tip.Y - low - .52, tip.Z, turn, 1.1), .62, .62, .68);
            }
        }

        // bouées du couloir des barges : une file à droite du premier quai, une à gauche du dernier
        void Buoys()
        {
            foreach (double side in new[] { S.Bays[0] + 2.9, bay - 2.9 }) for (int i = 0; i < 4; i++)
            {
                double a = .12 + i * .27, x = side + Pow(a, 1.5) * 7, y = -1 - a * 4 + (Calm ? 0 : Sin(time * 1.1 + i * 1.7 + side) * .1), z = Station.BayZ - 3 - a * 17; lib.Push("bouee", M.Put(x, y, z));
                double on = Calm ? 1 : .35 + .65 * Max(0, Sin(time * 2.4 - i * .9)); stage.Glow(x, y + .8, z, .75, .4, 1, .9, .55 * on);
            }
        }
        void PadSide()
        {
            var s = game.State; var F = s.Pad; var D = S.Pad; double cap = D.Cap[F.Level - 1], e0 = Shine(What.Pad), pops = Bounce(What.Pad); Works(BoxOf(What.Pad), F);
            for (int i = 0; i < s.Pads.Count; i++)
            {
                var p = s.Pads[i]; double x = S.Pads[i], z = Station.PadZ;
                if (x > pad + .4) continue;
                lib.Push("pad", F.Level, M.Put(x, 0, z), 1, 1, 1, e0); lib.Push("gantry", F.Level, M.Put(x + 2.25, 0, -3.65, 0, new V3(1, pops, 1)), 1, 1, 1, e0);
                double y = .16, fire = 0, shake = 0; bool show = true;
                if (p.St == 1)
                {
                    double e = D.Flight - (p.Until - T);
                    if (e < 120) { double t = Max(0, e - 14) / HZ; y = .16 + 5.2 * t * t; fire = Clamp(e / 8); shake = e < 20 ? .03 : 0; show = y < 46; } else if (e < 165) show = false; else { double t = 1 - (e - 165) / 75; y = .16 + 34 * t * t; fire = Clamp(t * 6); }
                    if (Particles && fire > 0 && y < 5 && show) { double a = Dice * 6.3; Smoke(x + Cos(a) * 1.1, .25, z + Sin(a) * 1.1, .5, new V3(.86, .86, .9), .25, 1.5, -.38); }
                }
                if (!show) continue;
                lib.Push("capsule", F.Level, M.Put(x + (shake > 0 ? Sin(T * 9) * shake : 0), y, z, .4, pops), 1, 1, 1, e0);
                var body = M.Put(x + (shake > 0 ? Sin(T * 9) * shake : 0), y, z, .4, pops);
                double h = 1.35 + F.Level * .14, r = .62 + F.Level * .04, fill = p.St == 0 ? Clamp(p.N / cap) : 1;
                for (int q = 0; q < 3; q++) lib.Push("window", M.Mul(body, M.Put(Sin(q * 2.09 + 2.7) * r * .96, h * .82 + .1, Cos(q * 2.09 + 2.7) * r * .96, q * 2.09 + 2.7, 1.1, P / 2)));
                if (fill > 0) lib.Push("gauge", M.Put(x, y + .5 + fill * h * .42, z, 0, new V3(r + .02, 1, r + .02)));
                if (fire > 0) { double f = fire * (.85 + .15 * Sin(T * 5)); stage.Glow(x, y - .3, z, 1.15 * f, 1, .62, .2, .95); stage.Glow(x, y - .9, z, .8 * f, 1, .42, .12, .8); stage.Glow(x, y - 1.4, z, .5 * f, 1, .3, .1, .6); }
                foreach (var c in p.Load) { double e = (T - c.At) / 13; if (e < 1) lib.Push("prod", c.T, M.Put(x, .5 + Sin(e * P) * 1.5 + e * .9, Mix(S.OutPath[0][1], z, Ease(e)), e * 3, 1 - e * e * .6)); }
            }
        }

        void WreckSide()
        {
            var w = game.State.Wreck; if (w == null) return; var D = S.Wreck;
            double q = w.St == 0 ? 1 - Out3(1 - (w.Until - T) / D.Travel) : w.St == 2 ? Ease(1 - (w.Until - T) / D.Travel) : 0, y = 1.5 + (Calm ? 0 : Sin(time * .9) * .12);
            var m = M.Put(S.WreckX - 2.4 - q * 34, y - q * 3, 5.4 + q * 7, .5 + q * .3, .92, .05, .06);
            int left = (int)Ceiling(w.Left / (double)D.Size * 5); for (int i = 0; i < left; i++) lib.Push("wreck", i, m);
            var g = M.Mul(m, M.Put(5.6, .1, 0)); lib.Push("tug", g); lib.Push("cable", M.Span(m.At(4.2, .1, 0), m.At(5.2, .1, 0), 1.6));
            if (w.St != 1) foreach (double e in new[] { -.2, .2 }) { var o = g.At(-.7, -.2, e); stage.Glow(o.X, o.Y, o.Z, .5, .4, .8, 1, .8); }
            else if (Rnd(Floor(T / 3)) > .45) { var o = m.At((left - 3) * 1.7 + .8, (Rnd((int)T) - .5) * 1.8, -.9); stage.Glow(o.X, o.Y, o.Z, .7, 1, .8, .4, 1); Spark(o.X, o.Y, o.Z, 1, new V3(1, .7, .3), 1.4, .1); }
            foreach (var it in game.State.Belt) if (it.W != 0 && T - it.B < 9) { double u = Clamp((T - it.B) / 9); stage.Glow(Mix(m.X, S.WreckX, u), 1.6, Mix(m.Z, -1.5, u), .5, .5, .9, 1, .8); }
        }
        void Burner()
        {
            var F = game.State.Burner; BurnerAt(out double x, out double z, out double yaw);
            var m = M.Put(x, 0, z, yaw, new V3(1, Bounce(What.Burner), 1)); double hot = Clamp(1 - (T - burnAt) / 22);
            if (grow[game.State.Zones - 1] < 1) return;
            lib.Push("burner", F.Level, m, 1, 1, 1, Shine(What.Burner)); Works(BoxOf(What.Burner), F);
            var o = m.At(0, .75, .1); stage.Glow(o.X, o.Y, o.Z, .75 + hot * .7, 1, .5, .15, .5 + hot * .5);
            if (!Calm && Particles && Dice < delta * 3) { var l = Models.Chimneys[F.Level - 1]; var c = l[Min(l.Length - 1, (int)(Dice * l.Length))]; var q = m.At(c[0], 1.7 + F.Level * .16 + c[2], c[1]); Smoke(q.X, q.Y, q.Z, .22, new V3(.6, .58, .62), .8, 2, -.22); }
        }

        // ------------------------------------------------------------- lignes
        void Line(int i, LineState l, double close)
        {
            var q = plan.Line[i]; var m = M.Put(q.X, 0, q.Z, q.Yaw); bool idle = l.Hop.Count < S.Hopper[l.Level - 1];
            Machine(i, l.Level, m, l.Slots, T, Bounce(i), Shine(i)); Works(BoxOf(i), l);
            // plateau : les objets avancent d'une place quand le premier part en machine
            double last = -99; foreach (var p in l.Slots) if (p != null) last = Max(last, p.From);
            double shift = Clamp(1 - (T - last) / 8), e = T - grabs[i];
            // bras : il descend quand un objet arrive, puis le porte au plateau
            var to = Tray(Min(7, Max(0, l.Hop.Count - 1))); V3 h;
            if (e < 14) { double f = Ease(e / 14); h = new V3(Mix(-3.5, to.X, f), .78 + Sin(f * P) * .85, Mix(0, to.Z, f)); h.X += Sin(f * P) * -.35; }
            else { double f = Ease((e - 14) / 14), d = idle ? Clamp(close / 1.1) : 1, ry = .82 + d * .62; h = new V3(Mix(to.X, -3.42, f) - Sin(f * P) * .3, Mix(.82, ry, f) + Sin(f * P) * .5, Mix(to.Z, 0, f)); }
            Arm(m, h);
            for (int k = 0; k < l.Hop.Count; k++)
            {
                var it = l.Hop[k]; int key = i * 10 + it.V;
                if (it.At > T) lib.Push("deb", key, M.Mul(m, M.Put(h.X, h.Y - .45, h.Z, Rnd(it.Id) * 6, 1.05)));
                else { var p = Mix(Tray(k), Tray(k + 1), shift); lib.Push("deb", key, M.Mul(m, M.Put(p.X, p.Y, p.Z, Rnd(it.Id) * 6, .82))); }
            }
        }
        void Arm(in M m, V3 h)
        {
            const double L = .94;
            V3 s = new V3(-2.12, .58, 0), wrist = new V3(h.X, h.Y + .16, h.Z), d = new V3(wrist.X - s.X, wrist.Y - s.Y, wrist.Z - s.Z);
            double r = Min(L * 1.99, Sqrt(d.X * d.X + d.Y * d.Y + d.Z * d.Z)), up = Sqrt(Max(0, L * L - r * r / 4)), flat = Sqrt(d.X * d.X + d.Z * d.Z); if (flat == 0) flat = 1e-4;
            double nx = -d.X / flat * d.Y / r, ny = flat / r, nz = -d.Z / flat * d.Y / r;
            var elbow = new V3(s.X + d.X / 2 + nx * up, s.Y + d.Y / 2 + ny * up, s.Z + d.Z / 2 + nz * up);
            lib.Push("bone", M.Mul(m, M.Span(s, elbow))); lib.Push("bone", M.Mul(m, M.Span(elbow, wrist, .8))); lib.Push("claw", M.Mul(m, M.Put(h.X, h.Y + .04, h.Z, Atan2(d.X, d.Z))));
        }

        // Le même dessin sert à la carte et au portrait de la fiche.
        void Machine(int i, int level, M m, IReadOnlyList<Job> slots, double T, double pops = 1, double e = 0)
        {
            int n = S.Slots[level - 1]; var Z = Models.Zs(n);
            M At(double x, double y, double z, double ry = 0, double s = 1, double rx = 0, double rz = 0) => M.Mul(m, M.Put(x, y, z, ry, s, rx, rz));
            M Sized(double x, double y, double z, double ry, V3 s) => M.Mul(m, M.Put(x, y, z, ry, s));
            void Glow(double x, double y, double z, double size, double r, double g, double b, double a) { var p = m.At(x, y, z); stage.Glow(p.X, p.Y, p.Z, size, r, g, b, a); }
            var body = pops == 1 ? m : Sized(0, 0, 0, 0, new V3(1, pops, 1)); lib.Push("line", i * 10 + level, body, 1, 1, 1, e); lib.Push("pane", i * 10 + level, body);
            var feed = Tray(0);
            double Run(Job p) => p != null ? Clamp((T - p.From) / (p.Until - p.From)) : -1;
            void Raw(Job p, double x, double y, double z, double s = 1) => lib.Push("deb", i * 10 + p.V, At(x, y, z, 1, s));
            void Carry(Job p, double f, double x, double y, double z) { var q = Mix(feed, new V3(x, y, z), Ease(f)); Raw(p, q.X, q.Y + Sin(f * P) * .9, q.Z, .95); }
            var c = tint[i]; double tick = Calm ? 0 : T;
            if (i < 6) for (int k = 0; k < n; k++)
            {
                double z = Z[k]; var p = k < slots.Count ? slots[k] : null; double f = Run(p); bool on = f >= 0;
                if (i == 0)
                {
                    double H = 2 + level * .22, u = Clamp((f - .12) / .78), beat = u * 3 % 1, hit = !on || f < .12 || f > .9 ? 0 : beat < .3 ? beat / .3 * (beat / .3) : 1 - Ease((beat - .3) / .6); int done = on ? (int)(u * 3 + .7) : 0; double tall = done == 0 ? 1 : done == 1 ? .72 : .5;
                    lib.Push("ram", At(.4, Mix(H - .5, .78 + .42 * tall, hit), z));
                    if (on) { if (f < .12) Carry(p, f / .12, .4, .77, z); else if (done < 3) lib.Push("deb", p.V, Sized(.4, .77, z, 1, new V3(1.25, tall, 1.25))); else lib.Push("prod", 0, At(.4, .77, z)); if (hit > .9) Glow(.4, .85, z, 1, 1, .7, .3, .8); }
                }
                else if (i == 1)
                {
                    lib.Push("drum", At(.1, 1.52, z, 0, 1, on && f > .12 ? tick * .16 : k));
                    if (on) { if (f < .16) Carry(p, f / .16, -1.02, 1.75, z); else { double d = T * .06 % 1; for (int q = 0; q < 3; q++) Glow(1.12, 1.4 - (d + q / 3.0) % 1 * .8, z, .13, 1, .55, .78, .9); } if (f > .86) lib.Push("prod", 1, At(1.35, .5, z, 0, Ease((f - .86) / .1))); }
                }
                else if (i == 2)
                {
                    double r = n == 3 ? .78 : .92, hot = (on ? 1 : .45) * (.6 + .15 * Sin(tick * .3 + k)); Glow(-.2 + r, .8, z, .5, 1, .5, .16, hot); Glow(-.2, .8, z + r * 1.05, .5, 1, .5, .16, hot);
                    if (on) { if (f < .16) Carry(p, f / .16, -.7, .8, z); else if (f < .9) { double b = .07 + .33 * Ease((f - .16) / .66); lib.Push("bubble", Sized(1.55, 1 + b, z, 0, new V3(b, b * 1.12, b)), 1, 1, 1, .05); Glow(1.55, 1 + b, z, b * 1.5, 1, .55, .2, .75 * (1 - f)); } else lib.Push("prod", 2, At(1.55, .98, z)); }
                }
                else if (i == 3)
                {
                    double u = Clamp((f - .15) / .7), x = .1 + (on ? Sin(u * 31) * .36 : 0), w = z + (on ? Cos(u * 23) * .24 : 0); lib.Push("head", At(x, 1.42, w));
                    if (on) { if (f < .15) Carry(p, f / .15, .1, .78, z); else if (f < .88) { lib.Push("board", Sized(.1, .78, z, 0, new V3(.4 + .6 * u, 1, 1))); for (int q = 0; q < 5; q++) Glow(x, .86 + q * .12, w, q > 0 ? .1 : .3, .35, 1, .55, .9); } else lib.Push("prod", 3, At(.1, .78, z)); }
                }
                else if (i == 4)
                {
                    double h = 1.25 + level * .1, u = Clamp((f - .1) / .85); lib.Push("charge", Sized(.1, .5, z, 0, new V3(1, Max(.03, on ? u * (h - .1) : .03), 1)), 1, 1, 1, .05 + .04 * Sin(tick * .4 + k));
                    if (on) { if (f < .1) Carry(p, f / .1, .1, 1.6, z); Glow(.1, .5 + u * h, z, .9, 1, .75, .2, .5); int q = (int)(T / 3); if (Rnd(q + k * 9) > .35) { double a = Rnd(q + k) * 6.3; for (int j = 0; j < 4; j++) Glow(.1 + Cos(a) * j * .16, 1.2 + h - j * .06 + (Rnd(q + j) - .5) * .16, z + Sin(a) * j * .16, .2, 1, .92, .55, .95); } }
                }
                else
                {
                    double h = Models.Stem(level, k), open = on ? Ease(Clamp(f / .22)) * (1 - Ease(Clamp((f - .86) / .14))) : .06, big = (n == 1 ? 1.08 : n == 2 ? .82 : .72) * (level >= 4 && k == 1 ? 1.25 : 1), turn = tick * .006 + k;
                    for (int j = 0; j < 8; j++) lib.Push("petal", At(.35, h + .28, z, turn + j * P / 4, big, 0, Mix(1.35, .2, open)));
                    lib.Push("pistil", At(.35, h + .32, z, 0, .8 + open * .3), 1, 1, 1, open * .1);
                    if (on) { if (f < .12) Carry(p, f / .12, .35, .6, z); Glow(.35, h + .55, z, 1.5 * open + .2, 1, .84, .4, .5 * open); if (f > .88) lib.Push("prod", 5, At(1.2, .5, z, 0, Ease((f - .88) / .08))); }
                }
            }
            else
            {
                const double y = 2.75; int busy = 0; double sum = 0; foreach (var p in slots) { double v = Run(p); if (v >= 0) { busy++; sum += v; } }
                double heat = busy > 0 ? .5 + .5 * sum / busy : .25, r = (.66 + level * .045) * (.9 + heat * .14 + (Calm ? 0 : Sin(tick * .09) * .015));
                lib.Push("star", At(.5, y, 0, tick * .01, r), 1, 1, 1, heat * .12); Glow(.5, y, 0, r * 2.7, .6, .2, 1, .4 + heat * .3);
                for (int k = 0; k < Min(3, 1 + (level + 1) / 2); k++) lib.Push("gyro", 135 + k * 25, At(.5, y, 0, tick * (.012 + k * .005) + k, 1, tick * (.018 - k * .007) + k * 1.1, .4 * k));
                for (int k = 0; k < slots.Count; k++)
                {
                    var p = slots[k]; double f = Run(p); if (f < 0) continue; double a = f * 9 + k * 2.1, w = 1.5 * (1 - Ease((f - .1) / .5));
                    if (f < .1) Carry(p, f / .1, .5 + Cos(.9 + k * 2.1) * 1.5, y, Sin(.9 + k * 2.1) * 1.5);
                    else if (f < .6) { Raw(p, .5 + Cos(a) * w, y + Sin(a * 1.3) * .3, Sin(a) * w, 1 - f); Glow(.5 + Cos(a) * w, y + .2, Sin(a) * w, .5, .85, .6, 1, .7); }
                    else if (f > .84) { double q = (f - .84) / .16; lib.Push("prod", 6, At(Mix(.9, 2.2, Ease(q)), Mix(2.2, .6, q * q), 0, q * 4, .6 + q * .4)); Glow(Mix(.9, 2.2, Ease(q)), Mix(2.4, .8, q * q), 0, .6, .85, .6, 1, .7); }
                }
            }
            if (level >= 5) for (int side = -1; side <= 1; side += 2) Glow(.5, .3, side * (Models.Reach(i, level) - .1), 1.1, c.X, c.Y, c.Z, .22);
        }

        void Effects(double dt)
        {
            int n = 0;
            for (int i = 0; i < parts.Count; i++)
            {
                var p = parts[i]; p.T += dt; if (p.T >= p.Life) continue;
                p.Vy -= p.G * dt; p.X += p.Vx * dt; p.Y = Max(.08, p.Y + p.Vy * dt); p.Z += p.Vz * dt; double f = p.T / p.Life;
                stage.Glow(p.X, p.Y, p.Z, p.Size * (1 + p.Grow * f), p.C.X, p.C.Y, p.C.Z, p.A * (1 - f)); parts[n++] = p;
            }
            parts.RemoveRange(n, parts.Count - n); n = 0;
            for (int i = 0; i < fly.Count; i++)
            {
                var f = fly[i]; f.T += dt * 2.6; if (f.T >= 1) continue;
                lib.Push(f.Key, f.Arg, M.Put(f.X, f.Y + Out3(f.T) * 2.3, f.Z, f.Spin + f.T * 5, 1.2 + f.T * .5 - f.T * f.T * 1.5), 1, 1, 1, .1 + f.T * .4); fly[n++] = f;
            }
            fly.RemoveRange(n, fly.Count - n);
        }

        // Cadrans : temps, chargement ou travaux, au-dessus du bâtiment concerné.
        public void Dials(List<DialMark> list)
        {
            list.Clear(); var s = game.State;
            void Add(double[] b, double f, bool gold) => list.Add(new DialMark { X = (b[0] + b[3]) / 2, Y = b[4] + .5, Z = (b[2] + b[5]) / 2, F = Clamp(f), Gold = gold });
            bool Busy(Facility f, int what)
            {
                if (f.Finish == 0) return false;
                double total = S.LevelWork[Min(3, f.Level - 1)] * HZ; var b = Whole(what); if (b != null) Add(b, Min(.99, 1 - (f.Finish - T) / total), true);
                return true;
            }
            for (int i = 0; i < s.Lines.Length; i++)
            {
                var l = s.Lines[i]; if (l.Level == 0 || grow[S.Lines[i].Zone] < 1 || Busy(l, i)) continue;
                double best = -1; foreach (var p in l.Slots) if (p != null) best = Max(best, (T - p.From) / (p.Until - p.From));
                if (best >= 0) Add(Whole(i), best, false);
            }
            Busy(s.Dock, What.Dock); Busy(s.Scanner, What.Scanner); Busy(s.Burner, What.Burner);
            double cap = S.Pad.Cap[s.Pad.Level - 1], h = 3.2 + s.Pad.Level * .16;
            if (!Busy(s.Pad, What.Pad)) for (int i = 0; i < s.Pads.Count; i++) if (s.Pads[i].St == 0 && s.Pads[i].N > 0) list.Add(new DialMark { X = S.Pads[i], Y = h, Z = Station.PadZ, F = s.Pads[i].N / cap });
        }

        // ------------------------------------------------------------- portraits
        public Texture2D Photo(int what, int level)
        {
            if (What.Line(what)) return Photo("line", what * 10 + level);
            return Photo(what == What.Pad ? "pad" : what == What.Dock ? "tower" : what == What.Scanner ? "scanner" : "burner", level);
        }
        public Texture2D Photo(string name, int arg = 0)
        {
            if (photos.TryGetValue((name, arg), out var old)) return old;
            var m = M.Id; Action draw; double[] box; bool had = Particles; double was = T, clock = time; Particles = false; time = 0; T = 58;
            if (name == "line")
            {
                int what = arg / 10, level = arg % 10; var jobs = new Job[S.Slots[level - 1]]; for (int k = 0; k < jobs.Length; k++) jobs[k] = new Job { V = k, From = 0, Until = 100 };
                box = (double[])lib.Box("line", arg).Clone(); if (what == 5) box[4] = Models.Stem(level, 1) + 1; if (what == 6) box[4] = Max(box[4], 5);
                draw = () => Machine(what, level, m, jobs, 58);
            }
            else if (name == "pad") { draw = () => { lib.Push("pad", arg, m); lib.Push("capsule", arg, M.Put(0, .16, 0, .4)); lib.Push("gantry", arg, M.Put(2.1, 0, .6)); }; box = new[] { -1.5, 0, -1.5, 2.6, 2.9 + arg * .4, 1.5 }; }
            else if (name == "wreck") { draw = () => { for (int i = 0; i < 5; i++) lib.Push("wreck", i, m); }; box = new[] { -5, -1.4, -2.2, 5.4, 2, 2.2 }; }
            else { draw = () => lib.Push(name, arg, m); box = lib.Box(name, arg); }
            var look = Looks[0].Copy(); look.Dirt = 0; look.Ambient = new Vector3(.7f, .72f, .78f);
            var t = stage.Portrait(draw, box, look, name == "find" ? 64 : 132);
            T = was; time = clock; Particles = had;
            return photos[(name, arg)] = t;
        }
    }
}
