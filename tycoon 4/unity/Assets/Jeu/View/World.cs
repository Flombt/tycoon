// L'usine miniature posée sur le bureau (portage de js/view/world.js). Lit la partie, ne la modifie jamais.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Thock
{
    // ---- modèles de clavier : touches en unités, centrées, mod 0 lettre, 1 modificateur, 2 accent ----
    public sealed class KeyLayout
    {
        public struct Cap { public double x, z, w, d; public int m; }
        public Cap[] keys; public double u, w, d;
        public static readonly KeyLayout[] ALL = Site.MODELS.Select(m => new KeyLayout(m.keys)).ToArray();
        KeyLayout(string kind)
        {
            var list = new List<Cap>();
            void Row(double y, double x, double[] widths, Func<int, int, int> tag) { for (int i = 0; i < widths.Length; i++) { list.Add(new Cap { x = x + widths[i] / 2, z = y, w = widths[i], m = tag(i, widths.Length) }); x += widths[i]; } }
            int Ends(int i, int n) => i == 0 || i == n - 1 ? 1 : 0; int One(int i, int n) => 1;
            double[] Ones(int n) => Enumerable.Repeat(1.0, n).ToArray();
            double[] Mid(double a, int n, params double[] b) => new[] { a }.Concat(Ones(n)).Concat(b).ToArray();
            void Block(double y, double x)
            {
                Row(y, x, Ones(13).Concat(new[] { 2.0 }).ToArray(), (i, n) => i == 0 ? 2 : i == n - 1 ? 1 : 0); Row(y + 1, x, Mid(1.5, 12, 1.5), Ends); Row(y + 2, x, Mid(1.75, 11, 2.25), (i, n) => i == n - 1 ? 2 : i > 0 ? 0 : 1);
                Row(y + 3, x, Mid(2.25, 10, 2.75), Ends); Row(y + 4, x, new[] { 1.25, 1.25, 1.25, 6.25, 1.25, 1.25, 1.25, 1.25 }, (i, n) => i == 3 ? 0 : 1);
            }
            void Nav(double y, double x) { for (int r = 0; r < 2; r++) Row(y + r, x, Ones(3), One); Row(y + 3, x + 1, Ones(1), One); Row(y + 4, x, Ones(3), One); }
            void Fn(double y) { Row(y, 0, Ones(1), (i, n) => 2); for (int g = 0; g < 3; g++) { int k = g; Row(y, 2 + g * 4.4, Ones(4), (i, n) => k % 2); } }
            switch (kind)
            {
                case "pad": u = 0.52; for (int r = 0; r < 3; r++) { int q = r; Row(r, 0, Ones(3), (i, n) => q == 0 && i == 0 ? 2 : q == 2 ? 1 : 0); } break;
                case "forty": u = 0.31; Row(0, 0, Ones(11), (i, n) => i > 0 ? Ends(i, n) : 2); Row(1, 0, Mid(1.25, 8, 1.75), (i, n) => i == n - 1 ? 2 : i > 0 ? 0 : 1); Row(2, 0, Mid(1.75, 8, 1.25), Ends); Row(3, 0, new[] { 1.25, 1.25, 1, 4, 1, 1.25, 1.25 }, (i, n) => i == 3 ? 0 : 1); break;
                case "sixty": u = 0.235; Block(0, 0); break;
                case "tkl": u = 0.2; Fn(0); Block(1.35, 0); Nav(1.35, 15.4); Row(0, 15.4, Ones(3), One); break;
                case "full": u = 0.168; Fn(0); Block(1.35, 0); Nav(1.35, 15.4); Row(0, 15.4, Ones(3), One); for (int r = 0; r < 5; r++) { int q = r; Row(1.35 + r, 18.8, r == 4 ? new[] { 2.0, 1, 1 } : Ones(4), (i, n) => i == n - 1 ? (q == 4 ? 2 : 1) : 0); } break;
                default:
                    u = 0.245; var lift = new[] { 0, 0.12, 0.3, 0.18, 0.05, 0.05 };
                    for (int half = 0; half < 2; half++) for (int r = 0; r < 4; r++) for (int k = 0; k < 6; k++) { int o = half > 0 ? k : 5 - k; list.Add(new Cap { x = (half > 0 ? 8.6 : 0) + k + 0.5, z = r - lift[o] + 0.3, w = 1, m = o == 5 ? 1 : r == 0 && half == 0 && k == 0 ? 2 : 0 }); }
                    foreach (double x in new[] { 5.4, 6.6, 8, 9.2 }) list.Add(new Cap { x = x, z = 4.3, w = 1.1, m = x == 8 ? 2 : 1 }); break;
            }
            double x0 = 1e9, x1 = -1e9, z0 = 1e9, z1 = -1e9;
            foreach (var k in list) { x0 = Math.Min(x0, k.x - k.w / 2); x1 = Math.Max(x1, k.x + k.w / 2); z0 = Math.Min(z0, k.z); z1 = Math.Max(z1, k.z + 1); }
            keys = list.Select(k => new Cap { x = (k.x - (x0 + x1) / 2) * u, z = (k.z + 0.5 - (z0 + z1) / 2) * u, w = (k.w - 0.12) * u, d = 0.88 * u, m = k.m }).ToArray();
            w = (x1 - x0) * u + 0.16; d = (z1 - z0) * u + 0.16;
        }
    }

    public struct Inset { public double left, right, top, bottom; }

    public sealed class World
    {
        const double PI = Math.PI, BELT = 1.0;
        static V3 C(string hex) => Tint.Rgb(hex);
        static readonly V3 GOLD = C("#f6b92f"), CREAM = C("#fff4dd"), DARK = C("#2a3138"), PCB = C("#1f8f5a"), FOAM = C("#ff9dbb"), COPPER = C("#e8b45c"), WHITE = C("#ffffff");
        static readonly V3[] TINT = new[] { "#ef6a3a", "#35a36c", "#f08fb0", "#4f86dc", "#f2b92e", "#8a5be0", "#2fb0aa", "#d9704e" }.Select(C).ToArray();
        static readonly V3[] STEMS = new[] { "#ff5b4d", "#4f86dc", "#8a5be0", "#35a36c" }.Select(C).ToArray();
        static readonly Quat FLAT = Quat.Axis(1, 0, 0, PI / 2);
        static double Sin(double a) => Math.Sin(a); static double Cos(double a) => Math.Cos(a);
        static double Pos(double a) => Math.Max(0, a);

        struct Chip { public V3 p, v, c; public double t, life, size, e, a, w; }
        struct Bump { public double t, f; }
        sealed class Box { public double x0, x1, z0, z1, padZ; }

        readonly Prefs prefs; readonly Random dice = new Random();
        public readonly Scene scene = new Scene(9000); public readonly Lens cam = new Lens(0.36, 0.80);
        readonly List<Chip> bits = new List<Chip>(); readonly Dictionary<string, Bump> bump = new Dictionary<string, Bump>(); readonly double[] coinSpin = new double[3]; readonly Box[] floors = new Box[3];
        public double time, shake, drone; double belt; bool first = true; public bool auto = true; public int focus;
        double goalX, goalZ, goalH = 20, fitH = 20, broad = 1; Session session; readonly double[][] near = { new double[8], new double[8], new double[8] };
        public Workshop w; public V3 metal, trim; public V3[] kit = Site.KITS[0].c.Select(C).ToArray(); string kitId;

        public World(Session s, Prefs prefs) { this.prefs = prefs; Bind(s); }
        public void Bind(Session s) { session = s; floors[0] = floors[1] = floors[2] = null; first = true; auto = true; }
        public void Kick(string key, double force = 1) { bump[key] = new Bump { t = time, f = force }; }
        double Wob(string key, double freq = 24, double damp = 7) { if (!bump.TryGetValue(key, out var b)) return 0; double t = time - b.t; if (t > 1) { bump.Remove(key); return 0; } return Math.Exp(-t * damp) * Cos(t * freq) * b.f; }

        // position monde d'un point du tapis
        public V3 On(int hall, double s, double y = 1.4) { var p = Session.route.At(s); return new V3(p.x + hall * Site.HALL_PITCH, y, p.z); }
        public V3 StationPoint(int i, int hall = 0) => On(hall, Session.stationAt[i], 0);

        public void Burst(V3 p, int n, V3[] colors, double speed = 5, double size = 0.18, double glow = 0)
        {
            if (!prefs.particles) return;
            for (int i = 0; i < n && bits.Count < 420; i++)
            {
                double a = dice.NextDouble() * PI * 2, v = speed * (0.4 + dice.NextDouble() * 0.8);
                bits.Add(new Chip { p = p, v = new V3(Cos(a) * v * 0.7, v * (0.8 + dice.NextDouble() * 0.7), Sin(a) * v * 0.7), life = 0.6 + dice.NextDouble() * 0.6, size = size * (0.6 + dice.NextDouble() * 0.8), c = colors[i % colors.Length], e = glow, a = dice.NextDouble() * 6, w = (dice.NextDouble() - 0.5) * 14 });
            }
        }

        // ---- cadrage : toujours l'atelier entier, jusqu'au premier geste ----
        readonly Box boundsBox = new Box();
        Box Bounds()
        {
            var s = session; var exit = Session.route.At(s.ExitTarget()); int n = s.Opened, row = n < 8 ? Site.STATIONS[n].row : 2; var last = Site.STATIONS[Math.Min(n, 7)]; int lastRow = Site.STATIONS[n - 1].row;
            double x1 = lastRow > 0 || row > 0 ? 15 : Math.Max(exit.x, last.x) + 3.2; var b = boundsBox;
            b.x0 = lastRow > 0 ? -15 : -11.5; b.x1 = lastRow == 2 || row == 2 ? 19 : x1; b.z0 = -12.4; b.z1 = Depth(Math.Max(lastRow, exit.z > -7 ? 1 : 0), -4.6); b.padZ = Depth(row, -5); return b;
        }
        static double Depth(int row, double front) => row == 0 ? front : row == 1 ? 4 : 12.8;
        void Fit(View view, Inset inset)
        {
            var b = Bounds(); double off = focus * Site.HALL_PITCH; cam.Update(view); double r0 = 1e9, r1 = -1e9, u0 = 1e9, u1 = -1e9;
            for (int i = 0; i < 8; i++)
            {
                double z = (i & 2) == 0 ? b.z0 : Math.Max(b.z1, b.padZ); var p = new V3(((i & 1) == 0 ? b.x0 : b.x1) + off, (i & 4) == 0 ? 0 : z < -10 ? 5.4 : 1, z);
                double r = V3.Dot(p, cam.right), u = V3.Dot(p, cam.up); r0 = Math.Min(r0, r); r1 = Math.Max(r1, r); u0 = Math.Min(u0, u); u1 = Math.Max(u1, u);
            }
            double w = view.w - inset.left - inset.right, h = view.h - inset.top - inset.bottom, scale = Math.Min(Math.Min(w / (r1 - r0), h / (u1 - u0)), 62 * view.w / Math.Max(view.w, 700) + 8);
            double cr = (r0 + r1) / 2 - (inset.left - inset.right) / 2 / scale, cu = (u0 + u1) / 2 + (inset.top - inset.bottom) / 2 / scale;
            // retour au plan du sol
            double x = cam.right.x * cr + cam.up.x * cu, y = cam.up.y * cu, zz = cam.right.z * cr + cam.up.z * cu, t = -y / cam.eye.y;
            fitH = view.h / scale; broad = Math.Min(1, 1.2 * view.h / view.w);
            if (auto) { goalX = x + cam.eye.x * t; goalZ = zz + cam.eye.z * t; goalH = view.h / scale; }
        }
        // Cadre de l'usine à l'écran, machines comprises
        public UnityEngine.Rect Frame()
        {
            var b = Bounds(); double off = focus * Site.HALL_PITCH, x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9;
            for (int i = 0; i < 8; i++) { double z = (i & 2) == 0 ? b.z0 : Math.Max(b.z1, b.padZ); var q = cam.Project(new V3(((i & 1) == 0 ? b.x0 : b.x1) + off, (i & 4) == 0 ? 0 : z < -10 ? 5.4 : 1, z)); x0 = Math.Min(x0, q.x); x1 = Math.Max(x1, q.x); y0 = Math.Min(y0, q.y); y1 = Math.Max(y1, q.y); }
            return UnityEngine.Rect.MinMaxRect((float)x0, (float)y0, (float)x1, (float)y1);
        }
        public void Pan(double dx, double dy)
        {
            var c = cam; double k = 1 / c.scale, f = 1 / Sin(c.pitch); auto = false;
            goalX -= c.right.x * dx * k + Sin(c.yaw) * dy * k * f; goalZ -= c.right.z * dx * k + Cos(c.yaw) * dy * k * f; ClampGoal(); cam.x = goalX; cam.z = goalZ;
        }
        public void Zoom(double factor, double px, double py)
        {
            auto = false; cam.Ground(px, py, 0, out double bx, out double bz); double h = Num.Clamp(goalH * factor, 9, Math.Max(fitH * 1.2, (64 + 23 * (session.state.halls - 1)) * broad)), k = h / cam.height;
            goalX = bx + (cam.x - bx) * k; goalZ = bz + (cam.z - bz) * k; goalH = h; ClampGoal();
        }
        void ClampGoal() { goalX = Num.Clamp(goalX, -20, 20 + (session.state.halls - 1) * Site.HALL_PITCH); goalZ = Num.Clamp(goalZ, -20, 22); }

        public void Update(double dt, View view, Inset inset)
        {
            time += dt; var s = session; belt += s.Belt * dt;
            cam.pitch = view.h > view.w ? 1.0 : 0.80;                       // en portrait, vue plus plongeante : la ligne remplit mieux la hauteur
            Fit(view, inset);
            double k = first ? 1 : 1 - Math.Exp(-dt * 5); first = false;
            cam.x += (goalX - cam.x) * k; cam.z += (goalZ - cam.z) * k; cam.height += (goalH - cam.height) * k;
            shake = Math.Max(0, shake - dt * 2.6); double q = prefs.calm ? 0 : shake * shake * 0.5, x = cam.x, z = cam.z;
            cam.x += Sin(time * 71) * q; cam.z += Sin(time * 83 + 1) * q; cam.Update(view); cam.x = x; cam.z = z;
            drone += ((s.droneLeft > 0 ? 1 : 0) - drone) * (1 - Math.Exp(-dt * 2.2));
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i]; b.t += dt; if (b.t > b.life) { bits.RemoveAt(i); continue; }
                b.v.y -= 20 * dt; b.p += b.v * dt; if (b.p.y < 0.12 && b.v.y < 0) { b.p.y = 0.12; b.v.y *= -0.4; b.v.x *= 0.6; b.v.z *= 0.6; }
                bits[i] = b;
            }
        }

        public void Build(double alpha)
        {
            var G = scene; var s = session; w = Site.WORLDS[s.state.generation % Site.WORLDS.Length];
            G.Clear(); metal = C(w.metal); trim = C(w.trim);
            if (kitId != s.state.kit) { kitId = s.state.kit; kit = Site.KITS.First(k => k.id == kitId).c.Select(C).ToArray(); }
            G.Box(0, -0.9, 0, 900, 0.6, 900, C(w.desk), 0.01, 0, 1, -1, 0.02);
            Mat(G); Props(G); Bench(G);
            foreach (var n in near) for (int i = 0; i < 8; i++) n[i] = 99;
            foreach (var it in s.items) { it.view = Num.Lerp(it.prev, it.s, alpha); var n = near[it.hall]; for (int i = 0; i < 8; i++) { double d = it.view - Session.stationAt[i]; if (Math.Abs(d) < Math.Abs(n[i])) n[i] = d; } }
            for (int h = 0; h < s.state.halls; h++) { G.Push(h * Site.HALL_PITCH, 0, 0); Hall(G, h); G.Pop(); }
            for (int i = 0; i < s.items.Count; i++) Keyboard(G, s.items[i]);
            Pad(G);
            if (drone > 0.02) Flyer(G);
            foreach (var b in bits) { double k = Math.Min(1, (b.life - b.t) * 4) * b.size; G.Bit(b.p.x, b.p.y, b.p.z, k, k, k, b.c, 0.04, b.e, 1, -1, 0.5, Quat.Axis(0.6, 0.64, 0.48, b.a + b.w * b.t)); }
        }

        void Hall(Scene G, int h)
        {
            var b = Bounds(); var f = floors[h] ?? (floors[h] = new Box { x0 = b.x0, x1 = b.x1, z0 = b.z0, z1 = b.z1 });
            f.x0 += (b.x0 - f.x0) * 0.09; f.x1 += (b.x1 - f.x1) * 0.09; f.z0 += (b.z0 - f.z0) * 0.09; f.z1 += (b.z1 - f.z1) * 0.09;
            double fw = f.x1 - f.x0, fd = f.z1 - f.z0, cx = (f.x0 + f.x1) / 2, cz = (f.z0 + f.z1) / 2;
            G.Box(cx, -0.42, cz, fw + 0.7, 0.5, fd + 0.7, metal, 0.2); G.Box(cx, -0.16, cz, fw, 0.34, fd, C(w.floor), 0.16, 0, 1, -1, 0.15);
            var line = C(w.line);
            for (double x = Math.Ceiling(f.x0 / 3) * 3; x < f.x1 - 0.5; x += 3) G.Bit(x, 0.012, cz, 0.05, 0.02, fd - 0.5, line, 0.01, 0, 1, -1, 0);
            for (double z = Math.Ceiling(f.z0 / 3) * 3; z < f.z1 - 0.5; z += 3) G.Bit(cx, 0.012, z, fw - 0.5, 0.02, 0.05, line, 0.01, 0, 1, -1, 0);
            Conveyor(G);
            for (int i = 0, n = session.Opened; i < n; i++) Machine(G, h, i);
            Collector(G, h);
        }

        void Conveyor(Scene G)
        {
            var s = session; double end = s.exit; V3 belt = C(w.belt), rail = metal, slat = Tint.Mix(belt, WHITE, 0.07); bool frenzy = s.frenzy > 0; var route = Session.route;
            for (double d = -1.9; d < end - 0.2; d += 0.8)
            {
                var p = route.At(d + 0.4); G.Push(p.x, 0, p.z, route.Yaw(d + 0.4)); G.Bit(0, 0.62, 0, 0.98, 0.42, 1.7, rail, 0.05, 0, 1, -1, 0.3);
                G.Bit(0, 0.84, 1.08, 0.98, 0.34, 0.2, trim, 0.07, frenzy ? 0.35 : 0); G.Bit(0, 0.84, -1.08, 0.98, 0.34, 0.2, trim, 0.07, frenzy ? 0.35 : 0); G.Pop();
            }
            for (double d = -1.4; d < end; d += 4.2) { var p = route.At(d); G.Push(p.x, 0, p.z, route.Yaw(d)); G.Bit(0, 0.26, -0.85, 0.3, 0.56, 0.3, rail, 0.06); G.Bit(0, 0.26, 0.85, 0.3, 0.56, 0.3, rail, 0.06); G.Pop(); }
            const double pitch = 0.46; long n0 = (long)Math.Floor(this.belt / pitch), k = 0;
            for (double d = this.belt % pitch - 1.9; d < end; d += pitch, k++)
            {
                var p = route.At(d); long id = ((k - n0) % 5 + 5) % 5;
                G.Bit(p.x, 0.93, p.z, 0.38, 0.12, 1.94, frenzy ? Tint.Mix(belt, Tint.Hue(d * 0.03 - time * 0.8), 0.75) : id != 0 ? belt : slat, 0.03, frenzy ? 0.5 : 0, 1, -1, 0.25, Quat.Axis(0, 1, 0, route.Yaw(d)));
            }
        }

        // edge : les flancs, dorés au quatrième palier ; le corps garde toujours la couleur de la machine
        void Gantry(Scene G, V3 col, V3 edge, double h = 3.5, double len = 1.5)
        {
            G.Box(0, 0.16, 0, len + 1, 0.34, 4.2, metal, 0.14);
            for (int s = -1; s <= 1; s += 2) { double z = 1.62 * s; G.Box(0, h / 2, z, len * 0.62, h, 0.52, metal, 0.14); G.Box(0, h * 0.5, z + s * 0.2, len * 0.36, h * 0.62, 0.2, edge, 0.08); G.Box(0, h + 0.1, z * 1.06, len + 0.12, 0.84, 0.34, edge, 0.1, 0, 1, -1, 0.9); }
            G.Box(0, h + 0.1, 0, len, 0.8, 4, col, 0.22, 0, 1, -1, 0.6);
        }

        static readonly double[] CREWX = { 1.55, -1.55, 0.5, -0.5 };
        static readonly string[][] HITS = Enumerable.Range(0, 3).Select(h => Enumerable.Range(0, 8).Select(i => "hit" + h + i).ToArray()).ToArray();
        static readonly string[] BUYS = Enumerable.Range(0, 8).Select(i => "buy" + i).ToArray(), SALES = { "sale0", "sale1", "sale2" };
        void Machine(Scene G, int h, int i)
        {
            var s = session; var st = Site.STATIONS[i]; int stars = Session.Milestones(s.state.stations[i]); double act = Num.Clamp(1 - Math.Abs(near[h][i]) / 1.25, 0, 1), t = time;
            var p = Session.route.At(Session.stationAt[i]); double yaw = st.row == 1 ? PI : 0, back = st.row == 1 ? 1 : -1; V3 col = TINT[i], edge = stars >= 4 ? GOLD : col, band = stars >= 4 ? GOLD : CREAM;
            G.Push(p.x, 0, p.z, yaw, 1 + 0.16 * Wob(BUYS[i], 20, 6) + 0.035 * Wob(HITS[h][i], 30, 12));
            switch (i)
            {
                case 0:
                    double load = s.halls[h];
                    G.Box(0, 0.16, 0, 3, 0.34, 4.2, metal, 0.14); G.Box(0, 2.5, -1.95, 2.1, 5, 0.95, metal, 0.2);
                    G.Box(-0.75, 2, 1.62, 0.4, 4, 0.4, metal, 0.12); G.Box(0.75, 2, 1.62, 0.4, 4, 0.4, metal, 0.12);
                    G.Box(0, 4.45, 0, 2.5, 1.15, 4.1, col, 0.3, 0, 1, -1, 0.65); if (stars >= 4) for (int q = -1; q <= 1; q += 2) G.Box(0, 4.45, 1.5 * q, 2.62, 1.2, 0.34, GOLD, 0.1, 0, 1, -1, 0.9); G.Can(0, 3.72 - load * 0.12, 0, 1.5, 0.7, 1.2, DARK, 0.1); G.Can(0, 5.65, -0.2, 1.5, 1.35, 1.5, CREAM, 0.12, 0, 1.45);
                    for (int k = 0; k < 9; k++) G.Bit(Cos(k * 2.4) * 0.55, 6.28 + 0.1 * Sin(k * 5 + load * 9), -0.2 + Sin(k * 2.4) * 0.55, 0.44, 0.44, 0.44, k % 3 != 0 ? kit[3] : kit[0], 0.12);
                    G.Bit(0, 4.45, 2.1, 1.9, 0.26, 0.08, DARK, 0.04); G.Bit(-0.92 + 0.92 * load, 4.45, 2.14, Math.Max(0.05, 1.84 * load), 0.18, 0.08, C("#7dffb0"), 0.04, 0.9); break;
                case 1:
                    Gantry(G, col, edge, 3.5); double y = 2.95 - act * act * 1.02;
                    G.Can(0, (y + 3.4) / 2, 0, 0.5, 3.6 - y, 0.5, WHITE, 0.05, 0, 1, -1, 0.9); G.Box(0, y, 0, 1.9, 0.24, 1.7, DARK, 0.08); G.Box(0, y - 0.18, 0, 1.6, 0.12, 1.4, PCB, 0.03);
                    for (int k = 0; k < 6; k++) G.Bit(1.25, 0.55 + k * 0.17, back * 2.75, 1.5, 0.11, 1, k % 2 > 0 ? PCB : Tint.Mix(PCB, WHITE, 0.15), 0.03);
                    for (int k = 0; k < 3; k++) G.Bit(-0.5 + k * 0.5, 3.6, 2.02, 0.2, 0.2, 0.1, C("#7dffb0"), 0.05, Sin(t * 6 + k * 2) > 0 || act > 0.2 ? 0.9 : 0.05); break;
                case 2:
                    Gantry(G, col, edge, 3.2, 2.2);
                    for (int q = -1; q <= 1; q += 2) { double x = 0.62 * q; G.Can(x, 2.12, 0, 1.05, 2.3, 1.05, FOAM, 0.16, 0, 1, -1, 0.1, FLAT); for (int k = 0; k < 6; k++) { double a = belt * -1.4 * q + k * PI / 3; G.Bit(x + Cos(a) * 0.5, 2.12 + Sin(a) * 0.5, 0, 0.13, 0.13, 2.2, Tint.Mix(FOAM, WHITE, 0.4), 0.05); } }
                    for (int k = 0; k < 3; k++) G.Can(-0.9 + k * 0.95, 0.72, back * 2.85, 0.85, 1.1, 0.85, Tint.Mix(FOAM, WHITE, k * 0.22), 0.14); break;
                case 3:
                    Gantry(G, col, edge, 3.6, 1.7);
                    for (int k = 0; k < 7; k++) { double z = -1.1 + k * 0.366, v = 2.55 - (act > 0.05 ? 0.62 * Pos(Sin(t * 34 + k * 0.95)) : 0); G.Can(0, v + 0.55, z, 0.2, 1.2, 0.2, WHITE, 0.04, 0, 1, -1, 0.9); G.Bit(0, v - 0.12, z, 0.3, 0.3, 0.26, STEMS[k % 4], 0.05); }
                    for (int k = 0; k < 4; k++) G.Can(-0.45 + k % 2 * 0.9, 4.75, -0.8 + (k >> 1) * 1.6, 0.6, 1.3, 0.6, Tint.Mix(STEMS[k], WHITE, 0.25), 0.14, 0, 1, -1, 0.8); break;
                case 4:
                    Gantry(G, col, edge, 3.35, 2.1); double jig = act * 0.05 * Sin(t * 60);
                    G.Box(jig, 4.6, 0, 2.7, 0.24, 3.3, metal, 0.1); G.Box(jig, 3.05, 0, 1.6, 0.5, 2, DARK, 0.1, 0, 1.25);
                    for (int k = 0; k < 4; k++) G.Bit((k % 2 > 0 ? 1.25 : -1.25) + jig, 5.25, k < 2 ? -1.5 : 1.5, 0.16, 1.3, 0.16, metal, 0.05);
                    for (int k = 0; k < 26; k++) { double a = k * 2.399, r = 0.24 * Math.Sqrt(k); G.Bit(Cos(a) * r * 0.95 + jig, 5 + k * 7 % 5 * 0.17 + act * 0.07 * Sin(t * 40 + k), Sin(a) * r * 1.15, 0.46, 0.34, 0.46, kit[k % 4 % 3], 0.07, 0, 0.78, -1, 0.4, Quat.Axis(0.6, 0.4, 0.69, k)); } break;
                case 5:
                    G.Box(0, 0.16, 0, 3.6, 0.34, 4.2, metal, 0.14);
                    for (int k = 0; k < 4; k++)
                    {
                        double x = -1.35 + k * 0.9, e = 0.72 + 0.28 * act; var c = Tint.Hue(t * 0.22 + k * 0.13);
                        for (int q = -1; q <= 1; q += 2) { double z = 1.6 * q; G.Box(x, 1.55, z, 0.42, 2.9, 0.42, DARK, 0.14); G.Bit(x, 1.6, z - q * 0.2, 0.2, 2.3, 0.14, c, 0.05, e); }
                        G.Box(x, 3.05, 0, 0.42, 0.44, 3.6, DARK, 0.14); G.Bit(x, 2.85, 0, 0.2, 0.14, 2.8, c, 0.05, e); G.Bit(x, 3.3, 0, 0.22, 0.1, 2.9, c, 0.04, e);
                    }
                    G.Box(0, 3.62, 0, 1.6, 0.6, 1.4, col, 0.2); if (stars >= 4) G.Box(0, 3.62, 0, 0.5, 0.66, 1.46, GOLD, 0.08, 0, 1, -1, 0.9); break;
                case 6:
                    Gantry(G, col, edge, 3.5, 2.4);
                    for (int k = 0; k < 9; k++) { double x = -1.2 + k * 0.3, d = act > 0.02 ? Pos(Sin(t * 16 - k * 0.7)) : 0; for (int q = -1; q <= 1; q += 2) { G.Bit(x, 2.75 - d * 0.62, 0.35 * q, 0.14, 1.1, 0.14, WHITE, 0.04, 0, 1, -1, 0.8); G.Bit(x, 2.14 - d * 0.62, 0.35 * q, 0.24, 0.24, 0.24, C("#ff7a6b"), 0.1); } }
                    G.Box(0, 2.2, back * 2.7, 2.6, 1.7, 0.4, DARK, 0.14);
                    for (int k = 0; k < 9; k++) { double v = 0.12 + 0.95 * act * Math.Abs(Sin(t * 13 + k * 1.7)) + 0.1 * Math.Abs(Sin(t * 2 + k)); G.Bit(-1 + k * 0.25, 1.55 + v / 2, back * 2.7 + 0.24, 0.16, v, 0.06, Tint.Hue(0.35 + k * 0.03), 0.02, 0.85); } break;
                default:
                    G.Box(0, 0.16, 0, 4.2, 0.34, 4.2, metal, 0.14); double lid = 0.05 * Pos(Wob(HITS[h][i], 18, 6));
                    G.Box(0, 2.62 + lid, 0, 3.9, 1.7, 3.5, col, 0.3, 0, 1, -1, 0.5); G.Box(0, 1, -1.55, 3.9, 1.9, 0.44, col, 0.14); G.Box(0, 1, 1.55, 3.9, 1.9, 0.44, col, 0.14);
                    G.Box(0, 2.66 + lid, 0, 0.6, 1.82, 3.62, band, 0.1); G.Box(0, 3.5 + lid, 0, 4, 0.14, 0.6, band, 0.06);
                    for (int q = -1; q <= 1; q += 2) G.Can(0.5 * q, 3.95 + lid, 0, 1, 0.34, 0.62, band, 0.14, 0, 1, -1, 0.5, Quat.Axis(0, 0, 1, 0.5 * q));
                    for (int k = 0; k < 4; k++) Gift(G, -1.3 + k % 2 * 1.5, 0.4 + (k >> 1) * 0.8, back * 2.9, 1.3, 0.75, 0.9, TINT[(k * 3 + 1) % 8]); break;
            }
            // étoiles de palier sur le socle, puis l'équipe
            for (int k = 0; k < Math.Min(stars, 6); k++) G.Can(-0.95 + k * 0.38, 0.2, -back * 2.16, 0.28, 0.1, 0.28, GOLD, 0.03, 0.35, 1, -1, 0.9, FLAT);
            G.Pop();
            for (int k = 0; k < Math.Min(4, stars); k++) Worker(G, p.x + CREWX[k], p.z + (k > 1 ? 3.15 : 2.75), i * 7 + k + h * 3, act, TINT[(i + k * 2) % 8]);
        }

        // Un petit employé à tête de touche
        void Worker(Scene G, double x, double z, int seed, double act, V3 col)
        {
            // quatre métiers, chacun à son rythme : 0 saute et applaudit, 1 tape au marteau, 2 porte une pièce, 3 surveille la main au front
            int job = seed % 4; bool busy = act > 0.1, calm = prefs.calm; double r = 0.78 + seed * 5 % 11 * 0.045, t = time * r, move = calm ? 0 : 1, breath = Sin(t * 1.7 + seed * 2);
            double hop = move * ((job == 0 ? Math.Abs(Sin(t * 9 + seed)) * 0.42 : job == 2 ? Math.Abs(Sin(t * 6 + seed)) * 0.16 : 0) * act + Pos(breath) * 0.05), turn = Sin(t * 0.8 + seed) * (job == 3 ? 0.75 : 0.35) * (calm ? 0.4 : 1);
            if (job == 2) x += move * 0.16 * Sin(t * 1.1 + seed);
            G.Push(x, hop, z, turn + 0.2);
            G.Bit(-0.13, 0.12, 0.02, 0.17, 0.24, 0.24, DARK, 0.06); G.Bit(0.13, 0.12, 0.02, 0.17, 0.24, 0.24, DARK, 0.06); G.Bit(0, 0.42, 0, 0.5, 0.44, 0.36, col, 0.13);
            for (int a = -1; a <= 1; a += 2)
            {
                double arm = job == 2 ? -1.25 : !busy ? -0.2 * a + 0.12 * move * breath : job == 0 ? (Sin(t * 18 + seed) * 0.5 * move - 0.9) * a : job == 1 ? (a > 0 ? -1.3 + 0.85 * move * Sin(t * 13 + seed) : -0.25) : a > 0 ? -2.5 + 0.2 * move * Sin(t * 3 + seed) : -0.15, far = job == 2 ? 0.14 : 0;
                G.Bit(a * 0.34, 0.48 + (busy && job != 3 ? 0.1 : 0), far, 0.13, 0.36, 0.15, col, 0.06, 0, 1, -1, 0.3, Quat.Axis(1, 0, 0, arm));
            }
            if (job == 2) G.Bit(0, 0.55, 0.4, 0.42, 0.2, 0.26, TINT[(seed + 3) % 8], 0.05); else if (job == 1) { G.Bit(0.34, 0.78, 0.3, 0.07, 0.07, 0.34, metal, 0.02); G.Bit(0.34, 0.8, 0.5, 0.2, 0.16, 0.14, GOLD, 0.03); }
            G.Box(0, 0.98, 0, 0.78, 0.64, 0.74, kit[seed % 3 == 0 ? 2 : 0], 0.12, 0, 0.8, -1, 0.5);
            double blink = Sin(t * 1.3 + seed * 3) > 0.985 ? 0.02 : 0.15; G.Bit(-0.15, 0.97, 0.36, 0.1, blink, 0.06, DARK, 0.03); G.Bit(0.15, 0.97, 0.36, 0.1, blink, 0.06, DARK, 0.03);
            G.Pop();
        }
        void Gift(Scene G, double x, double y, double z, double w, double h, double d, V3 col) { G.Box(x, y, z, w, h, d, col, 0.08, 0, 1, -1, 0.5); G.Bit(x, y, z, w * 0.16, h + 0.03, d + 0.03, CREAM, 0.03); G.Bit(x, y, z, w + 0.03, h + 0.03, d * 0.2, CREAM, 0.03); }

        void Collector(Scene G, int h)
        {
            var s = session; var p = Session.route.At(s.exit); double t = time, hit = Wob(SALES[h], 22, 7), up = Pos(hit), glow = 0.55 + 0.4 * up; var g = C("#5dffa8");
            G.Push(p.x, 0, p.z, Session.route.Yaw(s.exit), 1 + 0.06 * hit);
            G.Box(1.1, 0.42, 0, 3, 0.86, 3.4, metal, 0.24); G.Box(1.1, 0.9, 0, 2.6, 0.16, 3, GOLD, 0.07, 0, 1, -1, 0.9);
            G.Can(1.1, 0.99, 0, 2.3, 0.06, 2.5, DARK, 0.02); G.Can(1.1, 1.01, 0, 2.1, 0.06, 2.3, g, 0.02, glow * 0.75);
            for (int q = -1; q <= 1; q += 2) { G.Box(1.1, 1.7, 1.62 * q, 0.5, 2.4, 0.42, metal, 0.14); G.Bit(0.83, 1.7, 1.62 * q, 0.08, 1.8, 0.16, g, 0.03, glow); }
            G.Box(1.1, 2.95, 0, 0.7, 0.5, 3.8, GOLD, 0.18, 0, 1, -1, 0.9);
            coinSpin[h] += 0.02 + 0.3 * up;
            G.Push(1.1, 4.15 + 0.12 * Sin(t * 2.4) + 0.35 * up, 0, coinSpin[h]);
            G.Can(0, 0, 0, 1.5, 0.26, 1.5, GOLD, 0.09, 0.12, 1, -1, 1, FLAT); G.Can(0, 0, 0, 1.08, 0.32, 1.08, Tint.Mix(GOLD, WHITE, 0.35), 0.05, 0.15, 1, -1, 1, FLAT);
            G.Bit(0, 0, 0, 0.46, 0.46, 0.4, GOLD, 0.08, 0.1); G.Pop(); G.Pop();
        }

        void Keyboard(Scene G, Item it)
        {
            var s = session; var L = KeyLayout.ALL[it.model]; double at = it.view, t = time, gone = Num.Clamp((s.exit - at) / 1.5, 0, 1); var p = Session.route.At(at); var S = Session.stationAt; int opened = s.Opened;
            double y = BELT, size = 0.25 + 0.75 * gone;
            if (it.age < Site.DROP_TIME) { double k = it.age / Site.DROP_TIME; y += 2.3 * (1 - k * k); }
            double since = double.IsNaN(it.hit) ? 9 : t - it.hit, sq = since < 0.6 ? 1 - 0.28 * Math.Exp(-since * 9) * Cos(since * 26) : 1;
            G.Push(p.x + it.hall * Site.HALL_PITCH, y - (1 - gone) * 0.5, p.z, Session.route.Yaw(at), size);
            bool gold = it.gold; V3 Tone(V3 c) => gold ? Tint.Mix(GOLD, c, 0.12) : c; double e = gold ? 0.16 + 0.1 * Sin(t * 8) : 0, gl = gold ? 1 : 0.45;
            if ((it.parts & 128) != 0) { Gift(G, 0, 0.42, 0, Math.Min(3.6, L.w + 0.35), 0.84, L.d + 0.3, Tone(TINT[it.id % 8])); for (int q = -1; q <= 1; q += 2) G.Can(0.24 * q, 0.95, 0, 0.5, 0.2, 0.34, CREAM, 0.08, 0, 1, -1, 0.5, Quat.Axis(0, 0, 1, 0.5 * q)); G.Pop(); return; }
            double lit = at - S[5], H = 0.26 * sq;
            G.Box(0, H / 2, 0, L.w, H, L.d, Tone(kit[3]), 0.07, e, 1, -1, gl); if ((it.parts & 2) == 0) G.Bit(0, H, 0, L.w - 0.14, 0.03, L.d - 0.14, Tone(Tint.Mix(kit[3], DARK, 0.22)), 0.02);
            if (lit > -L.w / 2 && opened > 5) for (int k = 0; k < 6; k++) { double x = -L.w / 2 + (k + 0.5) * L.w / 6; if (lit + x > 0) G.Bit(x, 0.05, 0, L.w / 6, 0.07, L.d + 0.1, Tint.Hue(t * 0.35 + x * 0.16), 0.02, 0.95); }
            double top = H;
            if ((it.parts & 2) != 0) { G.Bit(0, top + 0.02, 0, L.w - 0.12, 0.05, L.d - 0.12, PCB, 0.02); top += 0.045; }
            if ((it.parts & 4) != 0) { G.Bit(0, top + 0.025, 0, L.w - 0.12, 0.06, L.d - 0.12, FOAM, 0.02, 0, 1, -1, 0.1); top += 0.05; }
            bool sw = opened > 3 && at + L.w / 2 > S[3], cap = opened > 4 && at + L.w / 2 > S[4]; double test = opened > 6 ? at - S[6] : -99, u = L.u; bool near = Math.Abs(test) < 1.6;
            // avant les switches, chaque touche à venir a déjà sa place : un clavier se reconnaît dès le boîtier nu
            bool pcb = (it.parts & 2) != 0, foam = (it.parts & 4) != 0; V3 well = Tone(foam ? Tint.Mix(FOAM, DARK, 0.3) : pcb ? COPPER : Tint.Mix(kit[3], DARK, 0.62)); double hole = foam ? 0.6 : pcb ? 0.42 : 0.74;
            foreach (var key in L.keys)
                {
                    double a = at + key.x, fall = a - S[4]; if (!sw || a < S[3]) { G.Bit(key.x, top + 0.02, key.z, pcb && !foam ? u * hole : key.w * hole, 0.03, key.d * hole, well, 0.01, 0, 1, -1, pcb && !foam ? 0.9 : 0.1); continue; }
                    if (!cap || fall < 0) { G.Bit(key.x, top + 0.05, key.z, u * 0.52, 0.12, u * 0.52, gold ? GOLD : STEMS[it.model % 4], 0.02); continue; }
                    double lift = fall < 0.85 ? (1 - fall / 0.85) * (1 - fall / 0.85) * 1.25 : 0, dip = near ? Pos(Sin(t * 16 - key.x * 2.4 + key.z)) * 0.07 : 0;
                    var c = Tone(kit[key.m]); bool on = lit + key.x > 0 && opened > 5;
                    G.Bit(key.x, top + 0.075 + lift - dip, key.z, key.w, 0.17, key.d, on && !gold ? Tint.Mix(c, Tint.Hue(t * 0.35 + key.x * 0.16), 0.28) : c, 0.03, on ? 0.12 : e, 0.8, -1, gl);
                }
            if ((it.parts & 64) != 0) G.Can(L.w / 2 - 0.14, top + 0.24, -L.d / 2 + 0.1, 0.34, 0.07, 0.34, GOLD, 0.03, 0.3, 1, -1, 1);
            G.Pop();
            if (gold && dice.NextDouble() < 0.25) Burst(new V3(p.x + it.hall * Site.HALL_PITCH + (dice.NextDouble() - 0.5) * L.w, y + 0.6, p.z), 1, SPARK, 2.2, 0.12, 0.8);
        }
        static readonly V3[] SPARK = { GOLD, CREAM };

        // Socle de la prochaine machine
        void Pad(Scene G)
        {
            var s = session; int n = s.Opened; if (n >= 8) return;
            var p = StationPoint(n); bool ok = s.state.coins >= Site.STATIONS[n].open || s.unlimited; var c = ok ? C("#5dffa8") : Tint.Mix(TINT[n], CREAM, 0.35); double k = ok ? 1 + 0.05 * Sin(time * 6) : 1;
            G.Can(p.x, -0.18, p.z, 4.5, 0.5, 4.5, metal, 0.16); G.Can(p.x, 0.08, p.z, 4.1 * k, 0.12, 4.1 * k, c, 0.05, ok ? 0.6 : 0); G.Can(p.x, 0.12, p.z, 3.4 * k, 0.12, 3.4 * k, C(w.floor), 0.05);
        }

        void Flyer(Scene G)
        {
            double t = time; var d = DronePoint(); G.Push(d.x, d.y, d.z, 0.4 + Sin(t * 0.7) * 0.2); G.Turn(Quat.Axis(0, 0, 1, Sin(t * 1.9) * 0.07));
            G.Box(0, 0, 0, 1.5, 0.55, 1.1, CREAM, 0.24, 0, 1, -1, 0.7); G.Box(0, 0.1, 0.5, 0.8, 0.26, 0.2, C("#2fd0c8"), 0.08, 0.6);
            for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2) { G.Bit(a * 0.95, 0.12, b * 0.75, 0.9, 0.12, 0.14, metal, 0.05, 0, 1, -1, 0.4, Quat.Axis(0, 1, 0, -a * b * 0.65)); G.Can(a * 1.25, 0.3, b, 0.2, 0.3, 0.2, metal, 0.05); G.Bit(a * 1.25, 0.48, b, 1.3, 0.04, 0.12, DARK, 0.02, 0, 1, -1, 0.4, Quat.Axis(0, 1, 0, t * 40 * a)); }
            G.Bit(-0.45, -0.55, 0, 0.05, 0.8, 0.05, DARK, 0.02); G.Bit(0.45, -0.55, 0, 0.05, 0.8, 0.05, DARK, 0.02);
            Gift(G, 0, -1.4, 0, 1.5, 1.1, 1.3, C("#22b8c9")); G.Pop(); G.Pop();
        }
        public V3 DronePoint() { var b = Bounds(); double t = time, k = drone; return new V3(Num.Lerp(b.x0 - 24, (b.x0 + b.x1) / 2 + 1, k) + Sin(t * 0.9) * 0.5, Num.Lerp(16, 7.2, k) + Sin(t * 2.1) * 0.25, b.z0 + 1.5); }

        // Tapis de coupe quadrillé : le bureau n'est jamais une surface vide, même au zoom le plus large
        void Mat(Scene G)
        {
            double x0 = -64, x1 = 64 + (session.state.halls - 1) * Site.HALL_PITCH, z0 = -34, z1 = 60; var desk = C(w.desk); V3 mat = Tint.Mix(desk, C(w.mat), 0.16), thin = Tint.Mix(mat, WHITE, 0.07), bold = Tint.Mix(mat, WHITE, 0.17);
            G.Box((x0 + x1) / 2, -0.57, (z0 + z1) / 2, x1 - x0, 0.14, z1 - z0, mat, 0.05, 0, 1, -1, 0.04);
            for (double x = x0 + 4; x < x1; x += 4) { bool five = (int)Math.Round((x - x0) / 4) % 5 == 0; G.Bit(x, -0.495, (z0 + z1) / 2, five ? 0.16 : 0.07, 0.02, z1 - z0 - 2, five ? bold : thin, 0.005, 0, 1, -1, 0); }
            for (double z = z0 + 2; z < z1; z += 4) { bool five = (int)Math.Round((z - z0 - 2) / 4) % 5 == 0; G.Bit((x0 + x1) / 2, -0.495, z, x1 - x0 - 2, 0.02, five ? 0.16 : 0.07, five ? bold : thin, 0.005, 0, 1, -1, 0); }
        }

        // ---- pièces du métier, à taille réelle ----
        static readonly V3 STEEL = C("#c9ced2"), CASE = C("#2b343b"), CLEAR = C("#e9eef0"), BOARD = C("#2f7d5b");
        // Un switch : boîtier, capot clair, tige en croix de la couleur du ressenti
        void Switch(Scene G, double x, double z, V3 stem, double yaw, double k = 1)
        {
            if (k < 0.02) return; G.Push(x, -0.5, z, yaw, k); G.Box(0, 0.75, 0, 3.7, 1.5, 3.7, CASE, 0.2); G.Box(0, 2, 0, 3.4, 1.2, 3.4, CLEAR, 0.25, 0, 0.78, -1, 0.9);
            G.Bit(0, 2.95, 0, 1.5, 0.9, 1.5, stem, 0.12); G.Bit(0, 3.6, 0, 1.15, 0.7, 0.36, stem, 0.06); G.Bit(0, 3.6, 0, 0.36, 0.7, 1.15, stem, 0.06); G.Pop();
        }
        void Screw(Scene G, double x, double z, double yaw, double k = 1) { if (k < 0.02) return; G.Push(x, -0.5, z, yaw, k); G.Can(0, 0.35, 0, 1.5, 0.7, 1.5, STEEL, 0.2, 0, 1, -1, 1); G.Bit(0, 0.7, 0, 1, 0.06, 0.2, CASE, 0.02); G.Bit(0, 0.7, 0, 0.2, 0.06, 1, CASE, 0.02); G.Pop(); }
        void Loose(Scene G, double x, double z, int glyph, V3 c, double yaw, double k = 1) { if (k < 0.02) return; G.Push(x, -0.5, z, yaw, k); G.Box(0, 1.3, 0, 3.9, 2.6, 3.9, c, 0.4, 0, 0.76, glyph, 0.5); G.Pop(); }

        // L'établi autour du plateau. Ce qui se trouve sur une future rangée s'efface avant que le plateau ne s'étende.
        double row1 = 1, row2 = 1;
        void Bench(Scene G)
        {
            int n = session.Opened; bool many = session.state.halls > 1; row1 += ((n < 3 && !many ? 1 : 0) - row1) * 0.14; row2 += ((n < 5 && !many ? 1 : 0) - row2) * 0.14; var m = kit; double x2 = (session.state.halls - 1) * Site.HALL_PITCH;
            // devant : switches, touches et vis en attente de montage
            Switch(G, -10.2, -1.8, C("#e2504a"), 0.25, row1); Switch(G, -6.2, 0.2, C("#3f9be0"), -0.35, row1); Loose(G, -10.4, 3.6, 7, m[2], 0.4, row1); Screw(G, -7, -2.9, 0.4, row1); Screw(G, -2.2, -2.7, 1.1, row1); Loose(G, 6.2, 1.2, 14, m[0], -0.3, row1); Switch(G, 11.4, -0.6, C("#8a5a3c"), 0.5, row1); Screw(G, 1.8, 2.4, 0.2, row1);
            Switch(G, -12.2, 9.4, C("#f2b92e"), -0.2, row2); Loose(G, -5.6, 7.4, 11, m[1], 0.2, row2); Switch(G, 0.4, 9.2, C("#7a6bd8"), 0.6, row2); Screw(G, 5.4, 7.2, 0.8, row2); Loose(G, 11.4, 8.4, 3, m[0], -0.5, row2);
            // derrière : le circuit d'un vrai clavier, avec ses emplacements de switches
            G.Push(3.6, -0.5, -20.4, 0.06); G.Box(0, 0.2, 0, 21, 0.4, 11.4, BOARD, 0.12, 0, 1, -1, 0.7); var pad = C("#e9c46a"); var hole = C("#1f5a41");
            for (int r = 0; r < 2; r++) for (int c = 0; c < 4; c++) { double x = -7.6 + c * 5 + r * 0.8, z = -2.6 + r * 5; G.Bit(x, 0.42, z, 3.9, 0.06, 3.9, hole, 0.02); G.Can(x, 0.46, z, 1.2, 0.08, 1.2, CASE, 0.02); G.Can(x - 1.2, 0.46, z - 0.9, 0.6, 0.1, 0.6, pad, 0.02, 0, 1, -1, 1); G.Can(x + 0.8, 0.46, z - 1.4, 0.6, 0.1, 0.6, pad, 0.02, 0, 1, -1, 1); }
            for (int c = 0; c < 9; c++) G.Bit(-8.8 + c * 2.2, 0.42, 5.2, 1.3, 0.06, 0.18, pad, 0.02); G.Pop();
            Switch(G, -4, -22.6, C("#e2504a"), 0.06); Switch(G, 1, -22.9, C("#e2504a"), 0.06); Loose(G, -3, -17.6, 19, m[0], 0.06); Screw(G, -9.6, -16.2, 0.5); Screw(G, 16.2, -16.6, 0.9);
            // câble enroulé
            G.Push(-17.4, -0.5, -21.6); var cord = Tint.Mix(trim, CASE, 0.12); for (int k = 0; k < 3; k++) for (int i = 0; i < 18; i++) { double a = i * PI / 9 + k * 0.4, q = 3.6 + (k == 1 ? 0.5 : 0); G.Bit(Cos(a) * q, 0.45 + k * 0.62, Sin(a) * q, 0.8, 0.8, 1.5, cord, 0.3, 0, 1, -1, 0.4, Quat.Axis(0, 1, 0, -a)); } G.Box(4.9, 0.6, 3.4, 1.5, 0.8, 3.4, CASE, 0.2, 0, 1, -1, 0.4, Quat.Axis(0, 1, 0, 0.5)); G.Bit(5.9, 0.6, 5.4, 0.9, 0.4, 1.4, STEEL, 0.1, 0, 1, -1, 1, Quat.Axis(0, 1, 0, 0.5)); G.Pop();
            // au large : règle, tournevis, pince, et le clavier fini au fond du bureau
            G.Push(2, -0.5, 24, -0.05); G.Box(0, 0.2, 0, 62, 0.4, 6, STEEL, 0.08, 0, 1, -1, 0.9); for (int k = 0; k <= 60; k++) G.Bit(-30 + k, 0.42, k % 5 == 0 ? -2 : -2.4, 0.12, 0.03, k % 5 == 0 ? 1.8 : 1, CASE, 0.01); G.Pop();
            G.Push(-36, -0.5, -4, 0.25); G.Can(0, 1.8, 9, 3.4, 15, 3.4, C("#e2504a"), 0.7, 0, 1, -1, 0.6, FLAT); G.Can(0, 1.8, 0.6, 2.2, 2.4, 2.2, CASE, 0.2, 0, 1, -1, 0.4, FLAT); G.Can(0, 1.8, -8.4, 1, 16, 1, STEEL, 0.2, 0, 1, -1, 1, FLAT); G.Pop();
            G.Push(36 + x2, -0.5, 24, -0.4); for (int q = -1; q <= 1; q += 2) G.Bit(q * 1.1, 0.8, -4, 0.9, 0.5, 30, STEEL, 0.15, 0, 1, -1, 1, Quat.Axis(0, 1, 0, q * 0.055)); G.Box(0, 0.8, 11.4, 2.6, 0.9, 3, STEEL, 0.3, 0, 1, -1, 1); G.Pop();
            Switch(G, 33 + x2, -22, C("#3f9be0"), 0.4); Switch(G, 39 + x2, -17, C("#e2504a"), -0.3); Switch(G, 37 + x2, 6, C("#f2b92e"), 0.2); Front(G, m, x2);
            G.Push(6 + x2 / 2, -0.6, -48, 0); G.Box(0, 1.6, 0, 84, 3.2, 27, metal, 1); for (int r = 0; r < 4; r++) for (int c = 0; c < 15; c++) { if (r == 3 && c > 3 && c < 10) { if (c == 4) G.Box(-37.8 + 6.5 * 5.4, 3.9, 9, 31.6, 2.6, 5, m[1], 0.5, 0, 0.94, -1, 0.5); continue; } bool side = c == 0 || c > 12; G.Box(-37.8 + c * 5.4, 3.9, -9 + r * 6, 5, 2.6, 5, r == 1 && c == 14 ? m[2] : side ? m[1] : m[0], 0.5, 0, 0.78, -1, 0.5); } G.Pop();
        }

        // Au premier plan, derrière la règle : casier de tri, colis prêts à partir et, avec les halls, un clavier fini puis une plaque de switches
        void Front(Scene G, V3[] m, double x2)
        {
            G.Push(-17, -0.5, 37, 0.1); G.Box(0, 0.3, 0, 34, 0.6, 15, CASE, 0.3); for (int q = -1; q <= 1; q++) G.Box(0, 1.3, q * 7.2, 34, 2, 0.6, metal, 0.2); for (int q = 0; q <= 5; q++) G.Box(-16.7 + q * 6.68, 1.3, 0, 0.6, 2, 14.6, metal, 0.2);
            for (int b = 0; b < 10; b++) { var c = b % 4 == 3 ? TINT[b % 8] : m[b * 2 % 3]; double x = -13.4 + b % 5 * 6.68, z = b < 5 ? -3.6 : 3.6; for (int k = 0; k < 5; k++) { double a = k * 2.399 + b, r = k == 0 ? 0 : 1.55; G.Bit(x + Cos(a) * r, 1.2 + (k == 0 ? 1.1 : k % 2 * 0.35), z + Sin(a) * r, 2, 1.5, 2, c, 0.25, 0, 0.78, -1, 0.5, Quat.Axis(0.3, 0.9, 0.3, a)); } } G.Pop();
            G.Push(21 + x2, -0.5, 39, -0.25); Gift(G, 0, 2, 0, 9, 4, 7, TINT[6]); Gift(G, -0.6, 5.4, 0.3, 6.6, 2.8, 5, TINT[0]); Gift(G, 8.6, 1.6, 1.6, 6, 3.2, 6, TINT[4]); Gift(G, 5, 1.2, 7.4, 7.4, 2.4, 4.4, TINT[3]); G.Can(-7.6, 0.9, 4.6, 4.4, 1.8, 4.4, C("#d8a861"), 0.3); G.Can(-7.6, 1, 4.6, 2.6, 1.84, 2.6, CASE, 0.1); G.Pop();
            if (session.state.halls > 1) { G.Push(25, -0.5, 38, -0.12); G.Box(0, 0.8, 0, 27, 1.6, 11, m[3], 0.5); for (int r = 0; r < 4; r++) for (int c = 0; c < 11; c++) { if (r == 3 && c > 2 && c < 8) { if (c == 3) G.Bit(0, 2, 3.75, 11.6, 1.3, 2.1, m[0], 0.25, 0, 0.9, -1, 0.5); continue; } G.Bit(-12 + c * 2.4, 2, -3.75 + r * 2.5, 2.1, 1.3, 2.1, r == 0 && c == 0 || r == 2 && c == 10 ? m[2] : c == 0 || c == 10 || r == 3 ? m[1] : m[0], 0.25, 0, 0.78, -1, 0.5); } G.Pop(); }
            if (session.state.halls > 2) { G.Push(63, -0.5, 38, 0.1); G.Box(0, 0.4, 0, 25, 0.8, 12, FOAM, 0.3, 0, 1, -1, 0.1); for (int k = 0; k < 18; k++) Switch(G, -10 + k % 6 * 4, -3.9 + k / 6 * 3.9, STEMS[(k + k / 6) % 4], 0, 0.72); G.Pop(); }
        }

        // Le bureau à l'échelle humaine autour de la miniature
        void Props(Scene G)
        {
            var m = kit; double x2 = (session.state.halls - 1) * Site.HALL_PITCH;
            G.Push(-25, -0.6, -13); G.Can(0, 4.2, 0, 8.4, 8.4, 8.4, CREAM, 0.5, 0, 1.06, -1, 0.8); G.Can(0, 8.3, 0, 7.6, 0.4, 7.6, C("#5b3520"), 0.1, 0, 1, -1, 0.9);
            for (int k = 0; k < 7; k++) { double a = -PI / 2 + k * PI / 6; G.Can(-4.2 - Cos(a) * 2, 4.4 + Sin(a) * 2.3, 0, 1, 1.5, 1, CREAM, 0.4, 0, 1, -1, 0.8, Quat.Axis(0, 0, 1, a)); }
            G.Bit(0, 4, 4.3, 3, 2.6, 0.3, trim, 0.1);
            if (!prefs.calm) for (int k = 0; k < 5; k++) { double f = (time * 0.22 + k / 5.0) % 1, z = 0.7 * (1 - f); G.Bit(Sin(f * 5 + k) * 1.2, 8.8 + f * 5, 0, z, z, z, WHITE, 0.35, 0.25); }
            G.Pop();
            G.Push(-24, -0.6, 6, 0.35); G.Can(0, 0.55, 0, 1.1, 17, 1.1, C("#f2b92e"), 0.12, 0, 1, -1, 0.5, FLAT); G.Can(0, 0.55, 9.2, 1.1, 1.4, 1.1, C("#f3d9b0"), 0.05, 0, 0.15, -1, 0.2, FLAT); G.Can(0, 0.55, -9, 1.14, 1.1, 1.14, C("#c9ced2"), 0.05, 0, 1, -1, 0.9, FLAT); G.Can(0, 0.55, -10, 1.1, 1.1, 1.1, C("#ef7f8c"), 0.3, 0, 1, -1, 0.2, FLAT); G.Pop();
            void Cap(double x, double z, int k, V3 c, double yaw) { G.Push(x, -0.6, z, yaw); G.Box(0, 1.7, 0, 5, 3.4, 5, c, 0.5, 0, 0.76, k, 0.5); G.Pop(); }
            Cap(-20, 17, 8, m[2], 0.5); Cap(25 + x2, 14, 16, m[0], -0.4); Cap(24.5 + x2, -14, 24, m[1], 0.3); Cap(27 + x2, -7, 10, m[2], -0.7); Cap(19.5, -23.5, 12, m[0], 0.2); Cap(26, -28, 14, m[1], -0.15);
            G.Push(-11, -0.6, -27.6, 0.3); G.Can(0, 2.2, 0, 6, 4.4, 6, C("#d9704e"), 0.3, 0, 1.18, -1, 0.3); G.Can(0, 4.3, 0, 6.2, 0.4, 6.2, C("#5a3d2b"), 0.1);
            for (int k = 0; k < 13; k++) { double a = k * 2.4, l = 2.6 + k % 4 * 0.9; G.Box(Cos(a) * l * 0.55, 6 + k % 3 * 1.2, Sin(a) * l * 0.55, 1.1, l * 1.7, 0.4, Tint.Mix(C("#3f9b5c"), C("#8fce6a"), k % 5 / 5.0), 0.2, 0, 0.35, -1, 0.3, Quat.Axis(0, 1, 0, -a) * Quat.Axis(0, 0, 1, -0.55)); }
            G.Pop();
            G.Push(24 + x2, -0.6, 3, -0.15); for (int k = 0; k < 3; k++) G.Box(k * 0.4, 0.2 + k * 0.35, k * 0.3, 6.4, 0.3, 6.4, C(k == 0 ? "#ffe27a" : k == 1 ? "#ff9eb5" : "#9fe3d4"), 0.05, 0, 1, -1, 0.05, Quat.Axis(0, 1, 0, k * 0.12)); G.Pop();
        }
    }
}
