using System;
using System.Collections.Generic;
using UnityEngine;

namespace MobileTycoon.Park
{
    // The road as it is drawn: straight between both turns, then a quarter of a circle and away to the south. The
    // simulation keeps a straight road; lanes, cars, marks and trees all go through this one fold, so they always agree.
    public readonly struct ParkRoad
    {
        readonly float z, from, radius, angle;
        public ParkRoad(ParkingSpec p) { z = p.roadZ; from = p.bendFrom; radius = Mathf.Max(8, p.bendRadius); angle = Mathf.Clamp(p.bendAngle, 0, 90) * Mathf.Deg2Rad; }
        public bool Turns => from > 0;
        public float From => from;
        public Vector4 Vector => new Vector4(from, radius, angle, 0);

        // Where a point of the straight road is really drawn, and how much its heading turns.
        public Vector3 Fold(Vector3 at, out float yaw)
        {
            yaw = 0;
            float s = Mathf.Abs(at.x) - from, side = Mathf.Sign(at.x), across = at.z - z;
            if (!Turns) return at;
            // Whoever left a lay-by is back in its lane before the turn.
            if (Mathf.Abs(across) > 1.55f && s > -12) across = Mathf.Lerp(across, Mathf.Sign(across) * 1.55f, Mathf.SmoothStep(0, 1, (s + 12) / 10));
            if (s <= 0) return new Vector3(at.x, at.y, z + across);
            float a = Mathf.Min(s / radius, angle), rest = Mathf.Max(0, s - radius * angle), cos = Mathf.Cos(a), sin = Mathf.Sin(a);
            yaw = side * a * Mathf.Rad2Deg;
            return new Vector3(side * (from + radius * sin + rest * cos + across * sin), at.y, z - radius * (1 - cos) - rest * sin + across * cos);
        }

        // Metres to the middle of the road.
        public float Distance(float x, float y)
        {
            float u = Mathf.Abs(x) - from, v = z - y;
            if (!Turns || u <= 0) return Mathf.Abs(v);
            float d = Mathf.Sqrt(u * u + v * v), phi = Mathf.Atan2(u, radius - v);
            if (phi >= 0 && phi <= angle) d = Mathf.Min(d, Mathf.Abs(Mathf.Sqrt(u * u + (radius - v) * (radius - v)) - radius));
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle), eu = u - radius * sin, ev = v - radius * (1 - cos);
            return eu * cos + ev * sin > 0 ? Mathf.Min(d, Mathf.Abs(eu * sin - ev * cos)) : d;
        }
    }

    // One continuous ground. Every clearing, path, waiting line and tarmac is a distance field; the
    // fields are united first and the borders drawn afterwards, by one shader on one surface. Nothing is
    // laid over anything else: no seam at a crossroads, no flicker, no kerb cutting a path in two.
    // The park starts small and each shape grows out of the ground when what it serves is bought.
    public sealed class ParkGround : IDisposable
    {
        public enum Layer { Soil, Way, Line, Tarmac }

        public readonly struct Shape
        {
            public readonly Layer Layer;
            readonly bool area;
            readonly float ax, az, bx, bz, r;
            Shape(Layer layer, bool area, float ax, float az, float bx, float bz, float r) { Layer = layer; this.area = area; this.ax = ax; this.az = az; this.bx = bx; this.bz = bz; this.r = r; }
            public static Shape Path(Layer layer, Vector3 a, Vector3 b, float width) => new Shape(layer, false, a.x, a.z, b.x, b.z, width * .5f);
            public static Shape Area(Layer layer, float x0, float x1, float z0, float z1, float corner) =>
                new Shape(layer, true, (x0 + x1) * .5f, (z0 + z1) * .5f, (x1 - x0) * .5f, (z1 - z0) * .5f, corner);

            // Growth starts from the middle line, so even a wide clearing appears from nothing.
            public float Depth => area ? Mathf.Min(bx, bz) + .1f : r + .1f;
            public Rect Bounds => area ? Rect.MinMaxRect(ax - bx, az - bz, ax + bx, az + bz) :
                Rect.MinMaxRect(Mathf.Min(ax, bx) - r, Mathf.Min(az, bz) - r, Mathf.Max(ax, bx) + r, Mathf.Max(az, bz) + r);

            public float Distance(float x, float z)
            {
                if (area)
                {
                    float dx = Mathf.Abs(x - ax) - bx + r, dz = Mathf.Abs(z - az) - bz + r;
                    float ox = Mathf.Max(dx, 0), oz = Mathf.Max(dz, 0);
                    return Mathf.Sqrt(ox * ox + oz * oz) + Mathf.Min(Mathf.Max(dx, dz), 0) - r;
                }
                float ux = bx - ax, uz = bz - az, n = ux * ux + uz * uz;
                float t = n < 1e-6f ? 0 : Mathf.Clamp01(((x - ax) * ux + (z - az) * uz) / n);
                float px = x - ax - ux * t, pz = z - az - uz * t;
                return Mathf.Sqrt(px * px + pz * pz) - r;
            }
        }

        sealed class Growth { public Shape[] shapes; public float age; public RectInt cells; }

        const int Density = 4, Layers = 4;             // samples per metre
        const float Far = 9, Range = 2, Duration = 1.2f;
        readonly int wide, deep;
        readonly float west, south;
        readonly float[][] settled = new float[Layers][], live = new float[Layers][];
        float[] pass = new float[0];
        Color32[] block = new Color32[0];
        readonly Texture2D field;
        readonly List<Growth> growths = new List<Growth>();
        RectInt dirty;
        bool touched;
        public int Version { get; private set; }
        public Func<float, float, float> Wander;        // extra metres given to a clearing, place by place
        public bool Growing => growths.Count > 0;
        public Rect Opened { get; private set; }

        public ParkGround(Material material, float x0, float x1, float z0, float z1, float roadZ, float roadHalf, ParkRoad road = default)
        {
            west = x0; south = z0;
            wide = Mathf.CeilToInt((x1 - x0) * Density);
            deep = Mathf.CeilToInt((z1 - z0) * Density);
            for (int k = 0; k < Layers; k++) { settled[k] = new float[wide * deep]; live[k] = new float[wide * deep]; }
            field = new Texture2D(wide, deep, TextureFormat.RGBA32, false, true) { name = "Sol", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            material.SetTexture("_Field", field);
            material.SetVector("_Frame", new Vector4(west, south, Density / (float)wide, Density / (float)deep));
            material.SetVector("_Road", new Vector4(roadZ, roadHalf, 0, 0));
            material.SetVector("_Bend", road.Turns ? road.Vector : Vector4.zero);
            Dig(material, default, null);
            Clear();
        }

        public void Dispose() => UnityEngine.Object.Destroy(field);

        // Holes in the ground, for car parks below the street or on the water: their model brings walls and floor.
        public static void Dig(Material material, Vector3 origin, float[] pits)
        {
            for (int i = 0; i < 4; i++)
            {
                bool open = pits != null && 4 * i + 3 < pits.Length;
                float w = open ? pits[4 * i] : 1, e = open ? pits[4 * i + 1] : -1, s = open ? pits[4 * i + 2] : 1, n = open ? pits[4 * i + 3] : -1;
                material.SetVector("_Pit" + i, new Vector4(origin.x + (w + e) * .5f, origin.z + (s + n) * .5f, (e - w) * .5f, (n - s) * .5f));
            }
        }

        public void Clear()
        {
            growths.Clear();
            for (int k = 0; k < Layers; k++) Array.Fill(settled[k], Far);
            Opened = default;
            dirty = new RectInt(0, 0, wide, deep);
            touched = true;
        }

        public void Open(List<Shape> shapes, bool now)
        {
            if (shapes.Count == 0) return;
            var box = shapes[0].Bounds;
            foreach (var s in shapes)
            {
                var b = s.Bounds;
                box = Rect.MinMaxRect(Mathf.Min(box.xMin, b.xMin), Mathf.Min(box.yMin, b.yMin), Mathf.Max(box.xMax, b.xMax), Mathf.Max(box.yMax, b.yMax));
            }
            Opened = Opened.width > 0 ? Rect.MinMaxRect(Mathf.Min(box.xMin, Opened.xMin), Mathf.Min(box.yMin, Opened.yMin), Mathf.Max(box.xMax, Opened.xMax), Mathf.Max(box.yMax, Opened.yMax)) : box;
            var g = new Growth { shapes = shapes.ToArray(), cells = Cells(box) };
            if (now) { Stamp(settled, g.shapes, 1); Touch(g.cells); }
            else growths.Add(g);
        }

        RectInt Cells(Rect r)
        {
            const float margin = Range + 2;
            int x0 = Mathf.Clamp(Mathf.FloorToInt((r.xMin - margin - west) * Density), 0, wide), x1 = Mathf.Clamp(Mathf.CeilToInt((r.xMax + margin - west) * Density), 0, wide);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((r.yMin - margin - south) * Density), 0, deep), z1 = Mathf.Clamp(Mathf.CeilToInt((r.yMax + margin - south) * Density), 0, deep);
            return new RectInt(x0, z0, x1 - x0, z1 - z0);
        }

        void Touch(RectInt r)
        {
            if (!touched) { dirty = r; touched = true; return; }
            int x0 = Math.Min(dirty.xMin, r.xMin), z0 = Math.Min(dirty.yMin, r.yMin);
            dirty = new RectInt(x0, z0, Math.Max(dirty.xMax, r.xMax) - x0, Math.Max(dirty.yMax, r.yMax) - z0);
        }

        void Stamp(float[][] into, Shape[] shapes, float grown)
        {
            foreach (var s in shapes)
            {
                var f = into[(int)s.Layer];
                var c = Cells(s.Bounds);
                bool wander = Wander != null && s.Layer == Layer.Soil;
                float late = (1 - grown) * s.Depth;
                for (int z = c.yMin; z < c.yMax; z++)
                    for (int x = c.xMin, i = z * wide + x; x < c.xMax; x++, i++)
                    {
                        float d = s.Distance(west + (x + .5f) / Density, south + (z + .5f) / Density) + late;
                        if (wander && d < Range + 2) d -= grown * Wander(west + (x + .5f) / Density, south + (z + .5f) / Density);
                        if (d < f[i]) f[i] = d;
                    }
            }
        }

        public void Tick(float delta)
        {
            for (int k = growths.Count - 1; k >= 0; k--)
            {
                var g = growths[k];
                g.age += delta / Duration;
                if (g.age >= 1) { Stamp(settled, g.shapes, 1); growths.RemoveAt(k); }
                Touch(g.cells);
            }
            if (!touched || dirty.width <= 0 || dirty.height <= 0) { touched = false; return; }
            for (int k = 0; k < Layers; k++)
                for (int z = dirty.yMin; z < dirty.yMax; z++) Array.Copy(settled[k], z * wide + dirty.xMin, live[k], z * wide + dirty.xMin, dirty.width);
            foreach (var g in growths) { float t = 1 - g.age; Stamp(live, g.shapes, 1 - t * t * t); }
            Upload();
            touched = false;
            Version++;
        }

        // A short average keeps straight borders where they are and rounds every corner of the union.
        void Upload()
        {
            int w = dirty.width, h = dirty.height, n = w * h;
            if (block.Length != n) block = new Color32[n];
            if (pass.Length < n * 2) pass = new float[n * 2];
            for (int k = 0; k < Layers; k++)
            {
                int reach = k == (int)Layer.Soil ? 6 : 2;
                float share = 1f / (2 * reach + 1);
                var f = live[k];
                for (int z = 0; z < h; z++)
                {
                    int row = (z + dirty.yMin) * wide + dirty.xMin;
                    for (int x = 0; x < w; x++)
                    {
                        float sum = 0;
                        for (int j = -reach; j <= reach; j++) sum += f[row + Math.Clamp(x + j, 0, w - 1)];
                        pass[z * w + x] = sum * share;
                    }
                }
                for (int x = 0; x < w; x++)
                    for (int z = 0; z < h; z++)
                    {
                        float sum = 0;
                        for (int j = -reach; j <= reach; j++) sum += pass[Math.Clamp(z + j, 0, h - 1) * w + x];
                        byte b = (byte)Mathf.Clamp(Mathf.RoundToInt((sum * share / Range * .5f + .5f) * 255), 0, 255);
                        ref var c = ref block[z * w + x];
                        if (k == 0) c.r = b; else if (k == 1) c.g = b; else if (k == 2) c.b = b; else c.a = b;
                    }
            }
            field.SetPixels32(dirty.xMin, dirty.yMin, w, h, block);
            field.Apply(false);
        }

        // Metres to the border of a layer, negative inside. Read by trees, furniture and checks.
        public float At(Layer layer, float x, float z)
        {
            int cx = (int)((x - west) * Density), cz = (int)((z - south) * Density);
            return x < west || z < south || cx >= wide || cz >= deep ? Far : live[(int)layer][cz * wide + cx];
        }

        public float Paved(float x, float z) => Mathf.Min(At(Layer.Way, x, z), Mathf.Min(At(Layer.Line, x, z), At(Layer.Tarmac, x, z)));
    }
}
