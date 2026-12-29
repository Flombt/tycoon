using System;
using System.Collections.Generic;

namespace MobileTycoon.Park
{
    // Every walk follows this graph. A path is looked up with the land that was
    // open when the walk began, so a new district never moves a walker.
    public sealed class Network
    {
        readonly P3[] nodes;
        readonly List<(int to, float length, int zone)>[] links;
        readonly Dictionary<long, Line> paths = new Dictionary<long, Line>();
        readonly Dictionary<int, (int[] back, float[] cost)> trees = new Dictionary<int, (int[], float[])>();
        readonly Dictionary<int, int> edges = new Dictionary<int, int>();     // two ends -> edge of the site
        readonly int stalls;
        public int Count => nodes.Length;
        public P3 this[int node] => nodes[node];
        public int Stall(int index) => stalls + index;

        public Network(ParkSpec site)
        {
            int n = site.nodes.Length, k = site.parking.stalls.Length / 2;
            stalls = n;
            nodes = new P3[n + 2 * k];
            links = new List<(int, float, int)>[nodes.Length];
            for (int i = 0; i < links.Length; i++) links[i] = new List<(int, float, int)>();
            for (int i = 0; i < n; i++) nodes[i] = new P3(site.nodes[i].x, 0, site.nodes[i].z);
            for (int i = 0; i < site.edges.Length; i++) { var e = site.edges[i]; Link(e.a, e.b, e.zone); edges[Ends(e.a, e.b)] = i; }
            // One pavement runs along the stalls, on the side away from the road.
            P3 hub = nodes[site.parking.node];
            var pavement = new List<int> { site.parking.node };
            for (int i = 0; i < k; i++)
            {
                float x = site.parking.stalls[2 * i], z = site.parking.stalls[2 * i + 1];
                nodes[n + i] = new P3(x + 1.05f, 0, z + 1.2f);
                nodes[n + k + i] = new P3(x + 1.05f, 0, hub.z);
                Link(n + i, n + k + i, 0);
                pavement.Add(n + k + i);
            }
            pavement.Sort((a, b) => nodes[a].x != nodes[b].x ? nodes[a].x.CompareTo(nodes[b].x) : a.CompareTo(b));
            for (int i = 1; i < pavement.Count; i++) Link(pavement[i - 1], pavement[i], 0);
        }

        void Link(int a, int b, int zone)
        {
            float d = MathF.Max(.01f, (nodes[a] - nodes[b]).Length);
            links[a].Add((b, d, zone));
            links[b].Add((a, d, zone));
        }

        static int Ends(int a, int b) => Math.Min(a, b) << 12 | Math.Max(a, b);

        public Line Path(int from, int to, int zones)
        {
            long key = (uint)from | (long)to << 12 | (long)zones << 24;
            if (paths.TryGetValue(key, out var line)) return line;
            return paths[key] = Search(from, to, zones);
        }

        // Shortest ways from one node to all the others, kept: the same tree draws the ground and guides people.
        (int[] back, float[] cost) Tree(int from, int zones)
        {
            int key = from << 8 | zones;
            if (trees.TryGetValue(key, out var tree)) return tree;
            var cost = new float[nodes.Length];
            var back = new int[nodes.Length];
            var done = new bool[nodes.Length];
            Array.Fill(cost, float.PositiveInfinity);
            Array.Fill(back, -1);
            cost[from] = 0;
            for (; ; )
            {
                int at = -1;
                for (int i = 0; i < cost.Length; i++)
                    if (!done[i] && !float.IsPositiveInfinity(cost[i]) && (at < 0 || cost[i] < cost[at])) at = i;
                if (at < 0) return trees[key] = (back, cost);
                done[at] = true;
                foreach (var (next, length, zone) in links[at])
                {
                    if (zone >= zones || cost[at] + length >= cost[next]) continue;
                    cost[next] = cost[at] + length;
                    back[next] = at;
                }
            }
        }

        Line Search(int from, int to, int zones)
        {
            if (from == to) return new Line(new[] { nodes[from] });
            var back = Tree(from, zones).back;
            if (back[to] < 0) return null;
            var points = new List<P3>();
            for (int i = to; i != from; i = back[i]) points.Add(nodes[i]);
            points.Add(nodes[from]);
            points.Reverse();
            return new Line(points, 1.1f);
        }

        public float Cost(int from, int to, int zones) => Tree(from, zones).cost[to];

        // Edges of the site under one walk. The pavement of the car park is always there and has none.
        public IEnumerable<int> Edges(int from, int to, int zones)
        {
            var back = Tree(from, zones).back;
            if (from == to || back[to] < 0) yield break;
            for (int i = to; i != from; i = back[i]) if (edges.TryGetValue(Ends(i, back[i]), out int e)) yield return e;
        }
    }
}
