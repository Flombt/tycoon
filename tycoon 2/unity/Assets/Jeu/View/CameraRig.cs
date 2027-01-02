using System;
using System.Collections.Generic;

namespace Vallee
{
    // Ce que le rendu doit savoir de la caméra.
    public sealed class Look { public P right, up, forward, center; public double halfX, halfY, pitch; }
    public struct Bounds2 { public double x0, x1, z0, z1; }

    // L'étendue d'un objet sur les axes de la vue, et une zone de l'écran en pixels.
    public sealed class Reach
    {
        public double a0 = double.PositiveInfinity, a1 = double.NegativeInfinity, b0 = double.PositiveInfinity, b1 = double.NegativeInfinity;
        public static Reach Union(List<Reach> l) { var r = new Reach(); foreach (var o in l) { r.a0 = Math.Min(r.a0, o.a0); r.a1 = Math.Max(r.a1, o.a1); r.b0 = Math.Min(r.b0, o.b0); r.b1 = Math.Max(r.b1, o.b1); } return r; }
    }
    public struct Area
    {
        public double x0, x1, y0, y1;
        public Area(double x0, double x1, double y0, double y1) { this.x0 = x0; this.x1 = x1; this.y0 = y0; this.y1 = y1; }
    }

    // Où dessiner chaque cadran : jamais sous un bouton (`solid`, en pixels), ni sur un autre cadran. Les cycles d'abord, puis les usagers.
    // Un cadran suit son client de gauche à droite ; il monte juste assez pour dégager la rangée des employés (`row`), et ne va jamais sur
    // une enseigne (`signs`).
    public static class DialPlan
    {
        public struct Spot { public double x, y, r, t; }
        static readonly (double i, double j)[] BIG = { (0, 0), (0, -2.3), (0, -4.6), (2.3, 0), (-2.3, 0), (4, 0), (-4, 0) }, SMALL = { (0, 0), (0, -2.1), (2.1, 0), (-2.1, 0) };
        public static List<Spot> Place(CameraRig c, List<Dial> dials, List<Area> solid, List<Plate> signs)
        {
            var spots = new List<Spot>();
            double size = Math.Max(6.5, Math.Min(11, 160 / c.h));
            if (c.height / 2 / c.h < 11) return spots;
            var plates = new List<Area>();
            foreach (var q in signs)
            {
                var a = c.Project(q.x - q.w, q.y0, q.z); var b = c.Project(q.x + q.w, q.y0, q.z); var d = c.Project(q.x - q.w, q.y1, q.z); var e = c.Project(q.x + q.w, q.y1, q.z);
                plates.Add(new Area(Math.Min(a.x, d.x), Math.Max(b.x, e.x), Math.Min(d.y, e.y), Math.Max(a.y, b.y)));
            }
            bool Free(double x, double y, double r)
            {
                foreach (var q in plates) if (Js.Hypot(x - Js.Clamp(x, q.x0, q.x1), y - Js.Clamp(y, q.y0, q.y1)) < r + 1) return false;
                if (!(x > r && y > r && x < c.width - r && y < c.height - r)) return false;
                foreach (var q in solid) if (Js.Hypot(x - Js.Clamp(x, q.x0, q.x1), y - Js.Clamp(y, q.y0, q.y1)) < r + 2) return false;
                foreach (var o in spots) if (Js.Hypot(o.x - x, o.y - y) < o.r + r) return false;
                return true;
            }
            bool Try((double x, double y) p, double r, bool big, double t)
            {
                if (p.x < 0 || p.y < 0 || p.x > c.width || p.y > c.height) return false;
                foreach (var (i, j) in big ? BIG : SMALL) if (Free(p.x + i * r, p.y + j * r, r)) { spots.Add(new Spot { x = p.x + i * r, y = p.y + j * r, r = r, t = t }); return true; }
                return false;
            }
            for (int pass = 0; pass < 2; pass++)
                foreach (var o in dials)
                {
                    if (o.big != (pass == 0)) continue;
                    double r = o.big ? size * 1.5 : size;
                    var at = c.Project(o.x, o.y, o.z);
                    if (o.row is Row w) { double feet = c.Project(o.x, w.y, w.z).y, head = c.Project(o.x, w.top, w.z).y; if (at.y + r > head - 1.5 && at.y - r < feet) at.y = head - 1.5 - r; }
                    if (!Try(at, r, o.big, o.t) && o.low is P l) Try(c.Project(l.x, l.y, l.z), r, o.big, o.t);
                }
            return spots;
        }
    }

    // Caméra orthographique du kit : plongée de 46°, cap de -11,5°. Glisser, pincer et molette ne font que regarder.
    // Traduite de js/view/camera.js. Les pixels sont ceux de la page : origine en haut à gauche.
    public sealed class CameraRig
    {
        const double PITCH = 46 * Math.PI / 180, YAW = -11.5 * Math.PI / 180;
        static readonly P R = new P(Math.Cos(YAW), 0, -Math.Sin(YAW)), F = new P(Math.Sin(YAW) * Math.Cos(PITCH), -Math.Sin(PITCH), Math.Cos(YAW) * Math.Cos(PITCH));
        static readonly P U = new P(Math.Sin(YAW) * Math.Sin(PITCH), Math.Cos(PITCH), Math.Cos(YAW) * Math.Sin(PITCH)), G = new P(Math.Sin(YAW), 0, Math.Cos(YAW));
        sealed class Goal { public double x, z, h; }

        public double x, z, h = 17, width = 1, height = 1;
        public Bounds2 bounds = new Bounds2 { x0 = -20, x1 = 20, z0 = -34, z1 = 12 };
        public bool moved;
        Goal goal;
        double far;

        public CameraRig() => Home();
        public bool Gliding => goal != null;
        public void Hold() => goal = null;
        public void Resize(double w, double hh) { bool first = width == 1; width = w; height = hh; if (first) Home(); Limit(); }
        public bool Portrait => width < height;
        public double south = double.NegativeInfinity;   // le paysage de Nature.cs s'arrête là ; le web n'en a pas
        // L'ouverture montre tout ce qui est ouvert au départ (`first`), quel que soit l'écran.
        public Reach first;
        (double x, double z, double h) Base => first == null ? Portrait ? (-4.6, -4.6, 20.5) : (-2, -3.5, 16.5)
            : Portrait ? Fit(first, new Area(8, width - 8, 70, height - 150), 20.5) : Fit(first, new Area(12, width - 12, 16, height - 84), 16.5);
        public void Home() { far = 0; var b = Base; x = b.x; z = b.z; h = b.h; goal = null; moved = false; }
        public void GoHome() { far = 0; var b = Base; Go(b.x, b.z, b.h); moved = false; }
        double HalfX => h * width / height;
        public Look View => new Look { right = R, up = U, forward = F, pitch = PITCH, halfX = HalfX, halfY = h, center = new P(x, 0, z) };
        void Limit()
        {
            var b = bounds;
            h = Js.Clamp(h, 6.5, Math.Max(Math.Max(35, Math.Min(46, (b.z1 - b.z0) * .55)), far));
            x = Js.Clamp(x, b.x0, b.x1);
            z = Js.Clamp(z, Math.Min(b.z1, Math.Max(b.z0, south + h / Math.Sin(PITCH) + HalfX * Math.Abs(R.z))), b.z1);
        }
        // Déplace de façon que le point sous le doigt y reste.
        public void Pan(double dx, double dy)
        {
            double k = 2 * h / height, a = -dx * k, b = dy * k / Math.Sin(PITCH);
            x += R.x * a + G.x * b;
            z += R.z * a + G.z * b;
            goal = null; moved = true;
            Limit();
        }
        public void Zoom(double factor, double px, double py)
        {
            if (h < 35) far = 0;
            var before = Ground(px, py);
            h *= factor;
            Limit();
            var after = Ground(px, py);
            x += before.x - after.x; z += before.z - after.z;
            goal = null; moved = true;
            Limit();
        }
        P Ray(double px, double py)
        {
            double a = (px / width * 2 - 1) * HalfX, b = (1 - py / height * 2) * h;
            return new P(x + R.x * a + U.x * b, U.y * b, z + R.z * a + U.z * b);
        }
        public (double x, double z) Ground(double px, double py) { P o = Ray(px, py); double t = -o.y / F.y; return (o.x + F.x * t, o.z + F.z * t); }
        public (double x, double y) Project(double wx, double wy, double wz)
        {
            double dx = wx - x, dz = wz - z;
            return (((dx * R.x + dz * R.z) / HalfX * .5 + .5) * width, (.5 - (dx * U.x + wy * U.y + dz * U.z) / h * .5) * height);
        }
        // Une voiture touche-t-elle l'écran ? Ses quatre coins et son toit.
        public bool Shows(P at, P nose, double half)
        {
            foreach (double a in new[] { -half, half }) foreach (double b in new[] { -.75, .75 }) foreach (double y in new[] { 0, 1.35 })
            {
                var q = Project(at.x + nose.x * a + nose.z * b, y, at.z + nose.z * a - nose.x * b);
                if (q.x >= 0 && q.x <= width && q.y >= 0 && q.y <= height) return true;
            }
            return false;
        }
        // Amène un point du sol à une hauteur d'écran donnée (0 en haut, 1 en bas).
        public void Frame(double wx, double wz, double hh, double at = .5, double side = 0)
        {
            double H = hh == 0 ? h : hh, k = (at - .5) * 2 * H / Math.Sin(PITCH), a = -side * 2 * H * width / height;
            Go(wx + G.x * k + R.x * a, wz + G.z * k + R.z * a, H);
        }
        // Ce qu'un objet occupe à l'écran, hauteur comprise : l'étendue de ses points sur les deux axes de la vue.
        public static Reach Extent(IEnumerable<P> points)
        {
            var r = new Reach();
            foreach (var p in points) { double a = p.x * R.x + p.z * R.z, b = p.x * U.x + p.y * U.y + p.z * U.z; r.a0 = Math.Min(r.a0, a); r.a1 = Math.Max(r.a1, a); r.b0 = Math.Min(r.b0, b); r.b1 = Math.Max(r.b1, b); }
            return r;
        }
        public Area Box(Reach r)
        {
            double k = height / 2 / h, a = x * R.x + z * R.z, b = x * U.x + z * U.z;
            return new Area(width / 2 + (r.a0 - a) * k, width / 2 + (r.a1 - a) * k, height / 2 - (r.b1 - b) * k, height / 2 - (r.b0 - b) * k);
        }
        public bool Sees(Reach r, Area area) { var q = Box(r); return q.x0 >= area.x0 - .5 && q.x1 <= area.x1 + .5 && q.y0 >= area.y0 - .5 && q.y1 <= area.y1 + .5; }
        // La vue la plus proche, au plus à `hh`, où l'objet entier tient dans la zone libre de l'écran, en pixels.
        public (double x, double z, double h) Fit(Reach r, Area area, double hh)
        {
            double H = Math.Max(Math.Max(hh, (r.a1 - r.a0) * height / 2 / (area.x1 - area.x0)), (r.b1 - r.b0) * height / 2 / (area.y1 - area.y0)), k = 2 * H / height;
            double a = (r.a0 + r.a1) / 2 - ((area.x0 + area.x1) / 2 - width / 2) * k, g = ((r.b0 + r.b1) / 2 + ((area.y0 + area.y1) / 2 - height / 2) * k) / Math.Sin(PITCH);
            return (R.x * a + G.x * g, R.z * a + G.z * g, H);
        }
        // Montrer un objet entier peut demander plus de recul que le geste n'en permet : le Grand Sapin sur un petit écran.
        public void Show(Reach r, Area area, double hh) { var g = Fit(r, area, hh); Go(g.x, g.z, g.h); far = g.h; }
        public void Go(double gx, double gz, double gh) => goal = new Goal { x = gx, z = gz, h = gh == 0 ? h : gh };
        // Entrée d'un rayon dans une boîte posée au sol, ou l'infini.
        public double Hit(double px, double py, double x0, double x1, double y1, double z0, double z1)
        {
            P o = Ray(px, py);
            double a = double.NegativeInfinity, b = double.PositiveInfinity;
            void Slab(double lo, double hi, double from, double d) { double s = (lo - from) / d, e = (hi - from) / d; a = Math.Max(a, Math.Min(s, e)); b = Math.Min(b, Math.Max(s, e)); }
            Slab(x0, x1, o.x, F.x); Slab(0, y1, o.y, F.y); Slab(z0, z1, o.z, F.z);
            return a <= b ? a : double.PositiveInfinity;
        }
        public void Update(double dt, bool still)
        {
            if (goal == null) return;
            var g = goal;
            double k = still ? 1 : 1 - Math.Exp(-dt * 6);
            x += (g.x - x) * k; z += (g.z - z) * k; h += (g.h - h) * k;
            if (Math.Abs(g.x - x) + Math.Abs(g.z - z) + Math.Abs(g.h - h) < .02) goal = null;
            Limit();
        }
    }
}
