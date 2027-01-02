using System;
using System.Collections.Generic;

namespace MobileTycoon.Park
{
    // Walkers keep to the right and slide sideways to let each other through. This
    // only moves them across the path: progress, and so the economy, never depends on it.
    public sealed class Crowd
    {
        const float Reach = 1.45f, Ease = .02f, Room = 1.1f, Most = .8f;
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
                Spread(game, all, i);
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
                            push -= MathF.Sign(side) * (Reach - gap) * 2.2f;
                        }
                    }
                if (close) Close++;
                float goal = Math.Clamp(Rest(v) + push, -1.15f, 1.3f);
                v.Side += Math.Clamp(goal - v.Side, -.045f, .045f);
            }
        }

        // Shoulder room in every direction, for those on the move or joining a line. Eased in
        // and out: a guest who changes their mind never jumps.
        void Spread(ParkSession game, IReadOnlyList<Visitor> all, int i)
        {
            var v = all[i];
            P3 goal = game.BesideLine(v);
            if (v.phase == Phase.Walk || goal.Length > .001f || game.Outside(v))
            {
                P3 at = stances[i].At, away = default;
                int cx = (int)MathF.Floor(at.x / Reach), cz = (int)MathF.Floor(at.z / Reach);
                for (int x = cx - 1; x <= cx + 1; x++)
                    for (int z = cz - 1; z <= cz + 1; z++)
                    {
                        if (!cells.TryGetValue(x * 4096 + z, out var cell)) continue;
                        foreach (int k in cell)
                        {
                            if (k == i) continue;
                            P3 d = at - stances[k].At;
                            if (MathF.Abs(d.y) > 1) continue;
                            float gap = MathF.Sqrt(d.x * d.x + d.z * d.z);
                            if (gap >= Room) continue;
                            // Two people on one spot: an angle of their own, so they do not stay there.
                            if (gap < .02f) { float a = v.id * 2.4f; d = new P3(MathF.Cos(a), 0, MathF.Sin(a)); gap = 1; away += d * Room; continue; }
                            away += new P3(d.x, 0, d.z) * ((Room - gap) / gap);
                        }
                    }
                // What is already given stays given while the neighbour is there.
                away = away + (v.Drift - goal) * .9f;
                float far = away.Length;
                goal += away * (far > Most ? Most / far : 1);
            }
            P3 step = goal - v.Drift;
            float length = step.Length;
            v.Drift += step * MathF.Min(.12f, Ease / MathF.Max(length, 1e-4f));
        }

        static float Rest(Visitor v) => .3f + v.id * 7 % 5 * .2f;
    }
}
