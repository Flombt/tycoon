// Port de js/view/kit.js : les modèles sont calculés, jamais importés. Formes simples, bords doux, couleurs par sommet.
// Sans UnityEngine : Tests/Shapes.cs compare chaque sommet à celui du jeu web.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Trone
{
    // Trois lignes de quatre nombres : rotation, échelle, déplacement.
    public struct Mat
    {
        public double a, b, c, d, e, f, g, h, i, j, k, l;
        public static Mat At(double x, double y, double z, double ry = 0, double s = 1, double rx = 0, double rz = 0) => At(x, y, z, ry, s, rx, rz, s, s);
        public static Mat At(double x, double y, double z, double ry, double s, double rx, double rz, double sy, double sz)
        {
            double a = Math.Cos(ry), b = Math.Sin(ry), c = Math.Cos(rx), d = Math.Sin(rx), e = Math.Cos(rz), f = Math.Sin(rz);
            return new Mat { a = (a * e + b * d * f) * s, b = (b * d * e - a * f) * sy, c = b * c * sz, d = x, e = c * f * s, f = c * e * sy, g = -d * sz, h = y, i = (a * d * f - b * e) * s, j = (b * f + a * d * e) * sy, k = a * c * sz, l = z };
        }
        public static Mat operator *(in Mat A, in Mat B) => new Mat
        {
            a = A.a * B.a + A.b * B.e + A.c * B.i, b = A.a * B.b + A.b * B.f + A.c * B.j, c = A.a * B.c + A.b * B.g + A.c * B.k, d = A.a * B.d + A.b * B.h + A.c * B.l + A.d,
            e = A.e * B.a + A.f * B.e + A.g * B.i, f = A.e * B.b + A.f * B.f + A.g * B.j, g = A.e * B.c + A.f * B.g + A.g * B.k, h = A.e * B.d + A.f * B.h + A.g * B.l + A.h,
            i = A.i * B.a + A.j * B.e + A.k * B.i, j = A.i * B.b + A.j * B.f + A.k * B.j, k = A.i * B.c + A.j * B.g + A.k * B.k, l = A.i * B.d + A.j * B.h + A.k * B.l + A.l,
        };
    }

    public struct Rgb
    {
        public double r, g, b;
        public Rgb(double r, double g, double b) { this.r = r; this.g = g; this.b = b; }
        public static Rgb Hex(int c) => new Rgb((c >> 16 & 255) / 255.0, (c >> 8 & 255) / 255.0, (c & 255) / 255.0);
    }

    // Matière d'un sommet : le shader la lit dans la quatrième valeur de sa couleur.
    public static class MAT { public const int Matte = 0, Gloss = 1, Metal = 2, Glow = 3, Water = 4, Tint = 5, TintGloss = 6, TintMetal = 7, TintGlow = 8; }

    public sealed class Forme
    {
        // Quatre sommets par facette, dix nombres par sommet : position, normale, couleur, matière.
        public readonly List<float> v = new List<float>(4096);
        Mat M = Mat.At(0, 0, 0);
        readonly Stack<Mat> stack = new Stack<Mat>();

        public Forme At(double x, double y, double z, double ry = 0, double s = 1, double rx = 0, double rz = 0) { stack.Push(M); M = M * Mat.At(x, y, z, ry, s, rx, rz); return this; }
        public Forme End() { M = stack.Pop(); return this; }

        static double[] V(double x, double y, double z) => new[] { x, y, z };
        static double Or(double v, double w) => v == 0 ? w : v;
        void Put(double[] p, double[] n, Rgb c, int m)
        {
            double a = M.a * n[0] + M.b * n[1] + M.c * n[2], b = M.e * n[0] + M.f * n[1] + M.g * n[2], d = M.i * n[0] + M.j * n[1] + M.k * n[2], l = Or(Js.Hypot(a, b, d), 1);
            v.Add((float)(M.a * p[0] + M.b * p[1] + M.c * p[2] + M.d)); v.Add((float)(M.e * p[0] + M.f * p[1] + M.g * p[2] + M.h)); v.Add((float)(M.i * p[0] + M.j * p[1] + M.k * p[2] + M.l));
            v.Add((float)(a / l)); v.Add((float)(b / l)); v.Add((float)(d / l)); v.Add((float)c.r); v.Add((float)c.g); v.Add((float)c.b); v.Add(m);
        }
        void Quad(double[] a, double[] b, double[] c, double[] d, double[] na, double[] nb, double[] nc, double[] nd, Rgb col, int m) { Put(a, na, col, m); Put(b, nb, col, m); Put(c, nc, col, m); Put(d, nd, col, m); }

        static readonly int[][] Doux = { new[] { -1, -1 }, new[] { -1, 0 }, new[] { 1, 0 }, new[] { 1, 1 } }, Vif = { new[] { -1, 0 }, new[] { 1, 0 } };
        // Boîte posée sur y, bords arrondis de rayon r.
        public Forme Box(double x, double y, double z, double w, double h, double d, int couleur, int m = 0, double r = double.NaN)
        {
            var col = Rgb.Hex(couleur);
            if (double.IsNaN(r)) r = Math.Min(w, Math.Min(h, d)) * 0.16;
            double[] H = { w / 2, h / 2, d / 2 }, C = { x, y + h / 2, z };
            r = Math.Min(r, Math.Min(H[0] * 0.98, Math.Min(H[1] * 0.98, H[2] * 0.98)));
            var g = r > 0.012 ? Doux : Vif;
            for (int ax = 0; ax < 3; ax++) foreach (int s in new[] { -1, 1 })
            {
                int b = (ax + 1) % 3, c = (ax + 2) % 3; var P = new List<double[]>(); var N = new List<double[]>();
                foreach (var ie in g) foreach (var jq in g)
                {
                    var n = new double[3]; n[ax] = s; n[b] = ie[1]; n[c] = jq[1];
                    double l = Js.Hypot(n[0], n[1], n[2]); for (int q = 0; q < 3; q++) n[q] /= l;
                    var p = new double[3]; p[ax] = s * (H[ax] - r); p[b] = ie[0] * (H[b] - r); p[c] = jq[0] * (H[c] - r);
                    for (int q = 0; q < 3; q++) p[q] += n[q] * r + C[q];
                    if (g.Length == 2) { p[ax] = C[ax] + s * H[ax]; p[b] = C[b] + ie[0] * H[b]; p[c] = C[c] + jq[0] * H[c]; }
                    P.Add(p); N.Add(n);
                }
                int k = g.Length;
                for (int i = 0; i < k - 1; i++) for (int j = 0; j < k - 1; j++) { int a = i * k + j; Quad(P[a], P[a + 1], P[a + k + 1], P[a + k], N[a], N[a + 1], N[a + k + 1], N[a + k], col, m); }
            }
            return this;
        }

        // Suite de sections ovales [y, rx, rz, décalage z] reliées ; les cassures nettes restent nettes.
        public Forme Loft(double x, double z, double[][] sec, int couleur, int m = 0, int seg = 18, bool flat = false)
        {
            var col = Rgb.Hex(couleur);
            var rings = sec.Select(s => Enumerable.Range(0, seg + 1).Select(k => { double a = (double)k / seg * Math.PI * 2; return V(x + Math.Cos(a) * s[1], s[0], z + (s.Length > 3 ? s[3] : 0) + Math.Sin(a) * s[2]); }).ToArray()).ToArray();
            var slope = new double[sec.Length - 1][];
            for (int i = 0; i < slope.Length; i++) { double[] s = sec[i + 1], o = sec[i]; double dy = s[0] - o[0], dr = (s[1] + s[2] - o[1] - o[2]) / 2, l = Or(Js.Hypot(dy, dr), 1); slope[i] = new[] { dy / l, -dr / l }; }
            double[] Nor(int i, bool end)
            {
                int o = i + (end ? 1 : -1); double[] a = slope[i], b = o >= 0 && o < slope.Length ? slope[o] : null;
                if (flat || b == null || a[0] * b[0] + a[1] * b[1] < 0.55) return a;
                double l = Or(Js.Hypot(a[0] + b[0], a[1] + b[1]), 1); return new[] { (a[0] + b[0]) / l, (a[1] + b[1]) / l };
            }
            double[] F(int j, double[] n, double[] s) { double a = (double)j / seg * Math.PI * 2, ex = Math.Cos(a) * Or(s[2], 1e-3), ez = Math.Sin(a) * Or(s[1], 1e-3), l = Or(Js.Hypot(ex, ez), 1); return V(ex / l * n[0], n[1], ez / l * n[0]); }
            for (int i = 0; i < slope.Length; i++)
            {
                double[] n0 = Nor(i, false), n1 = Nor(i, true), s0 = sec[i], s1 = sec[i + 1];
                for (int k = 0; k < seg; k++) Quad(rings[i][k], rings[i][k + 1], rings[i + 1][k + 1], rings[i + 1][k], F(k, n0, s0), F(k + 1, n0, s0), F(k + 1, n1, s1), F(k, n1, s1), col, m);
            }
            return this;
        }
        public Forme Cyl(double x, double y, double z, double r0, double r1, double h, int col, int m = 0, int seg = 18, double cap = double.NaN)
        {
            if (double.IsNaN(cap)) cap = Math.Min(0.05, Math.Min(h * 0.3, r1 * 0.4));
            double b = Math.Max(0, r1 - cap);
            return Loft(x, z, new[] { V(y, r0, r0), V(y + h - cap, r1, r1), V(y + h, b, b), V(y + h, 0, 0) }, col, m, seg);
        }
        public Forme Cone(double x, double y, double z, double r, double h, int col, int m = 0, int seg = 14) => Loft(x, z, new[] { V(y, r * 0.2, r * 0.2), V(y, r, r), V(y + h, 0, 0) }, col, m, seg);
        public Forme Ball(double x, double y, double z, double rx, double ry, double rz, int col, int m = 0, int seg = 14)
        {
            int n = Math.Max(5, seg >> 1); var s = new double[n + 1][];
            for (int k = 0; k <= n; k++) { double a = -Math.PI / 2 + (double)k / n * Math.PI; s[k] = V(y + Math.Sin(a) * ry, Math.Cos(a) * rx, Math.Cos(a) * rz); }
            return Loft(x, z, s, col, m, seg);
        }
        // Anneau : tube de rayon t autour d'un ovale couché dans le plan xz.
        public Forme Ring(double x, double y, double z, double rx, double rz, double t, int couleur, int m = 0, int seg = 26, double ty = double.NaN)
        {
            var col = Rgb.Hex(couleur); if (double.IsNaN(ty)) ty = t;
            double[] P(double a, double b) => V(x + Math.Cos(a) * (rx + Math.Cos(b) * t), y + Math.Sin(b) * ty, z + Math.Sin(a) * (rz + Math.Cos(b) * t));
            double[] N(double a, double b) => V(Math.Cos(a) * Math.Cos(b), Math.Sin(b), Math.Sin(a) * Math.Cos(b));
            for (int i = 0; i < seg; i++) for (int j = 0; j < 8; j++)
            {
                double a = (double)i / seg * Math.PI * 2, c = (double)(i + 1) / seg * Math.PI * 2, b = j / 8.0 * Math.PI * 2, d = (j + 1) / 8.0 * Math.PI * 2;
                Quad(P(a, b), P(c, b), P(c, d), P(a, d), N(a, b), N(c, b), N(c, d), N(a, d), col, m);
            }
            return this;
        }
        public Forme Rod(double[] a, double[] b, double r, int col, int m = 0, int seg = 8)      // barre entre deux points
        {
            double x = b[0] - a[0], y = b[1] - a[1], z = b[2] - a[2], l = Js.Hypot(x, y, z), ry = Math.Atan2(x, z), rx = Math.Acos(y / l);
            return At(a[0], a[1], a[2], ry, 1, rx).Cyl(0, 0, 0, r, r, l, col, m, seg, 0.001).End();
        }
        public Forme Pipe(double[][] p, double r, int col, int m = 0) { for (int i = 1; i < p.Length; i++) { Rod(p[i - 1], p[i], r, col, m, 10); Ball(p[i][0], p[i][1], p[i][2], r, r, r, col, m, 10); } return this; }
        // Profil extrudé le long d'une ligne du sol : tapis, rails.
        public Forme Strip(Line line, double half, double y0, double y1, int couleur, int m = 0, double from = 0, double to = double.NaN, double off = 0)
        {
            var col = Rgb.Hex(couleur); if (double.IsNaN(to)) to = line.length;
            int n = (int)Math.Max(1, Math.Ceiling((to - from) / 0.9)); var D = new List<double>();
            for (int k = 0; k <= n; k++) D.Add(from + (to - from) * k / n);
            foreach (double d in line.d) if (d > from && d < to) D.Add(d);
            var P = D.Distinct().OrderBy(d => d).Select(d => { var q = line.At(d + 1e-4); return new[] { q.x - q.dz * (off - half), q.z + q.dx * (off - half), q.x - q.dz * (off + half), q.z + q.dx * (off + half), -q.dz, q.dx }; }).ToArray();
            double[] up = { 0, 1, 0 };
            for (int i = 1; i < P.Length; i++)
            {
                double[] a = P[i - 1], c = P[i], s0 = V(a[4], 0, a[5]), s1 = V(c[4], 0, c[5]), t0 = V(-a[4], 0, -a[5]), t1 = V(-c[4], 0, -c[5]);
                Quad(V(a[0], y1, a[1]), V(a[2], y1, a[3]), V(c[2], y1, c[3]), V(c[0], y1, c[1]), up, up, up, up, col, m);
                Quad(V(a[2], y0, a[3]), V(a[2], y1, a[3]), V(c[2], y1, c[3]), V(c[2], y0, c[3]), s0, s0, s1, s1, col, m);
                Quad(V(a[0], y0, a[1]), V(a[0], y1, a[1]), V(c[0], y1, c[1]), V(c[0], y0, c[1]), t0, t0, t1, t1, col, m);
            }
            return this;
        }
    }
}
