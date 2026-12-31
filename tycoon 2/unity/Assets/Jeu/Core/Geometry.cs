using System;
using System.Collections.Generic;

namespace Vallee
{
    // Lignes et parcours : js/core/geometry.js. Le paquet a les mêmes classes en `float`, avec d'autres arrondis :
    // elles ne donnent pas les mêmes trajets, d'où celles-ci, en `double`.
    public readonly struct P
    {
        public readonly double x, y, z;
        public P(double x, double y, double z) { this.x = x; this.y = y; this.z = z; }
    }

    // Une ligne brisée mesurée. Avec un rayon, les angles sont arrondis.
    public sealed class Line
    {
        public readonly P[] p;
        public readonly double[] d;
        public readonly double length;

        public Line(IReadOnlyList<P> points, double radius = 0)
        {
            var pts = new List<P>();
            int n = points.Count;
            for (int i = 0; i < n; i++)
            {
                P b = points[i];
                if (radius == 0 || i == 0 || i == n - 1) { pts.Add(b); continue; }
                P a = points[i - 1], c = points[i + 1];
                double la = Js.Hypot(b.x - a.x, b.z - a.z), lc = Js.Hypot(c.x - b.x, c.z - b.z);
                double cut = Math.Min(radius, Math.Min(la / 2, lc / 2));
                if (cut < .02) { pts.Add(b); continue; }
                P s = new P(b.x + (a.x - b.x) * cut / la, b.y, b.z + (a.z - b.z) * cut / la);
                P e = new P(b.x + (c.x - b.x) * cut / lc, b.y, b.z + (c.z - b.z) * cut / lc);
                int k = cut > 3 ? 14 : 6;
                for (int j = 0; j <= k; j++)
                {
                    double t = (double)j / k, u = 1 - t;
                    pts.Add(new P(u * u * s.x + 2 * u * t * b.x + t * t * e.x, b.y, u * u * s.z + 2 * u * t * b.z + t * t * e.z));
                }
            }
            var keep = new List<P> { pts[0] };
            var at = new List<double> { 0 };
            for (int i = 1; i < pts.Count; i++)
            {
                P a = keep[keep.Count - 1], b = pts[i];
                double l = Js.Hypot(b.x - a.x, b.y - a.y, b.z - a.z);
                if (l < 1e-4) continue;
                keep.Add(b);
                at.Add(at[at.Count - 1] + l);
            }
            p = keep.ToArray();
            d = at.ToArray();
            length = d[d.Length - 1];
        }
        int Seg(double v)
        {
            int lo = 0, hi = d.Length - 1;
            while (hi - lo > 1) { int m = lo + hi >> 1; if (d[m] <= v) lo = m; else hi = m; }
            return lo;
        }
        public P At(double v)
        {
            if (p.Length == 1 || v <= 0) return p[0];
            if (v >= length) return p[p.Length - 1];
            int i = Seg(v);
            P a = p[i], b = p[i + 1];
            double t = (v - d[i]) / (d[i + 1] - d[i]);
            return new P(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
        }
        public P Heading(double v)
        {
            if (p.Length == 1) return new P(0, 0, -1);
            P a = At(Math.Max(0, Math.Min(length, v) - .25)), b = At(Math.Min(length, Math.Max(0, v) + .25));
            double l = Js.Hypot(b.x - a.x, b.z - a.z);
            if (l == 0) l = 1;
            return new P((b.x - a.x) / l, (b.y - a.y) / l, (b.z - a.z) / l);
        }
    }

    // Un véhicule sur sa ligne : vitesse limite, départ, arrivée, accélération et freinage connus d'avance.
    public sealed class Course
    {
        public readonly Line line;
        public readonly double seconds;
        readonly double[] t;
        readonly double ds;

        public Course(Line line, Func<double, double> limit, double start, double end, double accel, double brake)
        {
            this.line = line;
            int n = Math.Max(2, (int)Math.Ceiling(line.length / .25) + 1);
            ds = line.length / (n - 1);
            var v = new double[n];
            for (int i = 0; i < n; i++) v[i] = limit(i * ds);
            v[0] = Math.Min(v[0], start == 0 ? .001 : start);
            v[n - 1] = Math.Min(v[n - 1], end == 0 ? .001 : end);
            for (int i = 1; i < n; i++) v[i] = Math.Min(v[i], Math.Sqrt(v[i - 1] * v[i - 1] + 2 * accel * ds));
            for (int i = n - 2; i >= 0; i--) v[i] = Math.Min(v[i], Math.Sqrt(v[i + 1] * v[i + 1] + 2 * brake * ds));
            t = new double[n];
            for (int i = 1; i < n; i++) t[i] = t[i - 1] + 2 * ds / Math.Max(.05, v[i] + v[i - 1]);
            seconds = t[n - 1];
        }
        public double At(double s)
        {
            if (s <= 0) return 0;
            if (s >= seconds) return line.length;
            int lo = 0, hi = t.Length - 1;
            while (hi - lo > 1) { int m = lo + hi >> 1; if (t[m] <= s) lo = m; else hi = m; }
            return (lo + (s - t[lo]) / (t[hi] - t[lo])) * ds;
        }
    }

    // Toute marche suit ce graphe. Un trajet se cherche avec les terrains ouverts à son départ :
    // un nouveau quartier ne déplace jamais quelqu'un en route.
    public sealed class Network
    {
        public sealed class Tree { public double[] cost; public int[] back; }
        public readonly P[] nodes;
        readonly List<(int to, double d, int zone)>[] links;
        readonly Dictionary<int, int> ends = new Dictionary<int, int>();
        readonly Dictionary<long, Line> paths = new Dictionary<long, Line>();
        readonly Dictionary<int, Tree> trees = new Dictionary<int, Tree>();

        public Network(Site site)
        {
            nodes = new P[site.nodes.Count];
            links = new List<(int, double, int)>[nodes.Length];
            for (int i = 0; i < nodes.Length; i++) { nodes[i] = new P(site.nodes[i].x, 0, site.nodes[i].z); links[i] = new List<(int, double, int)>(); }
            for (int i = 0; i < site.edges.Count; i++)
            {
                var e = site.edges[i];
                double d = Math.Max(.01, Js.Hypot(nodes[e.a].x - nodes[e.b].x, nodes[e.a].z - nodes[e.b].z));
                links[e.a].Add((e.b, d, e.zone));
                links[e.b].Add((e.a, d, e.zone));
                ends[Math.Min(e.a, e.b) * 4096 + Math.Max(e.a, e.b)] = i;
            }
        }
        public Tree TreeFrom(int from, int zones)
        {
            int key = from * 16 + zones;
            if (trees.TryGetValue(key, out var t)) return t;
            int n = nodes.Length;
            var cost = new double[n];
            var back = new int[n];
            var done = new bool[n];
            for (int i = 0; i < n; i++) { cost[i] = double.PositiveInfinity; back[i] = -1; }
            cost[from] = 0;
            for (; ; )
            {
                int at = -1;
                for (int i = 0; i < n; i++) if (!done[i] && cost[i] < double.PositiveInfinity && (at < 0 || cost[i] < cost[at])) at = i;
                if (at < 0) break;
                done[at] = true;
                foreach (var (to, d, zone) in links[at])
                    if (zone < zones && cost[at] + d < cost[to]) { cost[to] = cost[at] + d; back[to] = at; }
            }
            return trees[key] = new Tree { cost = cost, back = back };
        }
        public Line Path(int from, int to, int zones)
        {
            long key = ((long)from * 4096 + to) * 16 + zones;
            if (paths.TryGetValue(key, out var line)) return line;
            if (from == to) line = new Line(new[] { nodes[from] });
            else
            {
                var back = TreeFrom(from, zones).back;
                if (back[to] >= 0)
                {
                    var pts = new List<P>();
                    for (int i = to; i != from; i = back[i]) pts.Add(nodes[i]);
                    pts.Add(nodes[from]);
                    pts.Reverse();
                    line = new Line(pts, 1.1);
                }
            }
            return paths[key] = line;
        }
        public List<int> Edges(int from, int to, int zones)
        {
            var back = TreeFrom(from, zones).back;
            var r = new List<int>();
            if (from == to || back[to] < 0) return r;
            for (int i = to; i != from; i = back[i])
                if (ends.TryGetValue(Math.Min(i, back[i]) * 4096 + Math.Max(i, back[i]), out int e)) r.Add(e);
            return r;
        }
    }
}
