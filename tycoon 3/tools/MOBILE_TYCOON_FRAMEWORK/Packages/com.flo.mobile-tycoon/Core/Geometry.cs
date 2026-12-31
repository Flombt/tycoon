using System;
using System.Collections.Generic;

namespace MobileTycoon.Park
{
    // Metres, x to the east, y up, z to the north. No engine type here: the same
    // file is compiled by Unity and by the balancing bench.
    [Serializable]
    public struct P3
    {
        public float x, y, z;
        public P3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static P3 operator +(P3 a, P3 b) => new P3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static P3 operator -(P3 a, P3 b) => new P3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static P3 operator *(P3 a, float k) => new P3(a.x * k, a.y * k, a.z * k);
        public float Length => MathF.Sqrt(x * x + y * y + z * z);
        public static P3 Lerp(P3 a, P3 b, float t) => a + (b - a) * t;
        public P3 Flat()
        {
            float l = MathF.Sqrt(x * x + z * z);
            return l > 1e-5f ? new P3(x / l, 0, z / l) : new P3(0, 0, 1);
        }
    }

    // Arc-length polyline. Corners are rounded on demand, as in RoadPath.
    public sealed class Line
    {
        readonly P3[] points;
        readonly float[] at;
        public float Length => at[at.Length - 1];
        public IReadOnlyList<P3> Points => points;

        public Line(IReadOnlyList<P3> source, float radius = 0)
        {
            var kept = new List<P3>();
            foreach (var p in source)
                if (kept.Count == 0 || (kept[kept.Count - 1] - p).Length > .01f) kept.Add(p);
            if (kept.Count == 0) kept.Add(default);
            if (kept.Count == 1) kept.Add(kept[0]);
            var smooth = new List<P3> { kept[0] };
            for (int i = 1; i < kept.Count - 1; i++)
            {
                P3 c = kept[i], u = kept[i - 1] - c, v = kept[i + 1] - c;
                float r = MathF.Min(radius, .45f * MathF.Min(u.Length, v.Length));
                if (r < .02f) { smooth.Add(c); continue; }
                P3 a = c + u * (r / u.Length), b = c + v * (r / v.Length);
                for (int k = 0; k <= 5; k++)
                {
                    float t = k / 5f;
                    smooth.Add(P3.Lerp(P3.Lerp(a, c, t), P3.Lerp(c, b, t), t));
                }
            }
            smooth.Add(kept[kept.Count - 1]);
            points = smooth.ToArray();
            at = new float[points.Length];
            for (int i = 1; i < points.Length; i++) at[i] = at[i - 1] + (points[i] - points[i - 1]).Length;
        }

        public static Line Of(float[] flat, P3 origin, P3? first = null, P3? last = null)
        {
            var list = new List<P3>();
            if (first.HasValue) list.Add(first.Value);
            for (int i = 0; flat != null && i + 2 < flat.Length; i += 3)
                list.Add(origin + new P3(flat[i], flat[i + 1], flat[i + 2]));
            if (last.HasValue) list.Add(last.Value);
            return new Line(list);
        }

        public P3 At(float d)
        {
            if (d <= 0) return points[0];
            if (d >= Length) return points[points.Length - 1];
            int i = Array.BinarySearch(at, d);
            if (i >= 0) return points[i];
            i = ~i;
            return P3.Lerp(points[i - 1], points[i], (d - at[i - 1]) / (at[i] - at[i - 1]));
        }

        public P3 Heading(float d) => (At(d + .3f) - At(d - .3f)).Flat();
        public float Rise(float d) => At(d + .3f).y - At(d - .3f).y;
    }
}
