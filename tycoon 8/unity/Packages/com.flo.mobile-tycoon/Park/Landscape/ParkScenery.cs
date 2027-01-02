using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MobileTycoon.Park
{
    // The landscape on screen: relief, ground tints, groves. It covers what is not built yet like the rest of the map,
    // then steps back around each purchase. Reads the plan, never changes it.
    public sealed class ParkScenery : IDisposable
    {
        sealed class Kind
        {
            public LandscapeModel model;
            public readonly List<int> plants = new List<int>();
            public Matrix4x4[] view;
        }

        public readonly LandscapePlan plan;
        public readonly LandscapeLand land;
        readonly Material material;
        readonly Texture2D palette, tint;
        readonly Mesh relief;
        readonly List<Kind> kinds = new List<Kind>();
        readonly Matrix4x4[] at;
        readonly float[] size;
        readonly bool[] stands;
        readonly List<int> near = new List<int>();     // the only ones a purchase can reach
        bool moving, first = true, stale;
        // Kept to repaint the ground once plants have left: no shade or ploughed soil outlives them.
        int wide, deep;
        float[] calmMeadow, wildHeath, bank, pond, lawn;
        public int Drawn { get; private set; }
        public int Standing { get; private set; }
        internal bool Moving => first || moving;

        public ParkScenery(ParkCatalog catalog, ParkSpec site, ParkRoad road)
        {
            var spec = JsonUtility.FromJson<LandscapeSpec>(catalog.landscape.text);
            land = new LandscapeLand(spec, site, road);
            plan = new LandscapePlan(land, catalog.scenics);
            palette = LandscapePalette.Paint(spec);
            material = new Material(catalog.scenery) { name = "Paysage" };
            material.SetTexture("_MainTex", palette);
            material.SetFloat("_Vary", spec.variation);
            material.enableInstancing = true;
            relief = Relief();
            int n = plan.plants.Count;
            at = new Matrix4x4[n];
            size = new float[n];
            stands = new bool[n];
            var table = new Kind[catalog.scenics.Length];
            for (int i = 0; i < n; i++)
            {
                var p = plan.plants[i];
                (table[p.model] ??= new Kind { model = catalog.scenics[p.model] }).plants.Add(i);
                if (land.FromPark(p.x, p.z) < 9 || land.Road(p.x, p.z) < 9) near.Add(i);
                else stands[i] = true;
            }
            foreach (var k in table) if (k != null) { k.view = new Matrix4x4[k.plants.Count]; kinds.Add(k); }
            tint = Tint();
        }

        public void Dispose()
        {
            foreach (UnityEngine.Object o in new UnityEngine.Object[] { material, palette, tint, relief }) UnityEngine.Object.Destroy(o);
        }

        // ------------------------------------------------------------ ground
        public Mesh Ground(Material m)
        {
            var s = land.spec.sol;
            var a = land.area;
            m.SetFloat("_HasLand", 1);
            m.SetTexture("_Land", tint);
            m.SetVector("_LandFrame", new Vector4(a.xMin, a.yMin, 1 / a.width, 1 / a.height));
            void Paint(string name, string hex, string otherwise) => m.SetColor(name, string.IsNullOrEmpty(hex) ? m.GetColor(otherwise) : ParkTools.Hex(hex));
            Paint("_Meadow", s.prairie, "_Forest");
            Paint("_Heath", s.lande, "_Rim");
            Paint("_Pool", s.nappe, "_Forest");
            Paint("_Pool2", s.nappe2, "_Pool");
            Paint("_Bank", s.rive, "_Rim");
            m.SetFloat("_Under", s.sousBois);
            return relief;
        }

        // One sample per metre: undergrowth, meadow, heath, distance to the ponds.
        Texture2D Tint()
        {
            var a = land.area;
            int w = Mathf.CeilToInt(a.width), h = Mathf.CeilToInt(a.height);
            wide = w; deep = h;
            var meadow = calmMeadow = new float[w * h];
            var heath = wildHeath = new float[w * h];
            bank = new float[w * h];
            pond = new float[w * h];
            lawn = new float[w * h];
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    float px = a.xMin + x + .5f, pz = a.yMin + z + .5f;
                    var s = land.Sector(px, pz);
                    float n = Dice.Noise(px / 17, pz / 17, land.spec.graine + 41) * .72f + Dice.Noise(px / 5.5f, pz / 5.5f, land.spec.graine + 42) * .28f;
                    // Sheets of meadow and heath with their own outline, wherever the lots will be.
                    meadow[z * w + x] = Mathf.Clamp01((n - 1 + s.prairie) * 5 + .5f) * Mathf.Min(1, s.prairie * 3);
                    n = Dice.Noise(px / 13, pz / 13, land.spec.graine + 43) * .7f + Dice.Noise(px / 4.5f, pz / 4.5f, land.spec.graine + 44) * .3f;
                    heath[z * w + x] = Mathf.Clamp01((n - 1 + s.lande) * 5 + .5f) * Mathf.Min(1, s.lande * 3);
                    // Lawns between the buildings keep one clean green: wild sheets start outside the park.
                    float stray = Dice.Noise(px / 8, pz / 8, land.spec.graine + 45) * 9;
                    float calm = lawn[z * w + x] = 1 - Mathf.Clamp01((land.FromLots(px, pz) - 1 - stray) / 5);
                    meadow[z * w + x] = Mathf.Max(meadow[z * w + x], calm);
                    heath[z * w + x] *= 1 - calm;
                }
            Blur(meadow, w, h, 2);
            for (int i = 0; i < meadow.Length; i++)
            {
                float px = a.xMin + i % w + .5f, pz = a.yMin + i / w + .5f;
                bank[i] = land.Patch(px, pz, out pond[i]);
                float wild = land.Patch(px, pz, out _, true);
                if (wild < 1) meadow[i] = Mathf.Max(meadow[i], Mathf.Clamp01(1 - wild));
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false, true) { name = "Teintes du paysage", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            Shade(t);
            return t;
        }

        // Undergrowth and tilled soil belong to the plants standing today.
        void Shade(Texture2D t)
        {
            var a = land.area;
            int w = wide, h = deep;
            var under = new float[w * h];
            var heath = (float[])wildHeath.Clone();
            for (int i = 0; i < stands.Length; i++)
            {
                if (!stands[i]) continue;
                var p = plan.plants[i];
                var m = plan.models[p.model];
                if (p.seam || m.layer != Layer3D.Arbre) continue;
                float r = m.spread * p.size + 1.1f;
                int x0 = Math.Max(0, (int)(p.x - a.xMin - r)), x1 = Math.Min(w - 1, (int)(p.x - a.xMin + r) + 1), z0 = Math.Max(0, (int)(p.z - a.yMin - r)), z1 = Math.Min(h - 1, (int)(p.z - a.yMin + r) + 1);
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = a.xMin + x + .5f - p.x, dz = a.yMin + z + .5f - p.z;
                        under[z * w + x] = Mathf.Max(under[z * w + x], Mathf.Clamp01(1.25f - Mathf.Sqrt(dx * dx + dz * dz) / r));
                    }
            }
            // A crop stands on its own tilled soil: the field reads as one piece from the widest view.
            for (int i = 0; i < stands.Length; i++)
            {
                var p = plan.plants[i];
                if (!stands[i] || p.group < 0 || !plan.groups[p.group].field) continue;
                float r = plan.models[p.model].spread * p.size + .2f;
                for (int z = Math.Max(0, (int)(p.z - a.yMin - r)); z <= Math.Min(h - 1, (int)(p.z - a.yMin + r)); z++)
                    for (int x = Math.Max(0, (int)(p.x - a.xMin - r)); x <= Math.Min(w - 1, (int)(p.x - a.xMin + r)); x++) { heath[z * w + x] = 1; under[z * w + x] = 0; }
            }
            // A last plant of an old field keeps no soil between the buildings.
            for (int i = 0; i < heath.Length; i++) heath[i] *= 1 - lawn[i];
            Blur(heath, w, h, 1); Blur(under, w, h, 1);
            var c = new Color32[w * h];
            byte B(float v) => (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(v));
            for (int i = 0; i < c.Length; i++)
                c[i] = new Color32(B(bank[i] < 1 ? pond[i] : under[i]), B(calmMeadow[i]), B(heath[i]), B(bank[i] / 8 + .5f));
            t.SetPixels32(c);
            t.Apply(false, false);
        }

        static void Blur(float[] f, int w, int h, int reach)
        {
            var g = new float[f.Length];
            for (int pass = 0; pass < 2; pass++)
            {
                for (int z = 0; z < h; z++)
                    for (int x = 0; x < w; x++)
                    {
                        float sum = 0;
                        for (int j = -reach; j <= reach; j++) sum += pass == 0 ? f[z * w + Math.Clamp(x + j, 0, w - 1)] : f[Math.Clamp(z + j, 0, h - 1) * w + x];
                        g[z * w + x] = sum / (2 * reach + 1);
                    }
                Array.Copy(g, f, f.Length);
            }
        }

        // Fine where the ground rises, a few large faces beyond what the camera can reach.
        Mesh Relief()
        {
            const float step = 3, y = -.012f;
            var a = land.area;
            int w = Mathf.CeilToInt(a.width / step) + 1, h = Mathf.CeilToInt(a.height / step) + 1;
            bool flat = land.spec.reliefs.Length == 0;
            if (flat) { w = 2; h = 2; }
            float sx = flat ? a.width : step, sz = flat ? a.height : step, x1 = a.xMin + (w - 1) * sx, z1 = a.yMin + (h - 1) * sz;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var f = new List<int>();
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    float px = a.xMin + x * sx, pz = a.yMin + z * sz;
                    v.Add(new Vector3(px, y + land.Height(px, pz), pz));
                    n.Add(land.Normal(px, pz));
                }
            for (int z = 0; z < h - 1; z++)
                for (int x = 0; x < w - 1; x++)
                {
                    int k = z * w + x;
                    f.AddRange(new[] { k, k + w, k + w + 1, k, k + w + 1, k + 1 });
                }
            void Slab(float l, float r, float s, float t)
            {
                int k = v.Count;
                v.Add(new Vector3(l, y, s)); v.Add(new Vector3(l, y, t)); v.Add(new Vector3(r, y, t)); v.Add(new Vector3(r, y, s));
                for (int i = 0; i < 4; i++) n.Add(Vector3.up);
                f.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
            const float far = 420;
            Slab(a.xMin - far, a.xMin, a.yMin - far, z1 + far);
            Slab(x1, x1 + far, a.yMin - far, z1 + far);
            Slab(a.xMin, x1, a.yMin - far, a.yMin);
            Slab(a.xMin, x1, z1, z1 + far);
            var mesh = new Mesh { name = "Relief", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTriangles(f, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // ------------------------------------------------------------ what stands today
        // Trees keep further away than bushes, and no tall plant hides a path that runs behind it.
        public bool Allowed(in Plant p, ParkGround ground, Func<float, float, bool> closed)
        {
            var m = plan.models[p.model];
            var d = land.spec.degagements;
            float soil = ground.At(ParkGround.Layer.Soil, p.x, p.z), reach = m.foot * p.size, tall = m.height * p.size;
            float room = m.layer switch { Layer3D.Arbre => d.arbre + m.spread * p.size * .35f, Layer3D.Rocher => d.rocher + reach * .75f, Layer3D.Buisson => d.buisson + reach * .8f, _ => d.sol + reach * .6f };
            if (p.seam && (soil > 3.6f || soil < room)) return false;
            if (soil < room || closed(p.x, p.z)) return false;
            if (ground.Paved(p.x, p.z) < reach + .3f) return false;
            // Seen from the south at 46 degrees, a height hides almost its own length behind it.
            for (float k = .7f; k < tall * .95f + (tall > 1 ? m.spread * p.size * .3f : 0); k += .7f) if (ground.Paved(p.x + .2f * k, p.z + k) < .3f) return false;
            return true;
        }

        public void Settle(ParkGround ground, bool changed, Func<float, float, bool> closed, float delta, bool now)
        {
            if (changed)
            {
                moving = true;
                foreach (int i in near)
                {
                    var p = plan.plants[i];
                    bool stood = stands[i];
                    stands[i] = Allowed(p, ground, closed);
                    stale |= stood != stands[i];
                    // Fade out at the edge. Once actual pavement reaches a foot, never
                    // draw it on the new path, even if a single long frame grew the ground.
                    if (!stands[i] && size[i] > 0 &&
                        ground.Paved(p.x, p.z) <= plan.models[p.model].foot * p.size + .03f)
                        size[i] = 0;
                }
            }
            if (!moving && !first) return;
            moving = false;
            Standing = 0;
            for (int i = 0; i < size.Length; i++)
            {
                float goal = stands[i] ? 1 : 0;
                if (stands[i]) Standing++;
                if (size[i] == goal && !first) continue;
                size[i] = now || first ? goal : Mathf.MoveTowards(size[i], goal, delta * 2.4f);
                if (size[i] != goal) moving = true;
                if (size[i] > 0) at[i] = plan.Place(plan.plants[i], size[i] * size[i] * (3 - 2 * size[i]));
            }
            first = false;
            if (!moving && stale) { stale = false; Shade(tint); }
        }

        public bool Shown(int i) => size[i] > 0;

#if UNITY_EDITOR || PARK_REVIEW
        // Check the same size predicate as Draw, independently of the animation target.
        internal int FirstOnPavement(ParkGround ground)
        {
            foreach (int i in near)
            {
                if (!Shown(i)) continue;
                var p = plan.plants[i];
                float growth = size[i] * size[i] * (3 - 2 * size[i]);
                if (ground.Paved(p.x, p.z) < plan.models[p.model].foot * p.size * growth) return i;
            }
            return -1;
        }
#endif
        public Matrix4x4 Pose(int i) => at[i];

        public void Draw(Vector3 eye, Vector3 side, Vector3 ahead, float halfWide, float halfDeep, float width)
        {
            Drawn = 0;
            // Seen from high above, a fern is smaller than a pixel.
            bool distant = width > 46, tufts = width < 60;
            foreach (var k in kinds)
            {
                if (!tufts && k.model.layer == Layer3D.Sol && k.model.spread < .9f) continue;
                int n = 0;
                foreach (int i in k.plants)
                {
                    if (size[i] <= 0) continue;
                    var p = plan.plants[i];
                    float dx = p.x - eye.x, dz = p.z - eye.z;
                    if (Mathf.Abs(dx * side.x + dz * side.z) < halfWide && Mathf.Abs(dx * ahead.x + dz * ahead.z) < halfDeep) k.view[n++] = at[i];
                }
                if (n == 0) continue;
                Drawn += n;
                bool low = k.model.layer == Layer3D.Sol || distant && k.model.layer == Layer3D.Buisson;
                var rp = new RenderParams(material)
                {
                    shadowCastingMode = low ? ShadowCastingMode.Off : ShadowCastingMode.On, receiveShadows = true,
                    worldBounds = new Bounds(new Vector3(0, 6, 40), new Vector3(420, 50, 640))
                };
                var mesh = distant && k.model.far ? k.model.far : k.model.near;
                for (int start = 0; start < n; start += 1000) Graphics.RenderMeshInstanced(rp, mesh, 0, k.view, Math.Min(1000, n - start), start);
            }
        }
    }
}
