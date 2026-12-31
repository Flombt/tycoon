// Tracés : port de js/core/geometry.js. Repère au sol (x, z), en mètres.
// Un tracé sert à la fois à la simulation et au dessin : une seule source par vérité.
using System;
using System.Collections.Generic;

namespace Usine
{
    public readonly struct P2
    {
        public readonly double x, z;
        public P2(double x, double z) { this.x = x; this.z = z; }
        public void Deconstruct(out double a, out double b) { a = x; b = z; }
    }

    public static class Js
    {
        // Math.hypot de JavaScriptCore, au bit près : racine de (petit × petit + grand²) où la première multiplication
        // n'est pas arrondie. Les longueurs de tracé en dépendent, donc toute la partie.
        public static double Hypot(double a, double b)
        {
            a = Math.Abs(a); b = Math.Abs(b);
            double low = Math.Min(a, b), c = Math.Max(a, b);
            c *= c;
            double p = low * low, k = 134217729 * low, hi = k - (k - low), lo = low - hi;      // découpage de Dekker : p + e = low² exactement
            double e = hi * hi - p + 2 * hi * lo + lo * lo;
            double s = p + c, z = s - p, t = p - (s - z) + (c - z);
            return Math.Sqrt(s + (t + e));
        }
        public static double Round(double v) => Math.Floor(v + .5);
        public static double Clamp(double v, double a, double b) => Math.Max(a, Math.Min(b, v));
    }

    public sealed class Line
    {
        public readonly P2[] p;
        public readonly double[] at;
        public readonly double length;

        public Line(params P2[] points) : this((IEnumerable<P2>)points) { }
        public Line(IEnumerable<P2> points)
        {
            var l = new List<P2>();
            foreach (var q in points)
                if (l.Count == 0 || Js.Hypot(l[l.Count - 1].x - q.x, l[l.Count - 1].z - q.z) > 1e-4) l.Add(q);
            if (l.Count == 1) l.Add(new P2(l[0].x + 1e-3, l[0].z));
            p = l.ToArray();
            at = new double[p.Length];
            for (int i = 1; i < p.Length; i++) at[i] = at[i - 1] + Js.Hypot(p[i].x - p[i - 1].x, p[i].z - p[i - 1].z);
            length = at[at.Length - 1];
        }

        // Virages arrondis : chaque angle devient un arc dont le rayon tient dans les deux segments voisins.
        public static Line Rounded(double radius, params P2[] points)
        {
            var src = new Line(points).p;
            var res = new List<P2> { src[0] };
            for (int i = 1; i < src.Length - 1; i++)
            {
                P2 a = src[i - 1], b = src[i], c = src[i + 1];
                double ux = b.x - a.x, uz = b.z - a.z, vx = c.x - b.x, vz = c.z - b.z;
                double lu = Js.Hypot(ux, uz), lv = Js.Hypot(vx, vz);
                double dot = Math.Max(-1, Math.Min(1, (ux * vx + uz * vz) / (lu * lv))), turn = Math.Acos(dot);
                if (turn < .02) { res.Add(b); continue; }
                double cut = Math.Min(Math.Min(radius * Math.Tan(turn / 2), lu * .5), lv * .5);
                double sx = b.x - ux / lu * cut, sz = b.z - uz / lu * cut, ex = b.x + vx / lv * cut, ez = b.z + vz / lv * cut;
                int n = Math.Max(3, (int)Math.Ceiling(turn / .2));
                for (int k = 0; k <= n; k++)
                {
                    double t = (double)k / n, q = 1 - t;            // Bézier quadratique : tangente aux deux segments
                    res.Add(new P2(q * q * sx + 2 * q * t * b.x + t * t * ex, q * q * sz + 2 * q * t * b.z + t * t * ez));
                }
            }
            res.Add(src[src.Length - 1]);
            return new Line(res);
        }

        public static Line Join(params Line[] lines)
        {
            var l = new List<P2>();
            foreach (var q in lines) l.AddRange(q.p);
            return new Line(l);
        }

        int Index(double d)
        {
            int lo = 0, hi = at.Length - 2;
            while (lo < hi) { int m = (lo + hi + 1) >> 1; if (at[m] <= d) lo = m; else hi = m - 1; }
            return lo;
        }

        public P2 Point(double d)
        {
            d = Math.Max(0, Math.Min(length, d));
            int i = Index(d);
            double t = (d - at[i]) / (at[i + 1] - at[i]);
            return new P2(p[i].x + (p[i + 1].x - p[i].x) * t, p[i].z + (p[i + 1].z - p[i].z) * t);
        }

        // Échantillonné des deux côtés du point : le véhicule tourne sans à-coup.
        public P2 Dir(double d, double reach = .55)
        {
            P2 a = Point(d - reach), b = Point(d + reach);
            double l = Js.Hypot(b.x - a.x, b.z - a.z);
            if (l == 0) l = 1;
            return new P2((b.x - a.x) / l, (b.z - a.z) / l);
        }

        public Line Slice(double from, double to)
        {
            var l = new List<P2> { Point(from) };
            for (int i = 0; i < p.Length; i++) if (at[i] > from + 1e-3 && at[i] < to - 1e-3) l.Add(p[i]);
            l.Add(Point(to));
            return new Line(l);
        }
    }
}
