using System.Collections.Generic;

namespace MobileTycoon.Park
{
    // The park grows with what is built. A path exists once someone has a reason to walk on it:
    // between the arrivals, the buildings that stand or are being built, and the first crossroads
    // of each land. The ground draws exactly these paths, and nobody strolls anywhere else.
    public sealed partial class ParkSession
    {
        bool[] walked;
        int[] firsts, pauses;
        List<(int stop, int rejoin, int edge, int zone)> strolls;
        public int Openings { get; private set; }        // changes each time the network does
        public bool Walked(int edge) => walked[edge];
        public bool Raised(int i) => state.facilities[i].level > 0 || Building(i);
        public int FirstNode(int zone) => firsts[zone];

        void Survey()
        {
            // A construction site already needs access. Its scenic walk opens only
            // once all the buildings of the district have actually opened.
            if (firsts == null && Site.strollEvery > 0) Changed += CheckStrolls;
            firsts ??= Firsts();
            walked = new bool[Site.edges.Length];
            var ends = new List<int> { Site.parking.node, Site.parking.shuttleNode };
            void End(int node) { if (node >= 0 && !ends.Contains(node)) ends.Add(node); }
            if (HasEvent) End(Site.parking.coachNode);
            for (int i = 0; i < Site.facilities.Length; i++)
                if (Raised(i)) { End(Site.facilities[i].door); End(Site.facilities[i].leave); }
            for (int k = 0; k < state.zones; k++) End(firsts[k]);
            void MarkPaths(int previous)
            {
                // Walks that began before a land was bought keep their own way: older networks stay open too.
                for (int zones = 1; zones <= state.zones; zones++)
                    for (int a = 0; a < ends.Count; a++)
                        for (int b = a < previous ? previous : 0; b < ends.Count; b++)
                            foreach (int e in network.Edges(ends[a], ends[b], zones)) walked[e] = true;
            }
            var idle = new List<int>();
            for (int known = 0; known != ends.Count;)
            {
                MarkPaths(known);
                known = ends.Count;
                idle.Clear();
                for (int i = 0; i < Site.nodes.Length; i++) if (Site.nodes[i].pause && Reached(i)) { idle.Add(i); End(i); }
            }
            // Keep the ordinary waiting places independent of end-of-visit detours.
            pauses = idle.ToArray();
            if (Site.strollEvery > 0)
            {
                int previous = ends.Count;
                strolls ??= new List<(int, int, int, int)>();
                strolls.Clear();
                for (int i = 0; i < Site.edges.Length; i++)
                {
                    var e = Site.edges[i];
                    int stop = Site.nodes[e.a].rejoinPlusOne == e.b + 1 ? e.a :
                               Site.nodes[e.b].rejoinPlusOne == e.a + 1 ? e.b : -1;
                    if (stop < 0 || !DistrictReady(e.zone)) continue;
                    int rejoin = Site.nodes[stop].rejoinPlusOne - 1;
                    End(stop);
                    End(rejoin);
                    strolls.Add((stop, rejoin, i, e.zone));
                }
                if (ends.Count > previous) MarkPaths(previous);
            }
            // A saved walk must stay on the ground even after the optional
            // stops have been removed. Keep only the route in progress and
            // its way home, without making new waiting places available.
            foreach (var v in state.visitors)
            {
                if (!v.leaving || v.phase != Phase.Walk && v.phase != Phase.Pause) continue;
                if (v.phase == Phase.Walk)
                    foreach (int i in network.Edges(v.from, v.to, v.epoch)) walked[i] = true;
                if (v.goal != Stroll) continue;
                int stop = v.phase == Phase.Walk ? v.to : v.from;
                if (Site.nodes[stop].rejoinPlusOne == 0)
                    foreach (int i in network.Edges(stop, ExitNode(v), v.epoch)) walked[i] = true;
            }
            Openings++;
        }

        void CheckStrolls(ParkEvent e)
        {
            if (e.Kind == ParkEventKind.Opened && e.Upgrade == Upgrade.Level &&
                state.facilities[e.Index].level == 1 && DistrictReady(Site.facilities[e.Index].zone)) Survey();
        }

        bool DistrictReady(int zone)
        {
            if (zone >= state.zones) return false;
            for (int i = 0; i < Site.facilities.Length; i++)
                if (Site.facilities[i].zone == zone && state.facilities[i].level == 0) return false;
            return true;
        }

        bool Reached(int node)
        {
            for (int e = 0; e < walked.Length; e++) if (walked[e] && (Site.edges[e].a == node || Site.edges[e].b == node)) return true;
            return false;
        }

        // Where a land begins: its closest crossroads, otherwise its closest node.
        int[] Firsts()
        {
            var land = new int[Site.nodes.Length];
            System.Array.Fill(land, int.MaxValue);
            foreach (var e in Site.edges) { land[e.a] = System.Math.Min(land[e.a], e.zone); land[e.b] = System.Math.Min(land[e.b], e.zone); }
            var found = new int[Site.zones.Length];
            for (int k = 0; k < found.Length; k++)
            {
                found[k] = -1;
                float best = float.PositiveInfinity;
                for (int i = 0; i < land.Length; i++)
                {
                    if (land[i] != k) continue;
                    float cost = network.Cost(Site.parking.node, i, k + 1) + (Site.nodes[i].pause ? 0 : 1000);
                    if (cost < best) { best = cost; found[k] = i; }
                }
            }
            return found;
        }

        // Tests: this visitor walks on paths that are on the ground.
        public bool OnPath(Visitor v)
        {
            if (v.phase != Phase.Walk) return true;
            foreach (int e in network.Edges(v.from, v.to, v.epoch)) if (!walked[e]) return false;
            return true;
        }
    }
}
