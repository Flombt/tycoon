// Formes de base : pavés aux arêtes cassées, tournages, tubes, sphères. Tout le décor en vient.
// Équivalent de js/view/kit.js, sans dépendance à Unity : Tests -- maillages compare chaque sommet à celui du web.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Orbitri
{
    public struct V3
    {
        public double X, Y, Z;
        public V3(double x, double y, double z) { X = x; Y = y; Z = z; }
    }

    // Couleur en lumière linéaire, tirée d'un code #RRVVBB comme dans le web.
    public struct Col
    {
        static readonly Dictionary<string, Col> cache = new Dictionary<string, Col>();
        public double R, G, B;
        public Col(double r, double g, double b) { R = r; G = g; B = b; }
        public static implicit operator Col(string c)
        {
            if (cache.TryGetValue(c, out Col v)) return v;
            double At(int i) => Math.Pow(int.Parse(c.Substring(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0, 2.2);
            return cache[c] = new Col(At(1), At(3), At(5));
        }
    }

    // Matrice 3×4 rangée par lignes.
    public struct M
    {
        public double A, B, C, X, D, E, F, Y, G, H, I, Z;
        public static readonly M Id = new M { A = 1, E = 1, I = 1 };

        public static M Mul(in M a, in M b)
        {
            M o;
            o.A = a.A * b.A + a.B * b.D + a.C * b.G; o.B = a.A * b.B + a.B * b.E + a.C * b.H; o.C = a.A * b.C + a.B * b.F + a.C * b.I; o.X = a.A * b.X + a.B * b.Y + a.C * b.Z + a.X;
            o.D = a.D * b.A + a.E * b.D + a.F * b.G; o.E = a.D * b.B + a.E * b.E + a.F * b.H; o.F = a.D * b.C + a.E * b.F + a.F * b.I; o.Y = a.D * b.X + a.E * b.Y + a.F * b.Z + a.Y;
            o.G = a.G * b.A + a.H * b.D + a.I * b.G; o.H = a.G * b.B + a.H * b.E + a.I * b.H; o.I = a.G * b.C + a.H * b.F + a.I * b.I; o.Z = a.G * b.X + a.H * b.Y + a.I * b.Z + a.Z;
            return o;
        }
        // position, rotations y puis x puis z, échelle
        public static M Put(double x, double y, double z, double ry = 0, double s = 1, double rx = 0, double rz = 0) => Put(x, y, z, ry, new V3(s, s, s), rx, rz);
        public static M Put(double x, double y, double z, double ry, V3 s, double rx = 0, double rz = 0)
        {
            double cy = Math.Cos(ry), sy = Math.Sin(ry), cx = Math.Cos(rx), sx = Math.Sin(rx), cz = Math.Cos(rz), sz = Math.Sin(rz);
            M o;
            o.A = (cy * cz + sy * sx * sz) * s.X; o.B = (-cy * sz + sy * sx * cz) * s.Y; o.C = sy * cx * s.Z; o.X = x;
            o.D = cx * sz * s.X; o.E = cx * cz * s.Y; o.F = -sx * s.Z; o.Y = y;
            o.G = (-sy * cz + cy * sx * sz) * s.X; o.H = (sy * sz + cy * sx * cz) * s.Y; o.I = cy * cx * s.Z; o.Z = z;
            return o;
        }
        // pièce allongée le long de +y, tendue entre deux points
        public static M Span(V3 p, V3 q, double w = 1)
        {
            double dx = q.X - p.X, dy = q.Y - p.Y, dz = q.Z - p.Z, l = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (l == 0) l = 1e-6;
            double yx = dx / l, yy = dy / l, yz = dz / l, xx, xz;
            if (Math.Abs(yy) > .95) { xx = 1; xz = 0; }
            else { double n = Math.Sqrt(yz * yz + yx * yx); xx = yz / n; xz = -yx / n; }
            double zx = yy * xz, zy = yz * xx - yx * xz, zz = -yy * xx;
            return new M { A = xx * w, B = yx * l, C = zx * w, X = p.X, D = 0, E = yy * l, F = zy * w, Y = p.Y, G = xz * w, H = yz * l, I = zz * w, Z = p.Z };
        }
        public V3 At(double x, double y, double z) => new V3(A * x + B * y + C * z + X, D * x + E * y + F * z + Y, G * x + H * y + I * z + Z);
    }

    // Point d'un profil, d'un tuyau ou d'un contour ; un point de profil peut porter sa couleur.
    public sealed class Pt
    {
        public readonly double X, Y, Z;
        public readonly Col? C;
        public Pt(double x, double y, double z = 0, Col? c = null) { X = x; Y = y; Z = z; C = c; }
        public static implicit operator V3(Pt p) => new V3(p.X, p.Y, p.Z);
    }

    public sealed class Kit
    {
        // dix nombres par sommet : position, normale, couleur, matière
        public readonly List<float> V = new List<float>();
        public readonly List<int> I = new List<int>();
        public readonly double Alpha;
        public bool Flat;           // sans ombre portée
        M m = M.Id;
        readonly Stack<M> stack = new Stack<M>();

        public Kit(double alpha = 1) { Alpha = alpha; }
        public Kit In(double x, double y, double z, double ry = 0, double s = 1, double rx = 0, double rz = 0) { stack.Push(m); m = M.Mul(m, M.Put(x, y, z, ry, s, rx, rz)); return this; }
        public Kit In(double x, double y, double z, double ry, Pt s, double rx = 0, double rz = 0) { stack.Push(m); m = M.Mul(m, M.Put(x, y, z, ry, (V3)s, rx, rz)); return this; }
        public Kit Out() { m = stack.Pop(); return this; }
        public int N => V.Count / 10;
        void Tri(int a, int b, int c) { I.Add(a); I.Add(b); I.Add(c); }
        public void Quad(int q) { Tri(q, q + 1, q + 2); Tri(q, q + 2, q + 3); }

        public void Vert(double x, double y, double z, double a, double b, double c, Col col, double mat)
        {
            var p = m.At(x, y, z);
            double nx = m.A * a + m.B * b + m.C * c, ny = m.D * a + m.E * b + m.F * c, nz = m.G * a + m.H * b + m.I * c, l = Math.Sqrt(nx * nx + ny * ny + nz * nz);
            if (l == 0) l = 1;
            V.Add((float)p.X); V.Add((float)p.Y); V.Add((float)p.Z); V.Add((float)(nx / l)); V.Add((float)(ny / l)); V.Add((float)(nz / l));
            V.Add((float)col.R); V.Add((float)col.G); V.Add((float)col.B); V.Add((float)mat);
        }
        // x0, y0, z0, x1, y1, z1
        public double[] Box()
        {
            var b = new[] { 1e9, 1e9, 1e9, -1e9, -1e9, -1e9 };
            for (int i = 0; i < V.Count; i += 10) for (int k = 0; k < 3; k++) { b[k] = Math.Min(b[k], V[i + k]); b[k + 3] = Math.Max(b[k + 3], V[i + k]); }
            return b;
        }

        // pavé posé sur y, centré en x et z
        public Kit Cube(double x, double y, double z, double w, double h, double d, Col c, double mat = .12, double bevel = .06)
        {
            double b = Math.Min(Math.Min(bevel, w * .45), Math.Min(h * .45, d * .45)), cy = y + h / 2;
            var H = new[] { w / 2, h / 2, d / 2 };
            int o = N;
            if (b <= .001)
            {
                for (int a = 0; a < 3; a++)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        int u = (a + 1) % 3, v = (a + 2) % 3, q = N;
                        for (int k = 0; k < 4; k++)
                        {
                            var p = new double[3]; var n = new double[3];
                            n[a] = s; p[a] = s * H[a]; p[u] = (k == 1 || k == 2 ? 1 : -1) * H[u]; p[v] = (k > 1 ? 1 : -1) * H[v];
                            Vert(x + p[0], cy + p[1], z + p[2], n[0], n[1], n[2], c, mat);
                        }
                        Quad(q);
                    }
                return this;
            }
            int Id(int sx, int sy, int sz, int a) => o + ((sx > 0 ? 4 : 0) + (sy > 0 ? 2 : 0) + (sz > 0 ? 1 : 0)) * 3 + a;
            for (int sx = -1; sx <= 1; sx += 2) for (int sy = -1; sy <= 1; sy += 2) for (int sz = -1; sz <= 1; sz += 2)
                for (int a = 0; a < 3; a++)
                    Vert(x + sx * (H[0] - (a == 0 ? 0 : b)), cy + sy * (H[1] - (a == 1 ? 0 : b)), z + sz * (H[2] - (a == 2 ? 0 : b)), a == 0 ? sx : 0, a == 1 ? sy : 0, a == 2 ? sz : 0, c, mat);
            void Face(int a, int b2, int c2, int d2) { Tri(a, b2, c2); Tri(a, c2, d2); }
            for (int s = -1; s <= 1; s += 2)
            {
                Face(Id(s, -1, -1, 0), Id(s, 1, -1, 0), Id(s, 1, 1, 0), Id(s, -1, 1, 0));
                Face(Id(-1, s, -1, 1), Id(1, s, -1, 1), Id(1, s, 1, 1), Id(-1, s, 1, 1));
                Face(Id(-1, -1, s, 2), Id(1, -1, s, 2), Id(1, 1, s, 2), Id(-1, 1, s, 2));
                for (int t = -1; t <= 1; t += 2)
                {
                    Face(Id(-1, s, t, 1), Id(1, s, t, 1), Id(1, s, t, 2), Id(-1, s, t, 2));
                    Face(Id(s, -1, t, 0), Id(s, 1, t, 0), Id(s, 1, t, 2), Id(s, -1, t, 2));
                    Face(Id(s, t, -1, 0), Id(s, t, 1, 0), Id(s, t, 1, 1), Id(s, t, -1, 1));
                    for (int r = -1; r <= 1; r += 2) Tri(Id(s, t, r, 0), Id(s, t, r, 1), Id(s, t, r, 2));
                }
            }
            return this;
        }

        // tournage autour de y : profil [rayon, hauteur, couleur?]
        public Kit Lathe(double x, double y, double z, Pt[] profile, Col c, double mat = .15, int seg = 20, bool smooth = false)
        {
            int count = profile.Length - 1;
            var nor = new double[count][];
            for (int k = 0; k < count; k++)
            {
                double dr = profile[k + 1].X - profile[k].X, dy = profile[k + 1].Y - profile[k].Y, l = Math.Sqrt(dr * dr + dy * dy);
                if (l == 0) l = 1;
                nor[k] = new[] { dy / l, -dr / l };
            }
            double[] Avg(int i, int j) => i < 0 ? nor[j] : j >= count ? nor[i] : new[] { nor[i][0] + nor[j][0], nor[i][1] + nor[j][1] };
            for (int k = 0; k < count; k++)
            {
                Pt a = profile[k], b = profile[k + 1];
                int q = N;
                Col col = b.C ?? c;
                double[] na = smooth ? Avg(k - 1, k) : nor[k], nb = smooth ? Avg(k, k + 1) : nor[k];
                for (int s = 0; s <= seg; s++)
                {
                    double t = s / (double)seg * Math.PI * 2, cs = Math.Cos(t), sn = Math.Sin(t);
                    Vert(x + a.X * cs, y + a.Y, z + a.X * sn, na[0] * cs, na[1], na[0] * sn, col, mat);
                    Vert(x + b.X * cs, y + b.Y, z + b.X * sn, nb[0] * cs, nb[1], nb[0] * sn, col, mat);
                    if (s < seg) { int e = q + s * 2; Tri(e, e + 1, e + 3); Tri(e, e + 3, e + 2); }
                }
            }
            return this;
        }
        public Kit Cyl(double x, double y, double z, double r, double h, Col c, double mat = .15, int seg = 18, double r2 = -1)
        {
            if (r2 < 0) r2 = r;
            double b = Math.Min(.05, Math.Min(h * .3, Math.Max(r, r2) * .3));
            return Lathe(x, y, z, new[] { new Pt(0, 0), new Pt(Math.Max(0, r - b), 0), new Pt(r, b), new Pt(r2, h - b), new Pt(Math.Max(0, r2 - b), h), new Pt(0, h) }, c, mat, seg);
        }
        public Kit Ball(double x, double y, double z, double r, Col c, double mat = .3, int seg = 16, double from = -1, double sy = 1)
        {
            int n = Math.Max(5, (int)Js.Round(seg * .6));
            double a0 = Math.Asin(from);
            var p = new Pt[n + 1];
            for (int k = 0; k <= n; k++) { double a = a0 + (Math.PI / 2 - a0) * k / n; p[k] = new Pt(Math.Max(0, Math.Cos(a) * r), Math.Sin(a) * r * sy); }
            return Lathe(x, y, z, p, c, mat, seg, true);
        }
        public Kit Ring(double x, double y, double z, double R, double r, Col c, double mat = .2, int seg = 28, int n = 8, double arc = 1)
        {
            int q = N;
            for (int i = 0; i <= seg; i++) for (int j = 0; j <= n; j++)
            {
                double a = i / (double)seg * Math.PI * 2 * arc, b = j / (double)n * Math.PI * 2, cb = Math.Cos(b), sb = Math.Sin(b), ca = Math.Cos(a), sa = Math.Sin(a);
                Vert(x + (R + r * cb) * ca, y + r * sb, z + (R + r * cb) * sa, cb * ca, sb, cb * sa, c, mat);
                if (i < seg && j < n) { int e = q + i * (n + 1) + j; Tri(e, e + 1, e + n + 2); Tri(e, e + n + 2, e + n + 1); }
            }
            return this;
        }
        public Kit Rod(Pt p, Pt q, double r, Col c, double mat = .2, int seg = 8)
        {
            stack.Push(m);
            double dx = q.X - p.X, dy = q.Y - p.Y, dz = q.Z - p.Z, l = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            var s = M.Span(p, q);
            s.B /= l; s.E /= l; s.H /= l;
            m = M.Mul(m, s);
            Lathe(0, 0, 0, new[] { new Pt(0, 0), new Pt(r, 0), new Pt(r, l), new Pt(0, l) }, c, mat, seg);
            return Out();
        }
        public Kit Pipe(Pt[] pts, double r, Col c, double mat = .25)
        {
            for (int i = 1; i < pts.Length; i++)
            {
                Rod(pts[i - 1], pts[i], r, c, mat, 10);
                if (i < pts.Length - 1) Ball(pts[i].X, pts[i].Y, pts[i].Z, r * 1.12, c, mat, 10);
            }
            return this;
        }
        // plaque à contour libre dans le plan xz, épaisseur h ; un point s'écrit (x, z)
        public Kit Slab(Pt[] points, double y, double h, Col c, double mat = .12)
        {
            int q = N, count = points.Length;
            foreach (var p in points) Vert(p.X, y + h, p.Y, 0, 1, 0, c, mat);
            for (int i = 1; i < count - 1; i++) Tri(q, q + i, q + i + 1);
            for (int i = 0; i < count; i++)
            {
                Pt p = points[i], n = points[(i + 1) % count];
                double dx = n.X - p.X, dz = n.Y - p.Y;
                int e = N;
                Vert(p.X, y, p.Y, dz, 0, -dx, c, mat); Vert(n.X, y, n.Y, dz, 0, -dx, c, mat); Vert(n.X, y + h, n.Y, dz, 0, -dx, c, mat); Vert(p.X, y + h, p.Y, dz, 0, -dx, c, mat);
                Quad(e);
            }
            return this;
        }
        // panneau solaire : cadre, cellules, face vers le haut
        public Kit Cells(double w, double d, int nx, int nz, string c = "#2A49B8", double y = 0)
        {
            Cube(0, y, 0, w, .07, d, "#E9EDF1", .3, .02);
            double a = w / nx, b = d / nz;
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) Cube((i + .5) * a - w / 2, y + .05, (j + .5) * b - d / 2, a * .88, .045, b * .88, c, .9, .01);
            return this;
        }
    }
}
