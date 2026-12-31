// Petit moteur de rendu : trois formes instanciées à arêtes arrondies, ombre portée, halo lumineux (portage de js/view/gl.js).
// Tout passe par un CommandBuffer ; aucun GameObject par pièce, aucune texture ni modèle importé.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Thock
{
    public struct V3
    {
        public double x, y, z; public V3(double x, double y, double z) { this.x = x; this.y = y; this.z = z; }
        public static V3 operator +(V3 a, V3 b) => new V3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static V3 operator *(V3 a, double k) => new V3(a.x * k, a.y * k, a.z * k);
        public static double Dot(V3 a, V3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static V3 Cross(V3 a, V3 b) => new V3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public V3 Norm { get { double l = Math.Sqrt(Dot(this, this)); return new V3(x / l, y / l, z / l); } }
        public Vector4 Float => new Vector4((float)x, (float)y, (float)z, 0);
    }
    public struct Quat
    {
        public double x, y, z, w; public Quat(double x, double y, double z, double w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static readonly Quat One = new Quat(0, 0, 0, 1);
        public static Quat Axis(double x, double y, double z, double a) { double s = Math.Sin(a / 2); return new Quat(x * s, y * s, z * s, Math.Cos(a / 2)); }
        public static Quat operator *(Quat a, Quat b) => new Quat(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y - a.x * b.z + a.y * b.w + a.z * b.x, a.w * b.z + a.x * b.y - a.y * b.x + a.z * b.w, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
    }

    // couleurs (hex sRGB → linéaire), avec cache
    public static class Tint
    {
        static readonly Dictionary<string, V3> cache = new Dictionary<string, V3>();
        static double Lin(double v) => v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        public static V3 Rgb(string hex)
        {
            if (cache.TryGetValue(hex, out var c)) return c;
            double P(int i) => Lin(Convert.ToInt32(hex.Substring(i, 2), 16) / 255.0);
            return cache[hex] = new V3(P(1), P(3), P(5));
        }
        public static V3 Hue(double h)
        {
            h = ((h % 1) + 1) % 1 * 6;
            double F(double v) { v = Math.Abs((h + v) % 6 - 3) - 1; return v < 0 ? 0.02 : v > 1 ? 1 : v * v * 0.98 + 0.02; }
            return new V3(F(0), F(4), F(2));
        }
        public static V3 Mix(V3 a, V3 b, double t) => new V3(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
    }

    // ---- liste d'instances avec pile de repères ----
    public sealed class Scene
    {
        public const int STRIDE = 18;
        public sealed class Set { public float[] data; public int n; public GraphicsBuffer buffer; }
        public readonly Set[] sets = new Set[3];                               // 0 boîte fine, 1 boîte légère, 2 cylindre
        struct Frame { public V3 p; public Quat q; public double k; }
        readonly Stack<Frame> stack = new Stack<Frame>(8); V3 p; Quat q; double k;
        public Scene(int cap = 9000) { for (int i = 0; i < 3; i++) sets[i] = new Set { data = new float[cap * STRIDE] }; Clear(); }
        public void Clear() { foreach (var s in sets) s.n = 0; p = default; q = Quat.One; k = 1; stack.Clear(); }
        public void Push(double x, double y, double z, double yaw = 0, double scale = 1)
        {
            stack.Push(new Frame { p = p, q = q, k = k }); p = At(x, y, z);
            if (yaw != 0) q = q * new Quat(0, Math.Sin(yaw / 2), 0, Math.Cos(yaw / 2));
            k *= scale;
        }
        public void Turn(Quat r) { stack.Push(new Frame { p = p, q = q, k = k }); q = q * r; }
        public void Pop() { var f = stack.Pop(); p = f.p; q = f.q; k = f.k; }
        V3 At(double x, double y, double z)
        {
            x *= k; y *= k; z *= k; double a = 2 * (q.y * z - q.z * y), b = 2 * (q.z * x - q.x * z), c = 2 * (q.x * y - q.y * x);
            return new V3(p.x + x + q.w * a + q.y * c - q.z * b, p.y + y + q.w * b + q.z * a - q.x * c, p.z + z + q.w * c + q.x * b - q.y * a);
        }
        // x,y,z : centre · w,h,d : dimensions · r : arrondi · e : lumière propre · taper : resserrement du haut · glyph : lettre · gloss
        void Put(int set, double x, double y, double z, double w, double h, double d, V3 col, double r, double e, double taper, int glyph, double gloss, Quat t)
        {
            var s = sets[set]; if ((s.n + 1) * STRIDE > s.data.Length) Array.Resize(ref s.data, s.data.Length * 2);
            var c = At(x, y, z); int o = s.n++ * STRIDE; var D = s.data; double half = k / 2;
            D[o] = (float)c.x; D[o + 1] = (float)c.y; D[o + 2] = (float)c.z; D[o + 3] = (float)(w * half); D[o + 4] = (float)(h * half); D[o + 5] = (float)(d * half);
            D[o + 6] = (float)t.x; D[o + 7] = (float)t.y; D[o + 8] = (float)t.z; D[o + 9] = (float)t.w; D[o + 10] = (float)col.x; D[o + 11] = (float)col.y; D[o + 12] = (float)col.z; D[o + 13] = (float)e;
            D[o + 14] = (float)(r * k); D[o + 15] = (float)taper; D[o + 16] = glyph; D[o + 17] = (float)gloss;
        }
        public void Box(double x, double y, double z, double w, double h, double d, V3 col, double r = 0.06, double e = 0, double taper = 1, int glyph = -1, double gloss = 0.35) => Put(0, x, y, z, w, h, d, col, r, e, taper, glyph, gloss, q);
        public void Bit(double x, double y, double z, double w, double h, double d, V3 col, double r = 0.06, double e = 0, double taper = 1, int glyph = -1, double gloss = 0.35) => Put(1, x, y, z, w, h, d, col, r, e, taper, glyph, gloss, q);
        public void Can(double x, double y, double z, double w, double h, double d, V3 col, double r = 0.06, double e = 0, double taper = 1, int glyph = -1, double gloss = 0.35) => Put(2, x, y, z, w, h, d, col, r, e, taper, glyph, gloss, q);
        public void Box(double x, double y, double z, double w, double h, double d, V3 col, double r, double e, double taper, int glyph, double gloss, Quat local) => Put(0, x, y, z, w, h, d, col, r, e, taper, glyph, gloss, q * local);
        public void Bit(double x, double y, double z, double w, double h, double d, V3 col, double r, double e, double taper, int glyph, double gloss, Quat local) => Put(1, x, y, z, w, h, d, col, r, e, taper, glyph, gloss, q * local);
        public void Can(double x, double y, double z, double w, double h, double d, V3 col, double r, double e, double taper, int glyph, double gloss, Quat local) => Put(2, x, y, z, w, h, d, col, r, e, taper, glyph, gloss, q * local);
        public void Dispose() { foreach (var s in sets) { s.buffer?.Dispose(); s.buffer = null; } }
    }

    public struct View { public double x, y, w, h; public View(double x, double y, double w, double h) { this.x = x; this.y = y; this.w = w; this.h = h; } }

    // ---- caméra orthographique oblique ----
    public sealed class Lens
    {
        public double yaw, pitch, x, y, z, height = 20, scale = 1; public V3 sun = new V3(-0.42, 0.80, 0.36).Norm, eye, right, up; public View view; public Matrix4x4 matrix, light;
        public Lens(double yaw, double pitch) { this.yaw = yaw; this.pitch = pitch; }
        public void Update(View v, double reach = 0)
        {
            double cy = Math.Cos(yaw), sy = Math.Sin(yaw), cp = Math.Cos(pitch), sp = Math.Sin(pitch);
            eye = new V3(sy * cp, sp, cy * cp); right = new V3(cy, 0, -sy); up = new V3(-sy * sp, cp, -cy * sp); view = v; scale = v.h / height;   // pixels par unité
            var c = new V3(x, y, z); matrix = Ortho(right, up, eye, c, v.w / scale / 2, height / 2, 90);
            var r = V3.Cross(new V3(0, 1, 0), sun).Norm; double span = reach > 0 ? reach : Math.Max(v.w / scale, height * 1.3) * 0.62;
            light = Ortho(r, V3.Cross(sun, r), sun, c, span, span, 80);
        }
        public Vector2 Project(V3 p)
        {
            var d = new V3(p.x - x, p.y - y, p.z - z);
            return new Vector2((float)(view.x + view.w / 2 + V3.Dot(d, right) * scale), (float)(view.y + view.h / 2 - V3.Dot(d, up) * scale));
        }
        // point du plan horizontal h sous un pixel
        public void Ground(double px, double py, double h, out double gx, out double gz)
        {
            double a = (px - view.x - view.w / 2) / scale, b = -(py - view.y - view.h / 2) / scale; var o = new V3(x, y, z) + right * a + up * b; double t = (h - o.y) / eye.y;
            gx = o.x + eye.x * t; gz = o.z + eye.z * t;
        }
        static Matrix4x4 Ortho(V3 r, V3 u, V3 f, V3 c, double hw, double hh, double depth)
        {
            var m = Matrix4x4.zero;
            m.SetRow(0, new Vector4((float)(r.x / hw), (float)(r.y / hw), (float)(r.z / hw), (float)(-V3.Dot(r, c) / hw)));
            m.SetRow(1, new Vector4((float)(u.x / hh), (float)(u.y / hh), (float)(u.z / hh), (float)(-V3.Dot(u, c) / hh)));
            m.SetRow(2, new Vector4((float)(-f.x / depth), (float)(-f.y / depth), (float)(-f.z / depth), (float)(V3.Dot(f, c) / depth)));
            m.SetRow(3, new Vector4(0, 0, 0, 1)); return m;
        }
    }

    public sealed class Renderer
    {
        const int SIZE = 2048;
        readonly Material main, post; readonly GraphicsBuffer[] meshes = new GraphicsBuffer[3]; readonly int[] counts = new int[3];
        readonly CommandBuffer cmd = new CommandBuffer { name = "THOCK" }; readonly RenderTexture[] shadows = new RenderTexture[2];
        RenderTexture ms, tex, t1, t2, screen; Texture glyphs; int w, h; readonly List<MaterialPropertyBlock> blocks = new List<MaterialPropertyBlock>();
        struct Job { public Scene scene; public Lens cam; public RectInt view; } readonly List<Job> jobs = new List<Job>(); Workshop world; double glow;
        static readonly int VERTS = Shader.PropertyToID("_Verts"), INST = Shader.PropertyToID("_Inst"), VIEW = Shader.PropertyToID("_ViewM"), LIGHT = Shader.PropertyToID("_LightM"), SHADOW = Shader.PropertyToID("_Shadow"), GLYPHS = Shader.PropertyToID("_Glyphs"),
            SUN = Shader.PropertyToID("_Sun"), EYE = Shader.PropertyToID("_Eye"), SKY = Shader.PropertyToID("_Sky"), GROUND = Shader.PropertyToID("_Ground"), MISC = Shader.PropertyToID("_Misc"), TEX = Shader.PropertyToID("_Tex"), BLOOM = Shader.PropertyToID("_Bloom"), DIR = Shader.PropertyToID("_Dir");
        public RenderTexture Output => screen;

        public Renderer()
        {
            main = new Material(Resources.Load<Shader>("Piece")); post = new Material(Resources.Load<Shader>("Halo"));
            var data = new[] { BoxMesh(3), BoxMesh(1), CanMesh(24, 3) };
            for (int i = 0; i < 3; i++) { counts[i] = data[i].Length / 6; meshes[i] = new GraphicsBuffer(GraphicsBuffer.Target.Structured, GraphicsBuffer.UsageFlags.None, counts[i], 24); meshes[i].SetData(data[i]); }
            for (int i = 0; i < 2; i++) { shadows[i] = new RenderTexture(SIZE, SIZE, 24, RenderTextureFormat.Shadowmap) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Ombre " + i }; shadows[i].Create(); }
        }
        public void SetGlyphs(Texture t) { glyphs = t; }

        // Un sommet = coin (±1) + normale : l'arrondi garde la même taille quelle que soit l'échelle.
        static float[] BoxMesh(int k)
        {
            var o = new List<float>(); int n = 2 * k + 2;
            void Grid(int i, out double s, out double t) { if (i <= k) { s = -1; t = Math.Tan(-(1 - (double)i / k) * Math.PI / 4); } else { s = 1; t = Math.Tan((double)(i - k - 1) / k * Math.PI / 4); } }
            for (int axis = 0; axis < 3; axis++) foreach (int side in new[] { -1, 1 })
                {
                    float[] V(int i, int j)
                    {
                        Grid(i, out double su, out double tu); Grid(j, out double sv, out double tv); var v = new float[6]; int a1 = (axis + 1) % 3, a2 = (axis + 2) % 3; double l = Math.Sqrt(1 + tu * tu + tv * tv);
                        v[axis] = side; v[a1] = (float)su; v[a2] = (float)sv; v[3 + axis] = (float)(side / l); v[3 + a1] = (float)(tu / l); v[3 + a2] = (float)(tv / l); return v;
                    }
                    for (int i = 0; i < n - 1; i++) for (int j = 0; j < n - 1; j++)
                        {
                            float[] a = V(i, j), b = V(i + 1, j), c = V(i + 1, j + 1), d = V(i, j + 1);
                            foreach (var q in side > 0 ? new[] { a, b, c, a, c, d } : new[] { a, c, b, a, d, c }) o.AddRange(q);
                        }
                }
            return o.ToArray();
        }
        static float[] CanMesh(int seg, int k)
        {
            var rings = new List<double[]> { new double[] { 0, -1, 0, -1 } };                 // rayon, y, normale radiale, normale y
            for (int i = 0; i <= k; i++) { double a = (double)i / k * Math.PI / 2; rings.Add(new[] { 1, -1, Math.Sin(a), -Math.Cos(a) }); }
            for (int i = 0; i <= k; i++) { double a = (double)i / k * Math.PI / 2; rings.Add(new[] { 1, 1, Math.Cos(a), Math.Sin(a) }); }
            rings.Add(new double[] { 0, 1, 0, 1 });
            var o = new List<float>();
            float[] V(int r, int s) { double a = (double)s / seg * Math.PI * 2, c = Math.Cos(a), z = Math.Sin(a); var g = rings[r]; return new[] { (float)(c * g[0]), (float)g[1], (float)(z * g[0]), (float)(c * g[2]), (float)g[3], (float)(z * g[2]) }; }
            for (int r = 0; r < rings.Count - 1; r++) for (int s = 0; s < seg; s++) { float[] a = V(r, s), b = V(r, s + 1), c = V(r + 1, s + 1), d = V(r + 1, s); foreach (var q in new[] { a, c, b, a, d, c }) o.AddRange(q); }
            return o.ToArray();
        }

        static RenderTexture Target(int w, int h, int depth = 0, int samples = 1)
        {
            var t = new RenderTexture(new RenderTextureDescriptor(w, h, RenderTextureFormat.ARGB32, depth) { msaaSamples = samples, sRGB = false, useMipMap = false }) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; t.Create(); return t;
        }
        static void Drop(ref RenderTexture t) { if (t) { t.Release(); UnityEngine.Object.Destroy(t); } t = null; }
        public void Resize(int width, int height)
        {
            if (width == w && height == h) return;
            w = width; h = height; Drop(ref ms); Drop(ref tex); Drop(ref t1); Drop(ref t2); Drop(ref screen);
            ms = Target(w, h, 24, 4); tex = Target(w, h); screen = Target(w, h); int bw = Math.Max(1, w >> 2), bh = Math.Max(1, h >> 2); t1 = Target(bw, bh); t2 = Target(bw, bh);
        }
        public void Begin(Workshop world, double glow) { this.world = world; this.glow = glow; jobs.Clear(); }
        // view : en pixels, origine en haut à gauche
        public void Draw(Scene scene, Lens cam, RectInt view) => jobs.Add(new Job { scene = scene, cam = cam, view = view });

        void Pieces(Scene scene, Lens cam, Texture shadow, int pass, ref int block)
        {
            for (int i = 0; i < 3; i++)
            {
                if (scene.sets[i].n == 0) continue;
                if (block == blocks.Count) blocks.Add(new MaterialPropertyBlock());
                var b = blocks[block++]; b.Clear(); b.SetBuffer(VERTS, meshes[i]); b.SetBuffer(INST, scene.sets[i].buffer); b.SetMatrix(VIEW, cam.matrix); b.SetMatrix(LIGHT, cam.light);
                if (pass == 1)
                {
                    b.SetTexture(SHADOW, shadow); b.SetTexture(GLYPHS, glyphs); b.SetVector(SUN, cam.sun.Float); b.SetVector(EYE, cam.eye.Float); b.SetVector(SKY, Tint.Rgb(world.sky).Float); b.SetVector(GROUND, Tint.Rgb(world.ground).Float);
                    b.SetVector(MISC, new Vector4(1f / SIZE, (float)glow, 0, 0));
                }
                cmd.DrawProcedural(Matrix4x4.identity, main, pass, MeshTopology.Triangles, counts[i], scene.sets[i].n, b);
            }
        }
        public void Finish()
        {
            foreach (var j in jobs) foreach (var s in j.scene.sets)
                {
                    if (s.n == 0) continue;
                    if (s.buffer == null || s.buffer.count < s.n) { s.buffer?.Dispose(); s.buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, GraphicsBuffer.UsageFlags.None, Math.Max(s.n * 5 / 4, 64), Scene.STRIDE * 4); }
                    s.buffer.SetData(s.data, 0, 0, s.n * Scene.STRIDE);
                }
            cmd.Clear(); int block = 0;
            for (int i = 0; i < jobs.Count; i++) { cmd.SetRenderTarget(shadows[i], RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store); cmd.ClearRenderTarget(true, false, Color.clear); Pieces(jobs[i].scene, jobs[i].cam, null, 0, ref block); }
            var c = Tint.Rgb(world.desk); float G(double v) => (float)Math.Pow(v, 1 / 2.2);
            cmd.SetRenderTarget(ms, RenderBufferLoadAction.DontCare, RenderBufferStoreAction.StoreAndResolve); cmd.ClearRenderTarget(true, true, new Color(G(c.x), G(c.y), G(c.z), 0));
            for (int i = 0; i < jobs.Count; i++)
            {
                var v = jobs[i].view; var r = new Rect(v.x, h - v.y - v.height, v.width, v.height); if (i > 0) cmd.ClearRenderTarget(true, false, Color.clear);
                cmd.SetViewport(r); cmd.EnableScissorRect(r); Pieces(jobs[i].scene, jobs[i].cam, shadows[i], 1, ref block); cmd.DisableScissorRect();
            }
            Pass(ms, t1, 0, Vector4.zero);
            for (int i = 1; i <= 2; i++) { Pass(t1, t2, 1, new Vector4((float)i / t1.width, 0, 0, 0)); Pass(t2, t1, 1, new Vector4(0, (float)i / t1.height, 0, 0)); }
            cmd.SetGlobalTexture(BLOOM, t1); Pass(ms, screen, 2, new Vector4((float)glow, 0, 0, 0));
            Graphics.ExecuteCommandBuffer(cmd);
        }
        void Pass(RenderTexture from, RenderTexture to, int pass, Vector4 dir) { cmd.SetRenderTarget(to, RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store); cmd.SetGlobalTexture(TEX, from); cmd.SetGlobalVector(DIR, dir); cmd.DrawProcedural(Matrix4x4.identity, post, pass, MeshTopology.Triangles, 3); }
        public void Dispose() { foreach (var m in meshes) m.Dispose(); cmd.Dispose(); Drop(ref ms); Drop(ref tex); Drop(ref t1); Drop(ref t2); Drop(ref screen); for (int i = 0; i < 2; i++) Drop(ref shadows[i]); }
    }
}
