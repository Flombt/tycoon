using System;
using System.Collections.Generic;

namespace MobileTycoon.Park
{
    // Walkers keep to the right and slide sideways to let each other through. This
    // only moves them across the path: progress, and so the economy, never depends on it.
    public sealed class Crowd
    {
        const float Reach = 1.15f;
        readonly Dictionary<int, List<int>> cells = new Dictionary<int, List<int>>();
        readonly Stack<List<int>> spare = new Stack<List<int>>();
        ParkSession.Stance[] stances = new ParkSession.Stance[160];

        public int Close { get; private set; }
        public int Seen { get; private set; }
        static int Key(P3 p) => (int)MathF.Floor(p.x / Reach) * 4096 + (int)MathF.Floor(p.z / Reach);

        public void Step(ParkSession game)
        {
            var all = game.Visitors;
            foreach (var c in cells.Values) { c.Clear(); spare.Push(c); }
            cells.Clear();
            if (stances.Length < all.Count) stances = new ParkSession.Stance[all.Count * 2];
            for (int i = 0; i < all.Count; i++)
            {
                var v = all[i];
                if (!v.Placed) { v.Side = Rest(v); v.Placed = true; }
                stances[i] = game.Where(v);
                int key = Key(stances[i].At);
                if (!cells.TryGetValue(key, out var cell)) cells[key] = cell = spare.Count > 0 ? spare.Pop() : new List<int>(6);
                cell.Add(i);
            }
            for (int i = 0; i < all.Count; i++)
            {
                var v = all[i];
                if (v.phase != Phase.Walk && v.phase != Phase.Lot) continue;
                Seen++;
                P3 at = stances[i].At, h = stances[i].Facing;
                var right = new P3(h.z, 0, -h.x);
                float push = 0;
                bool close = false;
                int cx = (int)MathF.Floor(at.x / Reach), cz = (int)MathF.Floor(at.z / Reach);
                for (int x = cx - 1; x <= cx + 1; x++)
                    for (int z = cz - 1; z <= cz + 1; z++)
                    {
                        if (!cells.TryGetValue(x * 4096 + z, out var cell)) continue;
                        foreach (int k in cell)
                        {
                            if (k == i) continue;
                            P3 d = stances[k].At - at;
                            if (MathF.Abs(d.y) > 1) continue;
                            float gap = MathF.Sqrt(d.x * d.x + d.z * d.z);
                            if (gap < .34f && all[k].phase == Phase.Walk && k > i) close = true;
                            if (gap >= Reach) continue;
                            float side = d.x * right.x + d.z * right.z;
                            if (MathF.Abs(side) < .03f) side = (v.id < all[k].id ? 1 : -1) * .03f;
                            push -= MathF.Sign(side) * (Reach - gap) * 1.5f;
                        }
                    }
                if (close) Close++;
                float goal = Math.Clamp(Rest(v) + push * ParkSession.SideScale,
                    -1.15f * ParkSession.SideScale, 1.3f * ParkSession.SideScale);
                v.Side += Math.Clamp(goal - v.Side, -.035f * ParkSession.SideScale, .035f * ParkSession.SideScale);
            }
        }

        static float Rest(Visitor v) => (.3f + v.id * 7 % 5 * .2f) * ParkSession.SideScale;
    }
}
