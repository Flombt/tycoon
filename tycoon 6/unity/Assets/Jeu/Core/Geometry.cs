// Port de js/core/geometry.js : la simulation et l'image lisent les MÊMES courbes (une seule source par vérité).
using System;
using System.Collections.Generic;

namespace Trone
{
    public struct Pt { public double x, z; public Pt(double x, double z) { this.x = x; this.z = z; } }
    public struct Pose { public double x, z, dx, dz; }

    // Ligne brisée à coins arrondis, parcourue à la distance.
    public sealed class Line
    {
        public readonly double[][] p;
        public readonly double[] d;
        public readonly double length;

        public Line(IReadOnlyList<double[]> points, double radius = 0)
        {
            var l = new List<double[]>();
            for (int i = 0; i < points.Count; i++)
            {
                double[] q = points[i], a = i > 0 ? points[i - 1] : null, b = i + 1 < points.Count ? points[i + 1] : null;
                if (radius == 0 || a == null || b == null) { l.Add(new[] { q[0], q[1] }); continue; }
                double la = Js.Hypot(a[0] - q[0], a[1] - q[1]), lb = Js.Hypot(b[0] - q[0], b[1] - q[1]);
                double r = Math.Min(radius, Math.Min(la / 2, lb / 2));
                double sx = q[0] + (a[0] - q[0]) / la * r, sz = q[1] + (a[1] - q[1]) / la * r, ex = q[0] + (b[0] - q[0]) / lb * r, ez = q[1] + (b[1] - q[1]) / lb * r;
                for (int k = 0; k <= 8; k++)
                {
                    double t = k / 8.0, u = 1 - t;
                    l.Add(new[] { u * u * sx + 2 * u * t * q[0] + t * t * ex, u * u * sz + 2 * u * t * q[1] + t * t * ez });
                }
            }
            p = l.ToArray(); d = new double[p.Length];
            for (int i = 1; i < p.Length; i++) d[i] = d[i - 1] + Js.Hypot(p[i][0] - p[i - 1][0], p[i][1] - p[i - 1][1]);
            length = d[d.Length - 1];
        }
        public Pose At(double q)
        {
            q = Math.Max(0, Math.Min(length, q));
            int lo = 0, hi = d.Length - 1;
            while (hi - lo > 1) { int m = (lo + hi) >> 1; if (d[m] <= q) lo = m; else hi = m; }
            double span = d[hi] - d[lo]; if (span == 0) span = 1;
            double t = (q - d[lo]) / span;
            return new Pose { x = p[lo][0] + (p[hi][0] - p[lo][0]) * t, z = p[lo][1] + (p[hi][1] - p[lo][1]) * t, dx = (p[hi][0] - p[lo][0]) / span, dz = (p[hi][1] - p[lo][1]) / span };
        }
        // Distance du point de la ligne le plus proche de (x, z).
        public double Near(double x, double z)
        {
            double best = 1e9, o = 0;
            for (int i = 1; i < p.Length; i++)
            {
                double ax = p[i - 1][0], az = p[i - 1][1], ux = p[i][0] - ax, uz = p[i][1] - az, l2 = ux * ux + uz * uz; if (l2 == 0) l2 = 1;
                double t = Math.Max(0, Math.Min(1, ((x - ax) * ux + (z - az) * uz) / l2)), e = Js.Hypot(ax + ux * t - x, az + uz * t - z);
                if (e < best - 1e-9) { best = e; o = d[i - 1] + Math.Sqrt(l2) * t; }
            }
            return o;
        }
    }

    public sealed class Joint { public double before, after, shift; }

    // f : sens du tapis, o : vers l'atelier.
    public sealed class Frame
    {
        public double x, z, fx, fz, ox, oz;
        public Pt World(double u, double w) => new Pt(x + fx * u + ox * w, z + fz * u + oz * w);
        public static Frame Of(Facility f)
        {
            switch (f.lane)
            {
                case "L": return new Frame { x = -Geo.X, z = f.at, fx = 0, fz = 1, ox = -1, oz = 0 };
                case "R": return new Frame { x = Geo.X, z = f.at, fx = 0, fz = -1, ox = 1, oz = 0 };
                case "T": return new Frame { x = f.at, z = 59, fx = 1, fz = 0, ox = 0, oz = 1 };
                default: return new Frame { x = f.at, z = 52.5, fx = -1, fz = 0, ox = 0, oz = -1 };
            }
        }
    }

    public struct Spot { public double x, y, z; }
    public sealed class Trajets { public Line road, enter, back, leave; }

    public static class Geo
    {
        const double R = 1.4, FIN = 9;
        public const double X = 3;
        // Une version du tapis par nombre de zones. Début et fin sont communs : une pièce garde sa version jusqu'au raccord.
        public static readonly Line[] Belts =
        {
            new Line(new[] { P(-X, 5), P(-X, 31), P(X, 31), P(X, FIN) }, R),
            new Line(new[] { P(-X, 5), P(-X, 52.5), P(X, 52.5), P(X, FIN) }, R),
            new Line(new[] { P(-X, 5), P(-X, 59), P(36, 59), P(36, 52.5), P(X, 52.5), P(X, FIN) }, R),
        };
        public static readonly Joint[] Joints = { Raccord(31, 0), Raccord(52.5, 1) };
        static double[] P(double x, double z) => new[] { x, z };
        static Joint Raccord(double z, int k) => new Joint { before = Belts[k].Near(-X, z - R), after = Belts[k].Near(X, z - R), shift = Belts[k + 1].length - Belts[k].length };

        // Rouleaux d'entrée (-u) et de sortie (+u).
        public const double SpurU = 3.6, SpurNear = 0.95, SpurFar = 8.1, SpurPitch = 1.12;
        public static readonly double[][] Grid = { P(-1.15, 2.5), P(1.15, 2.5), P(-1.15, 4.9), P(1.15, 4.9), P(-1.15, 7.3), P(1.15, 7.3) };

        public static Spot StockSpot(int k)      // rangées de l'entrepôt, puis un second étage
        {
            int i = k % 48;
            return new Spot { x = 4.2 + (i % 8) * 1.18, z = 6.9 - i / 8 * 1.2, y = k / 48 * 1.4 };
        }
    }

    // Cour des camions : tout le monde circule vers l'ouest, personne ne croise personne.
    public static class Yard
    {
        public static readonly double[] Bays = { 9, 5.6, 2.2, -1.2, -4.6, -8 };
        public const double Guest = -12.6, DockZ = -4.2, LaneIn = -8.3, LaneOut = -11.6, West = -16.5, Bend = 34, Radius = 24, Turn = 2.4;
        static readonly Dictionary<double, Trajets> cache = new Dictionary<double, Trajets>();

        public static Trajets Paths(double x)
        {
            lock (cache) return cache.TryGetValue(x, out var set) ? set : cache[x] = Tracer(x);
        }
        static Trajets Tracer(double x)
        {
            double[] P(double a, double b) => new[] { a, b };
            var arc = new List<double[]>();
            for (int k = 0; k <= 10; k++) { double a = k / 10.0 * Math.PI / 2 * 0.98; arc.Add(P(Bend + (Radius + 1.5) * Math.Cos(a), West - Radius - 1.5 + (Radius + 1.5) * Math.Sin(a))); }
            var road = new List<double[]> { P(Bend + Radius + 1.5, -78) }; road.AddRange(arc); road.Add(P(23, West));
            var leave = new List<double[]> { P(x, DockZ), P(x, LaneOut), P(-19, LaneOut), P(-19, West), P(-26, West) };
            for (int k = arc.Count - 1; k >= 0; k--) leave.Add(P(-arc[k][0], arc[k][1]));
            leave.Add(P(-(Bend + Radius + 1.5), -78));
            return new Trajets
            {
                road = new Line(road),
                enter = new Line(new[] { P(23, West), P(16.5, West), P(16.5, LaneIn), P(x, LaneIn), P(x, LaneIn - Turn) }, 2.4),
                back = new Line(new[] { P(x, LaneIn - Turn), P(x, DockZ) }),
                leave = new Line(leave, 2.4),
            };
        }
    }
}
