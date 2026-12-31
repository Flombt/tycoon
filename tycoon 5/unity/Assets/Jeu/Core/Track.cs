// Une seule courbe pour le tapis, les objets et les machines (« une seule source par vérité »). Équivalent de js/core/track.js.
using System;
using System.Collections.Generic;

namespace Orbitri
{
    public struct Spot { public double X, Z, Dx, Dz; }

    public sealed class Track
    {
        public readonly double[][] P;
        public readonly double[] L;
        public readonly double Length;

        public Track(double[][] points, double radius = 1.7)
        {
            var p = new List<double[]>();
            for (int i = 0; i < points.Length; i++)
            {
                var c = points[i];
                if (i == 0 || i == points.Length - 1) { p.Add(new[] { c[0], c[1] }); continue; }
                double[] u = Unit(points[i - 1], c), v = Unit(c, points[i + 1]);
                for (int k = 0; k <= 10; k++)       // quart de cercle entre les deux segments
                {
                    double t = k / 10.0 * Math.PI / 2, s = 1 - Math.Sin(t), e = 1 - Math.Cos(t);
                    p.Add(new[] { c[0] - u[0] * radius * s + v[0] * radius * e, c[1] - u[1] * radius * s + v[1] * radius * e });
                }
            }
            P = p.ToArray();
            L = new double[P.Length];
            for (int i = 1; i < P.Length; i++) L[i] = L[i - 1] + Js.Hypot(P[i][0] - P[i - 1][0], P[i][1] - P[i - 1][1]);
            Length = L[L.Length - 1];
        }

        // position et direction à la distance s
        public Spot At(double s)
        {
            s = Math.Max(0, Math.Min(Length, s));
            int a = 0, b = L.Length - 1;
            while (b - a > 1) { int m = (a + b) >> 1; if (L[m] <= s) a = m; else b = m; }
            double d = L[b] - L[a];
            if (d == 0) d = 1;
            double t = (s - L[a]) / d;
            Spot o;
            o.Dx = (P[b][0] - P[a][0]) / d; o.Dz = (P[b][1] - P[a][1]) / d;
            o.X = P[a][0] + o.Dx * d * t; o.Z = P[a][1] + o.Dz * d * t;
            return o;
        }

        public double Near(double x, double z)
        {
            double best = 1e9, at = 0;
            for (int i = 1; i < P.Length; i++)
            {
                double ax = P[i - 1][0], az = P[i - 1][1], ux = P[i][0] - ax, uz = P[i][1] - az, n = ux * ux + uz * uz;
                if (n == 0) n = 1;
                double t = Math.Max(0, Math.Min(1, ((x - ax) * ux + (z - az) * uz) / n));
                double d = Js.Hypot(ax + ux * t - x, az + uz * t - z);
                if (d < best) { best = d; at = L[i - 1] + t * Math.Sqrt(n); }
            }
            return at;
        }

        static double[] Unit(double[] a, double[] b)
        {
            double d = Js.Hypot(b[0] - a[0], b[1] - a[1]);
            return new[] { (b[0] - a[0]) / d, (b[1] - a[1]) / d };
        }
    }

    public struct LineSpot { public double S, U, X, Z, Yaw; }

    // Implantation : tout ce qui se place se déduit des deux tracés.
    public sealed class Plan
    {
        public readonly Site Site;
        public readonly Track In, Out;
        public readonly double Scan, Wreck;
        public readonly int[] Beat;
        public readonly double[] Bay, Pad, InEnd, OutEnd;
        public readonly LineSpot[] Line;

        public Plan(Site site)
        {
            Site = site;
            Track m = In = new Track(site.InPath), r = Out = new Track(site.OutPath);
            Scan = m.Near(site.Scan[0], site.Scan[1]);
            // Les quais tombent sur un même pas de tapis (à 3 cm près) : les objets de chaque barge s’intercalent sans trou perdu.
            double step = site.Belt.Speed / Site.HZ;
            Beat = Array.ConvertAll(site.Bays, x => (int)Js.Round((Scan - m.Near(x, site.InPath[0][1])) / step));
            Bay = Array.ConvertAll(Beat, n => Scan - n * step);
            Wreck = m.Near(site.WreckX, site.InPath[0][1]);
            Pad = Array.ConvertAll(site.Pads, x => r.Near(x, site.OutPath[0][1]));
            InEnd = Array.ConvertAll(site.InEnd, p => m.Near(p[0], p[1]));
            OutEnd = Array.ConvertAll(site.OutEnd, p => r.Near(p[0], p[1]));
            Line = Array.ConvertAll(site.Lines, l =>
            {
                double s = m.Near(l.At[0], l.At[1]), u = r.Near(l.At[0], l.At[1]);
                var d = m.At(s);
                return new LineSpot { S = s, U = u, X = l.At[0], Z = l.At[1], Yaw = Math.Atan2(d.Dx, d.Dz) };
            });
        }
    }
}
