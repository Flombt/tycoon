using System.Collections.Generic;
using UnityEngine;
using static Snowlift.StationLayout;

namespace Snowlift
{
    // Village walk only. These points are drawn from the actual parking footway,
    // return lane, front-of-snow paths and office forecourt in the baked scene.
    // Never use the raised camera target or the moving lift/skier as a walk goal.
    internal static class WelcomeGuideRoute
    {
        const int Spawn=0, Parking=1, Tickets=4, Lift=11, School=13, Office=17;
        static readonly Vector3[] Nodes =
        {
            Point(-.25f,FootwayZ,.12f),             // arrival on the public footway
            Point(-4.50f,FootwayZ,.12f),            // overlook the first parking rows
            Point(BoothX(GateIndex(0)),FootwayZ,.12f),
            Point(BoothX(GateIndex(0)),-3.85f,.12f),
            Point(BoothX(GateIndex(0)),-2.35f,.12f), // beside, not inside, the ticket queue
            Point(WestExitX,-3.85f,.12f),            // existing pedestrian return lane
            Point(WestExitX,2.24f,.12f),
            Point(-2.01f,2.24f,.12f),               // Visitors.ToLift: behind the booths
            Point(1.30f,4.00f,.12f),                // principal snow-front path
            Point(1.30f,6.70f,.12f),
            Point(3.20f,9.95f,.12f),
            Point(5.83f,10.40f,.13f),               // rendez-vous beside the lift queue
            Point(9.23f,4.34f,.12f),                // StationForecourt south entry
            Point(9.23f,6.75f,.12f),                // observe the school slope below its exit
            Point(9.65f,2.24f,.12f),                // existing eastern pedestrian return
            Point(9.65f,-.89f,.12f),
            Point(CrossingX,-.89f,.12f),            // OfficeBuilder detour
            Point(14.16f,-.65f,.12f),               // office entrance forecourt, out of door swing
        };
        static readonly int[,] Edges =
        {
            {0,1},{1,2},{2,3},{3,4},{3,5},{5,6},{6,7},{7,8},
            {8,9},{9,10},{10,11},{8,12},{12,13},{12,14},{14,15},{15,16},{16,17}
        };

        static int Node(GuideAction action) => action switch
        {
            GuideAction.Parking => Parking,
            GuideAction.Tickets => Tickets,
            GuideAction.Upgrade => School,
            GuideAction.Lift => Lift,
            GuideAction.Office or GuideAction.Finish => Office,
            _ => Spawn
        };

        internal static Vector3 Stop(GuideAction action) => Nodes[Node(action)];

        // The graph is a small bidirectional tree. BFS reconstructs its unique
        // safe route, including both endpoints, even when milestones are skipped.
        internal static Vector3[] Path(GuideAction from, GuideAction to)
        {
            int start=Node(from), end=Node(to);
            var previous=new int[Nodes.Length];
            for(int i=0;i<previous.Length;i++) previous[i]=-1;
            var queue=new Queue<int>();
            previous[start]=start;
            queue.Enqueue(start);
            while(queue.Count>0 && previous[end]<0)
            {
                int current=queue.Dequeue();
                for(int i=0;i<Edges.GetLength(0);i++)
                {
                    int a=Edges[i,0], b=Edges[i,1];
                    int next=a==current?b:b==current?a:-1;
                    if(next<0||previous[next]>=0) continue;
                    previous[next]=current;
                    queue.Enqueue(next);
                }
            }
            if(previous[end]<0) return new[]{Nodes[start]};
            var result=new List<Vector3>{Nodes[end]};
            for(int p=end;p!=start;)
            {
                p=previous[p];
                result.Add(Nodes[p]);
            }
            result.Reverse();
            return result.ToArray();
        }
    }
}
