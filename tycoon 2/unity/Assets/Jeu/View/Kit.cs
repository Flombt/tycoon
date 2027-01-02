using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Vallee
{
    // Le petit moteur de js/view/gl.js : maillages à facettes, instances, ombres douces, halos, neige.
    // Tout est dessiné dans une image à part, puis posé à l'écran par la caméra de la scène.
    public sealed class Kit : IEngine, IDisposable
    {
        const int SHADOW = 2048;
        sealed class Mesh { public GraphicsBuffer vertices; public int count; }
        sealed class Gpu { public GraphicsBuffer items; public MaterialPropertyBlock block; public Mesh mesh; }

        readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        readonly List<Gpu> owned = new List<Gpu>();
        readonly Material paint;
        readonly CommandBuffer order = new CommandBuffer { name = "Vallée" };
        readonly RenderTexture depth;
        RenderTexture image;
        public int width = 1, height = 1;
        public RenderTexture Image => image;

        public Kit(Material material)
        {
            paint = material;
            depth = new RenderTexture(SHADOW, SHADOW, 32, RenderTextureFormat.Shadowmap) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Ombres" };
            depth.Create();
        }
        public void Resize(int w, int h)
        {
            w = Math.Max(1, w); h = Math.Max(1, h);
            if (image != null && image.width == w && image.height == h) return;
            width = w; height = h;
            if (image != null) { image.Release(); UnityEngine.Object.Destroy(image); }
            image = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { antiAliasing = 4, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Vallée" };
            image.Create();
        }
        public bool Has(string mesh) => meshes.ContainsKey(mesh);
        public void Upload(string name, Model model)
        {
            var bytes = model.Pack();
            var m = new Mesh { count = bytes.Length / Model.STRIDE };
            m.vertices = new GraphicsBuffer(GraphicsBuffer.Target.Structured, GraphicsBuffer.UsageFlags.None, m.count, Model.STRIDE);
            m.vertices.SetData(bytes);
            // Un maillage peut être remplacé : le nom écrit sur l'arche.
            if (meshes.TryGetValue(name, out var old)) old.vertices.Dispose();
            meshes[name] = m;
        }
        Gpu Push(Batch b)
        {
            var g = b.gpu as Gpu;
            if (g == null)
            {
                b.gpu = g = new Gpu { block = new MaterialPropertyBlock() };
                owned.Add(g);
            }
            if (b.mesh != null && g.mesh != meshes[b.mesh]) { g.mesh = meshes[b.mesh]; g.block.SetBuffer("_Vertices", g.mesh.vertices); }
            if (!b.dirty) return g;
            b.dirty = false;
            if (b.n == 0) return g;
            int room = b.data.Length / Batch.SIZE;
            if (g.items == null || g.items.count < room)
            {
                g.items?.Dispose();
                g.items = new GraphicsBuffer(GraphicsBuffer.Target.Structured, GraphicsBuffer.UsageFlags.None, room, Batch.SIZE * 4);
                g.block.SetBuffer("_Items", g.items);
            }
            g.items.SetData(b.data, 0, 0, b.n * Batch.SIZE);
            return g;
        }
        static Vector4 V(P p) => new Vector4((float)p.x, (float)p.y, (float)p.z, 0);
        static Vector4 V(double[] c) => new Vector4((float)c[0], (float)c[1], (float)c[2], 1);
        static double Dot(P a, P b) => a.x * b.x + a.y * b.y + a.z * b.z;

        public void Render(Look view, Sun sun, List<Batch> batches, Batch halos, double time, int flakes, double pixel)
        {
            // Le cadre d'ombre suit la vue, aligné sur sa propre grille pour ne pas scintiller.
            double size = Math.Max(16, Js.Hypot(view.halfX, view.halfY / Math.Sin(view.pitch)) + 5), cell = 2 * size / SHADOW;
            var d = sun.dir;
            double n = Js.Hypot(d[0], d[2]);
            if (n == 0) n = 1;
            P sr = new P(d[2] / n, 0, -d[0] / n), sf = new P(-d[0], -d[1], -d[2]);
            P su = new P(sf.y * sr.z - sf.z * sr.y, sf.z * sr.x - sf.x * sr.z, sf.x * sr.y - sf.y * sr.x), c = view.center;
            double a = Js.Round((sr.x * c.x + sr.z * c.z) / cell) * cell, e = Js.Round(Dot(su, c) / cell) * cell, g = Dot(sf, c);
            P sc = new P(sr.x * a + su.x * e + sf.x * g, sr.y * a + su.y * e + sf.y * g, sr.z * a + su.z * e + sf.z * g);

            order.Clear();
            order.SetGlobalVector("_R", V(view.right)); order.SetGlobalVector("_U", V(view.up)); order.SetGlobalVector("_F", V(view.forward)); order.SetGlobalVector("_C", V(view.center));
            order.SetGlobalVector("_Half", new Vector4((float)view.halfX, (float)view.halfY, 0, 0));
            order.SetGlobalVector("_SR", V(sr)); order.SetGlobalVector("_SU", V(su)); order.SetGlobalVector("_SF", V(sf)); order.SetGlobalVector("_SC", V(sc));
            order.SetGlobalFloat("_Size", (float)size);
            order.SetGlobalFloat("_Night", (float)sun.night);
            order.SetGlobalFloat("_Clock", (float)time);
            order.SetGlobalFloat("_Texel", 1f / SHADOW);
            order.SetGlobalFloat("_Pixel", (float)pixel);
            order.SetGlobalVector("_Screen", new Vector4(width, height, 0, 0));
            order.SetGlobalVector("_Sun", V(d)); order.SetGlobalVector("_SunCol", V(sun.color)); order.SetGlobalVector("_Sky", V(sun.sky)); order.SetGlobalVector("_Bounce", V(sun.bounce));

            order.SetRenderTarget(depth);
            order.ClearRenderTarget(true, false, Color.clear);
            foreach (var b in batches) { var m = Push(b); if (b.shadow && b.n > 0) order.DrawProcedural(Matrix4x4.identity, paint, 1, MeshTopology.Triangles, m.mesh.count, b.n, m.block); }
            order.SetRenderTarget(image);
            order.ClearRenderTarget(true, true, new Color((float)sun.clear[0], (float)sun.clear[1], (float)sun.clear[2], 1));
            order.SetGlobalTexture("_Shadow", depth);
            foreach (var b in batches) if (b.n > 0) { var m = (Gpu)b.gpu; order.DrawProcedural(Matrix4x4.identity, paint, 0, MeshTopology.Triangles, m.mesh.count, b.n, m.block); }
            if (sun.night > .02 && halos.n > 0) order.DrawProcedural(Matrix4x4.identity, paint, 2, MeshTopology.Triangles, 6, halos.n, Push(halos).block);
            if (flakes > 0) order.DrawProcedural(Matrix4x4.identity, paint, 3, MeshTopology.Triangles, flakes * 6, 1);
            Graphics.ExecuteCommandBuffer(order);
        }
        public void Dispose()
        {
            foreach (var m in meshes.Values) m.vertices.Dispose();
            foreach (var g in owned) g.items?.Dispose();
            order.Dispose();
            if (image != null) image.Release();
            depth.Release();
        }
    }
}
