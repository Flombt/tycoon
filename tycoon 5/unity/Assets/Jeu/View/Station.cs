// Le sol et les tapis : une seule pièce, dont le contour se calcule et s'agrandit à l'achat.
// Équivalent de js/view/station.js, sans dépendance à Unity.
using System;
using System.Collections.Generic;

namespace Orbitri
{
    public sealed class Shape
    {
        public readonly List<double[]> Rects = new List<double[]>();   // x0, z0, x1, z1, arrondi
        public readonly List<double[]> Discs = new List<double[]>();   // x, z, rayon
    }

    public static class Station
    {
        public const double PadZ = -5.5, BayZ = -4.5;
        static readonly double[][] from = { null, new[] { -6.4, 15.6, 5.8, 23.6 }, new[] { 23.4, 16.8, 24, 28.4 }, new[] { 30, 46.4, 36.4, 47.4 } };
        const double STEP = .5, X0 = -27, Z0 = -10;
        const int NX = 134, NZ = 146;

        // grow : avancement 0..1 de chaque zone, bay et pad : dernier quai et dernier pas de tir (valeurs animées)
        public static Shape Outline(double[] grow, double bay, double pad)
        {
            var o = new Shape();
            o.Rects.Add(new[] { Math.Min(bay - 2.3, Site.Main.WreckX - 1.9), -4.3, pad + 3.2, 1, 1.3 });
            for (int z = 0; z < Site.Main.Floors.Length; z++)
            {
                double t = z > 0 ? grow[z] : 1;
                if (t <= 0) continue;
                var f = Site.Main.Floors[z]; var r = new double[5];
                for (int i = 0; i < 4; i++) r[i] = from[z] != null ? from[z][i] + (f[i] - from[z][i]) * t : f[i];
                r[4] = 1.7;
                o.Rects.Add(r);
            }
            foreach (double x in Site.Main.Pads)
            {
                double r = 2.05 * Math.Max(0, Math.Min(1, (pad - x) / 2.5 + 1));
                if (r > .4) o.Discs.Add(new[] { x, PadZ, r });
            }
            return o;
        }
        public static double Depth(Shape s, double x, double z)
        {
            double d = 1e3;
            const double k = 1.1;
            void Join(double e) { double h = Math.Max(k - Math.Abs(d - e), 0) / k; d = Math.Min(d, e) - h * h * k * .25; }
            foreach (var q in s.Rects)
            {
                double ax = Math.Abs(x - (q[0] + q[2]) / 2) - (q[2] - q[0]) / 2 + q[4], az = Math.Abs(z - (q[1] + q[3]) / 2) - (q[3] - q[1]) / 2 + q[4], mx = Math.Max(ax, 0), mz = Math.Max(az, 0);
                Join(Math.Sqrt(mx * mx + mz * mz) + Math.Min(Math.Max(ax, az), 0) - q[4]);
            }
            foreach (var q in s.Discs) Join(Math.Sqrt((x - q[0]) * (x - q[0]) + (z - q[1]) * (z - q[1])) - q[2]);
            return d;
        }

        public static Kit Floor(Shape shape)
        {
            var k = new Kit();
            var D = new double[(NX + 1) * (NZ + 1)];
            Col hull = "#D9D4CA", dark = "#3A4456", glow = "#FFFFFF";
            for (int j = 0; j <= NZ; j++) for (int i = 0; i <= NX; i++) D[j * (NX + 1) + i] = (float)Depth(shape, X0 + i * STEP, Z0 + j * STEP);
            Pt Out(Pt p)
            {
                const double e = .06;
                double x = Depth(shape, p.X + e, p.Y) - Depth(shape, p.X - e, p.Y), z = Depth(shape, p.X, p.Y + e) - Depth(shape, p.X, p.Y - e), l = Math.Sqrt(x * x + z * z);
                if (l == 0) l = 1;
                return new Pt(x / l, z / l);
            }
            void Side(Pt a, Pt b, Pt A, Pt B, double y0, double y1, double in0, double in1, double ny, Col c, double m)
            {
                int q = k.N;
                k.Vert(a.X - A.X * in0, y0, a.Y - A.Y * in0, A.X, ny, A.Y, c, m); k.Vert(b.X - B.X * in0, y0, b.Y - B.Y * in0, B.X, ny, B.Y, c, m);
                k.Vert(b.X - B.X * in1, y1, b.Y - B.Y * in1, B.X, ny, B.Y, c, m); k.Vert(a.X - A.X * in1, y1, a.Y - A.Y * in1, A.X, ny, A.Y, c, m);
                k.Quad(q);
            }
            var poly = new List<Pt>(); var cut = new List<Pt>(); var d = new double[4]; var at = new Pt[4];
            for (int j = 0; j < NZ; j++) for (int i = 0; i < NX; i++)
            {
                int o = j * (NX + 1) + i;
                d[0] = D[o]; d[1] = D[o + 1]; d[2] = D[o + NX + 2]; d[3] = D[o + NX + 1];
                if (d[0] > 0 && d[1] > 0 && d[2] > 0 && d[3] > 0) continue;
                double x = X0 + i * STEP, z = Z0 + j * STEP;
                at[0] = new Pt(x, z); at[1] = new Pt(x + STEP, z); at[2] = new Pt(x + STEP, z + STEP); at[3] = new Pt(x, z + STEP);
                poly.Clear(); cut.Clear();
                for (int e = 0; e < 4; e++)
                {
                    int f = (e + 1) % 4;
                    if (d[e] <= 0) poly.Add(new Pt(at[e].X, at[e].Y, -d[e]));
                    if (d[e] <= 0 != d[f] <= 0)
                    {
                        double t = d[e] / (d[e] - d[f]);
                        var p = new Pt(at[e].X + (at[f].X - at[e].X) * t, at[e].Y + (at[f].Y - at[e].Y) * t);
                        poly.Add(p); cut.Add(p);
                    }
                }
                int q = k.N;
                foreach (var p in poly) k.Vert(p.X, 0, p.Y, 0, 1, 0, new Col(Math.Min(3, p.Z), 0, 0), -1);
                for (int e = 1; e < poly.Count - 1; e++) { k.I.Add(q); k.I.Add(q + e); k.I.Add(q + e + 1); }
                for (int e = 0; e + 1 < cut.Count; e += 2)
                {
                    Pt a = cut[e], b = cut[e + 1];
                    if ((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y) < 1e-10) continue;
                    Pt A = Out(a), B = Out(b);
                    Side(a, b, A, B, 0, -.5, 0, 0, 0, hull, .3); Side(a, b, A, B, -.5, -.62, .02, .02, 0, glow, -3); Side(a, b, A, B, -.62, -1.5, 0, .5, -.5, dark, .2);
                }
            }
            return k;
        }

        // Tapis : dessus animé par le programme graphique, joues et piètement extrudés le long du tracé.
        public static Kit Belt(Track track, double s0, double s1, double dir, double speed)
        {
            var k = new Kit();
            int n = Math.Max(1, (int)Math.Ceiling((s1 - s0) / .3));
            Col hull = Models.C.Hull, dark = Models.C.Dark, orange = Models.C.Orange;
            var profile = new[] { new Pt(.5, .44, 0, dark), new Pt(.5, .54, 0, hull), new Pt(.62, .54, 0, hull), new Pt(.62, .3, 0, orange), new Pt(.62, .22, 0, dark), new Pt(.62, 0, 0, dark) };
            double sa = s0;
            var a = track.At(s0);
            void V(Spot r, double w, double y, double nx, double ny, double nz, Col c, double m) => k.Vert(r.X + r.Dz * w, y, r.Z - r.Dx * w, nx, ny, nz, c, m);
            for (int i = 1; i <= n; i++)
            {
                double sb = s0 + (s1 - s0) * i / n;
                var b = track.At(sb);
                int q = k.N;
                V(a, -.5, .42, 0, 1, 0, new Col(sa * dir, -.5, speed), -2); V(a, .5, .42, 0, 1, 0, new Col(sa * dir, .5, speed), -2);
                V(b, .5, .42, 0, 1, 0, new Col(sb * dir, .5, speed), -2); V(b, -.5, .42, 0, 1, 0, new Col(sb * dir, -.5, speed), -2);
                k.Quad(q);
                for (int w = -1; w <= 1; w += 2) for (int e = 0; e < profile.Length - 1; e++)
                {
                    Pt p = profile[e], t = profile[e + 1];
                    double ox = e == 0 ? -w : e == 1 ? 0 : w, oy = e == 1 ? 1 : 0;
                    Col c = t.C.Value;
                    q = k.N;
                    V(a, w * p.X, p.Y, a.Dz * ox, oy, -a.Dx * ox, c, .3); V(a, w * t.X, t.Y, a.Dz * ox, oy, -a.Dx * ox, c, .3);
                    V(b, w * t.X, t.Y, b.Dz * ox, oy, -b.Dx * ox, c, .3); V(b, w * p.X, p.Y, b.Dz * ox, oy, -b.Dx * ox, c, .3);
                    k.Quad(q);
                }
                a = b; sa = sb;
            }
            // rouleaux de bout
            for (int e = -1; e <= 1; e += 2)
            {
                var r = track.At(e < 0 ? s0 : s1);
                k.In(r.X + r.Dx * e * .08, 0, r.Z + r.Dz * e * .08, Math.Atan2(r.Dx, r.Dz)).Cube(0, 0, 0, 1.24, .54, .2, hull, .3, .05).Cube(0, .2, 0, 1.27, .1, .22, orange, .4, .02).Out();
            }
            return k;
        }
    }
}
