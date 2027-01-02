// Atelier de formes : tout le décor est assemblé à partir de quelques volumes simples.
// Sans dépendance à Unity : `Tests -- models` compare chaque maillage au web, octet par octet.
using System;
using System.Collections.Generic;

namespace ClesEnMain
{
    // Matières lues par le shader (Ville.shader).
    public static class M
    {
        public const int UNI = 0, VITRE = 1, MARQUE = 2, FEUILLE = 3, EAU = 4, T0 = 5, T1 = 6, T2 = 7, T3 = 8, SIGNE = 9, LAMPE = 10, HERBE = 11, BITUME = 12, DALLE = 13, DRAPEAU = 15;
    }

    // Une couleur du web, composantes de 0 à 255. Une chaîne « #abc » ou « #aabbcc » se convertit toute seule.
    public sealed class Rvb
    {
        public readonly double r, v, b;
        static readonly Dictionary<string, Rvb> memo = new Dictionary<string, Rvb>();
        public Rvb(double r, double v, double b) { this.r = r; this.v = v; this.b = b; }
        public static implicit operator Rvb(string c)
        {
            if (memo.TryGetValue(c, out var q)) return q;
            string h = c.Length == 4 ? "" + c[1] + c[1] + c[2] + c[2] + c[3] + c[3] : c.Substring(1);
            int n = Convert.ToInt32(h, 16);
            return memo[c] = new Rvb(n >> 16, n >> 8 & 255, n & 255);
        }
        public Rvb Nuance(double k) => new Rvb(N(r * k), N(v * k), N(b * k));
        static double N(double x) => Math.Max(0, Math.Min(255, Js.Round(x)));
        // Teinte d'instance, rangée comme dans le tampon du web : rouge en premier, alpha 254.
        public static uint Teinte(string c) { Rvb q = c; return 254u << 24 | (uint)q.b << 16 | (uint)q.v << 8 | (uint)q.r; }
    }

    public sealed class Forme
    {
        public readonly List<double> v = new List<double>(); public readonly List<int> i = new List<int>();
        public int n; public double graine = 7;
        double tx, ty, tz, c = 1, s, pivot; int os;

        public double alea() { graine = graine * 16807 % 2147483647; return graine / 2147483647; }
        // Tout ce qui est dessiné dans `f` est déplacé puis tourné autour de la verticale.
        public Forme a(double x, double y, double z, double r, Action f)
        {
            double g0 = tx, g1 = ty, g2 = tz, g3 = c, g4 = s;
            tx = g0 + x * g3 + z * g4; ty = g1 + y; tz = g2 + z * g3 - x * g4;
            double co = Math.Cos(r), si = Math.Sin(r); c = g3 * co - g4 * si; s = g4 * co + g3 * si;
            f(); tx = g0; ty = g1; tz = g2; c = g3; s = g4; return this;
        }
        public void membre(int o, double p, Action f) { os = o; pivot = p; f(); os = 0; pivot = 0; }
        int p(double x, double y, double z, double nx, double ny, double nz, Rvb q, int m = 0, double w = 0, double u = 0, double t = 0)
        {
            double k = c;
            v.Add(x * k + z * s + tx); v.Add(y + ty); v.Add(z * k - x * s + tz); v.Add(nx * k + nz * s); v.Add(ny); v.Add(nz * k - nx * s);
            v.Add(q.r); v.Add(q.v); v.Add(q.b); v.Add(m); v.Add(os); v.Add(Js.Round(pivot * 100)); v.Add(0); v.Add(w); v.Add(u); v.Add(t);
            return n++;
        }
        void Triangle(int x, int y, int z) { i.Add(x); i.Add(y); i.Add(z); }
        public void face(double[] a, double[] b, double[] c, double[] d, double[] nn, Rvb col, int m = 0, double w = 0, double[] uv = null)
        {
            var t = uv ?? Vide;
            int q = p(a[0], a[1], a[2], nn[0], nn[1], nn[2], col, m, w, t[0], t[1]); p(b[0], b[1], b[2], nn[0], nn[1], nn[2], col, m, w, t[2], t[3]);
            p(c[0], c[1], c[2], nn[0], nn[1], nn[2], col, m, w, t[4], t[5]); p(d[0], d[1], d[2], nn[0], nn[1], nn[2], col, m, w, t[6], t[7]);
            Triangle(q, q + 1, q + 2); Triangle(q, q + 2, q + 3);
        }
        static readonly double[] Vide = new double[8];
        public void tri(double[] a, double[] b, double[] c, double[] nn, Rvb col, int m = 0, double w = 0)
        {
            int q = p(a[0], a[1], a[2], nn[0], nn[1], nn[2], col, m, w); p(b[0], b[1], b[2], nn[0], nn[1], nn[2], col, m, w); p(c[0], c[1], c[2], nn[0], nn[1], nn[2], col, m, w);
            Triangle(q, q + 1, q + 2);
        }
        static double[] A(params double[] l) => l;
        // Boîte entre deux coins ; `b` : biseau du dessus.
        public Forme b(double x0, double y0, double z0, double x1, double y1, double z1, Rvb col, int m = 0, double b = 0)
        {
            double t = b != 0 ? y1 - b : y1;
            face(A(x0, y0, z1), A(x1, y0, z1), A(x1, t, z1), A(x0, t, z1), A(0, 0, 1), col, m); face(A(x0, y0, z0), A(x1, y0, z0), A(x1, t, z0), A(x0, t, z0), A(0, 0, -1), col, m);
            face(A(x1, y0, z0), A(x1, y0, z1), A(x1, t, z1), A(x1, t, z0), A(1, 0, 0), col, m); face(A(x0, y0, z0), A(x0, y0, z1), A(x0, t, z1), A(x0, t, z0), A(-1, 0, 0), col, m);
            if (b != 0) tronc(x0, t, z0, x1, y1, z1, b, b, col, m); else face(A(x0, y1, z0), A(x1, y1, z0), A(x1, y1, z1), A(x0, y1, z1), A(0, 1, 0), col, m);
            return this;
        }
        // Tronc de pyramide : toits à quatre pans, combles, socles.
        public Forme tronc(double x0, double y0, double z0, double x1, double y1, double z1, double dx, double dz, Rvb col, int m = 0, Rvb haut = null)
        {
            double h = y1 - y0, X0 = x0 + dx, X1 = x1 - dx, Z0 = z0 + dz, Z1 = z1 - dz, lz = Js.Hypot(h, dz), lx = Js.Hypot(h, dx); if (lz == 0) lz = 1; if (lx == 0) lx = 1;
            face(A(x0, y0, z1), A(x1, y0, z1), A(X1, y1, Z1), A(X0, y1, Z1), A(0, dz / lz, h / lz), col, m); face(A(x0, y0, z0), A(x1, y0, z0), A(X1, y1, Z0), A(X0, y1, Z0), A(0, dz / lz, -h / lz), col, m);
            face(A(x1, y0, z0), A(x1, y0, z1), A(X1, y1, Z1), A(X1, y1, Z0), A(h / lx, dx / lx, 0), col, m); face(A(x0, y0, z0), A(x0, y0, z1), A(X0, y1, Z1), A(X0, y1, Z0), A(-h / lx, dx / lx, 0), col, m);
            face(A(X0, y1, Z0), A(X1, y1, Z0), A(X1, y1, Z1), A(X0, y1, Z1), A(0, 1, 0), haut ?? col, m);
            return this;
        }
        // Un pan couvert par rangs, d'une arête à l'autre : deux nuances, comme des tuiles ou des ardoises.
        public void pan(double[] a, double[] b, double[] c, double[] d, double[] nn, Rvb col, int m = 0)
        {
            double k = Math.Max(3, Js.Round(Js.Hypot(d[0] - a[0], d[1] - a[1], d[2] - a[2]) / .62)); Rvb ombre = col.Nuance(.91);
            double[] v(double[] p, double[] q, double t) => A(p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t, p[2] + (q[2] - p[2]) * t);
            for (int i = 0; i < k; i++) face(v(a, d, i / k), v(b, c, i / k), v(b, c, (i + 1) / k), v(a, d, (i + 1) / k), nn, i % 2 != 0 ? ombre : col, m);
        }
        // Toit à quatre pans, couvert par rangs.
        public Forme combles(double x0, double y0, double z0, double x1, double y1, double z1, double dx, double dz, Rvb col, int m, Rvb haut = null)
        {
            double h = y1 - y0, X0 = x0 + dx, X1 = x1 - dx, Z0 = z0 + dz, Z1 = z1 - dz, lz = Js.Hypot(h, dz), lx = Js.Hypot(h, dx);
            pan(A(x0, y0, z1), A(x1, y0, z1), A(X1, y1, Z1), A(X0, y1, Z1), A(0, dz / lz, h / lz), col, m); pan(A(x0, y0, z0), A(x1, y0, z0), A(X1, y1, Z0), A(X0, y1, Z0), A(0, dz / lz, -h / lz), col, m);
            pan(A(x1, y0, z0), A(x1, y0, z1), A(X1, y1, Z1), A(X1, y1, Z0), A(h / lx, dx / lx, 0), col, m); pan(A(x0, y0, z0), A(x0, y0, z1), A(X0, y1, Z1), A(X0, y1, Z0), A(-h / lx, dx / lx, 0), col, m);
            face(A(X0, y1, Z0), A(X1, y1, Z0), A(X1, y1, Z1), A(X0, y1, Z1), A(0, 1, 0), haut ?? col.Nuance(.94), haut != null ? 0 : m);
            return this;
        }
        // Toit à deux pans. axe « x » : faîtage est-ouest (on voit un grand pan) ; « z » : pignon sur rue.
        public Forme toit(double x0, double y0, double z0, double x1, double h, double z1, char axe, double d, Rvb col, Rvb mur, int m = 0, int mm = 0)
        {
            const double e = .16;
            if (axe == 'x')
            {
                double zm = (z0 + z1) / 2, dz = (z1 - z0) / 2, l = Js.Hypot(dz, h), k = d * h / dz;
                foreach (double s in A(1, -1))
                {
                    double zb = zm + s * (dz + d); var n = A(0, dz / l, s * h / l);
                    pan(A(x0 - d, y0 - k + e, zb), A(x1 + d, y0 - k + e, zb), A(x1 + d, y0 + h + e, zm), A(x0 - d, y0 + h + e, zm), n, col, m);
                    face(A(x0 - d, y0 - k, zb), A(x1 + d, y0 - k, zb), A(x1 + d, y0 - k + e, zb), A(x0 - d, y0 - k + e, zb), A(0, 0, s), col.Nuance(.82), m);
                }
                foreach (var (x, s) in new[] { (x0, -1.0), (x1, 1.0) })
                {
                    tri(A(x, y0, z0), A(x, y0, z1), A(x, y0 + h, zm), A(s, 0, 0), mur, mm);
                    foreach (double q in A(1, -1)) face(A(x + s * d, y0 - k, zm + q * (dz + d)), A(x + s * d, y0 - k + e, zm + q * (dz + d)), A(x + s * d, y0 + h + e, zm), A(x + s * d, y0 + h, zm), A(s, 0, 0), col.Nuance(.82), m);
                }
            }
            else
            {
                double xm = (x0 + x1) / 2, dx = (x1 - x0) / 2, l = Js.Hypot(dx, h), k = d * h / dx;
                foreach (double s in A(1, -1))
                {
                    double xb = xm + s * (dx + d); var n = A(s * h / l, dx / l, 0);
                    pan(A(xb, y0 - k + e, z0 - d), A(xb, y0 - k + e, z1 + d), A(xm, y0 + h + e, z1 + d), A(xm, y0 + h + e, z0 - d), n, col, m);
                    face(A(xb, y0 - k, z1 + d), A(xb, y0 - k + e, z1 + d), A(xm, y0 + h + e, z1 + d), A(xm, y0 + h, z1 + d), A(0, 0, 1), "#f6efe0");
                }
                tri(A(x0, y0, z1), A(x1, y0, z1), A(xm, y0 + h, z1), A(0, 0, 1), mur, mm); tri(A(x0, y0, z0), A(x1, y0, z0), A(xm, y0 + h, z0), A(0, 0, -1), mur, mm);
            }
            return this;
        }
        public Forme cyl(double x, double y0, double z, double r0, double r1, double h, double nb, Rvb c, int m = 0, double w = 0)
        {
            double pente = (r0 - r1) / Js.Hypot(h, r0 - r1), k = h / Js.Hypot(h, r0 - r1); int o = n;
            for (double i = 0; i <= nb; i++) { double a = i / nb * Math.PI * 2, X = Math.Cos(a), Z = Math.Sin(a); p(x + X * r0, y0, z + Z * r0, X * k, pente, Z * k, c, m, w); p(x + X * r1, y0 + h, z + Z * r1, X * k, pente, Z * k, c, m, w); }
            for (int i = 0; i < nb; i++, o += 2) { Triangle(o, o + 1, o + 2); Triangle(o + 1, o + 3, o + 2); }
            if (r1 > .01) disque(x, y0 + h, z, r1, r1, nb, c, m, w);
            return this;
        }
        public Forme disque(double x, double y, double z, double rx, double rz, double nb, Rvb c, int m = 0, double w = 0)
        {
            int o = p(x, y, z, 0, 1, 0, c, m, w);
            for (int i = 0; i <= nb; i++) { double a = i / nb * Math.PI * 2; p(x + Math.Cos(a) * rx, y, z + Math.Sin(a) * rz, 0, 1, 0, c, m, w); if (i > 0) Triangle(o, o + i, o + i + 1); }
            return this;
        }
        public Forme boule(double x, double y, double z, double rx, double ry, double rz, Rvb c, int m = 0, double w = 0, int nb = 8, int l = 5)
        {
            int o = n;
            for (int j = 0; j <= l; j++)
            {
                double b = (double)j / l * Math.PI - Math.PI / 2, cy = Math.Sin(b), r = Math.Cos(b), k = 1 + (w != 0 ? cy * .13 : 0);
                var q = new Rvb(Math.Min(255, c.r * k), Math.Min(255, c.v * k), Math.Min(255, c.b * k));
                for (int i = 0; i <= nb; i++) { double a = (double)i / nb * Math.PI * 2, X = Math.Cos(a) * r, Z = Math.Sin(a) * r; p(x + X * rx, y + cy * ry, z + Z * rz, X, cy, Z, q, m, w); }
            }
            for (int j = 0; j < l; j++) for (int i = 0; i < nb; i++) { int a = o + j * (nb + 1) + i; Triangle(a, a + 1, a + nb + 1); Triangle(a + 1, a + nb + 2, a + nb + 1); }
            return this;
        }
        // Colline : une bosse qui rejoint le sol sans arête. Propre à la version Unity.
        public static double Bosse(double k, double h) => k < 1 ? h * (1 + Math.Cos(k * Math.PI)) / 2 : 0;
        public Forme colline(double x, double z, double rx, double rz, double h, Rvb c, int m)
        {
            const int A = 28, K = 8; int o = n;
            for (int j = 0; j <= K; j++) for (int i = 0; i <= A; i++)
            {
                double k = (double)j / K, a = (double)i / A * Math.PI * 2, X = Math.Cos(a), Z = Math.Sin(a), pente = h * Math.PI / 2 * Math.Sin(k * Math.PI);
                p(x + X * rx * k, Bosse(k, h) + .01, z + Z * rz * k, X * pente / rx, 1, Z * pente / rz, c, m);
            }
            for (int j = 0; j < K; j++) for (int i = 0; i < A; i++) { int a = o + j * (A + 1) + i; Triangle(a, a + 1, a + A + 1); Triangle(a + 1, a + A + 2, a + A + 1); }
            return this;
        }
        // Surface plate : rectangle, éventuellement arrondi.
        public Forme plat(double x0, double z0, double x1, double z1, double y, Rvb col, int m = 0, double r = 0)
        {
            if (r == 0) { face(A(x0, y, z0), A(x1, y, z0), A(x1, y, z1), A(x0, y, z1), A(0, 1, 0), col, m); return this; }
            var pts = new List<double[]>();
            foreach (var (cx, cz, a0) in new[] { (x1 - r, z1 - r, 0.0), (x0 + r, z1 - r, 1.0), (x0 + r, z0 + r, 2.0), (x1 - r, z0 + r, 3.0) })
                for (double i = 0; i <= 5; i++) { double a = (a0 + i / 5) * Math.PI / 2; pts.Add(A(cx + Math.Cos(a) * r, cz + Math.Sin(a) * r)); }
            return poly(pts, y, col, m);
        }
        public Forme poly(IList<double[]> pts, double y, Rvb c, int m = 0) { int o = n; foreach (var q in pts) p(q[0], y, q[1], 0, 1, 0, c, m); for (int k = 2; k < pts.Count; k++) Triangle(o, o + k - 1, o + k); return this; }
        // Panneau de texte, face au sud.
        public Forme signe(double x0, double y0, double x1, double y1, double z, double[] uv) { face(A(x0, y0, z), A(x1, y0, z), A(x1, y1, z), A(x0, y1, z), A(0, 0, 1), "#ffffff", M.SIGNE, 0, A(uv[0], uv[3], uv[2], uv[3], uv[2], uv[1], uv[0], uv[1])); return this; }

        // 32 octets par sommet : position, normale et trou, couleur et matière, os/pivot/vide/souplesse, coordonnées de panneau.
        public byte[] octets()
        {
            var o = new byte[n * 32];
            for (int k = 0; k < n; k++)
            {
                int q = k * 16, r = k * 32;
                for (int j = 0; j < 3; j++) Flottant(o, r + j * 4, v[q + j]);
                double l = Js.Hypot(v[q + 3], v[q + 4], v[q + 5]); if (l == 0) l = 1;
                for (int j = 0; j < 3; j++) o[r + 12 + j] = (byte)(sbyte)Js.Round(v[q + 3 + j] / l * 127);
                for (int j = 0; j < 4; j++) { o[r + 16 + j] = (byte)(int)v[q + 6 + j]; o[r + 20 + j] = (byte)(int)v[q + 10 + j]; }
                Flottant(o, r + 24, v[q + 14]); Flottant(o, r + 28, v[q + 15]);
            }
            return o;
        }
        static void Flottant(byte[] o, int k, double x) { int b = BitConverter.SingleToInt32Bits((float)x); o[k] = (byte)b; o[k + 1] = (byte)(b >> 8); o[k + 2] = (byte)(b >> 16); o[k + 3] = (byte)(b >> 24); }
        public double rayon() { double r = 0; for (int k = 0; k < v.Count; k += 16) r = Math.Max(r, Js.Hypot(v[k], v[k + 1], v[k + 2])); return r; }
    }
}
