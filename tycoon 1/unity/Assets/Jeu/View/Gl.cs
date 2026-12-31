// Le rendu : port de js/view/gl.js. Une lumière, une carte d'ombres, des instances, dessinés dans une image
// que l'interface affiche derrière elle. Repère : x vers l'est, y vers le haut, z vers le nord, comme sur le web.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Usine
{
    // Une géométrie envoyée à la carte graphique et ses instances de l'image en cours.
    public sealed class Piece { public Mesh mesh; public int triangles, used; internal Gl.One[] data; }

    public sealed class Gl : IDisposable
    {
        internal struct One { public float x, y, z, pitch, dx, dz, s, sy, r, g, b, glow; }
        const int Shadow = 2048;

        public RenderTexture image;
        public List<Piece> fixedPieces = new List<Piece>();
        public int calls, triangles;
        readonly List<Piece> live = new List<Piece>();
        readonly RenderTexture map;
        readonly Material material;
        readonly CommandBuffer commands = new CommandBuffer { name = "Usine" };
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Vector3 light = new Vector3(-.46f, .8f, -.42f).normalized;
        GraphicsBuffer ones; One[] all = new One[4096];
        Mesh letters;
        static readonly int View = Shader.PropertyToID("_View"), Sun = Shader.PropertyToID("_Sun"), Clock = Shader.PropertyToID("_Clock"), Base = Shader.PropertyToID("_Base"), Ones = Shader.PropertyToID("_Ones"),
            Map = Shader.PropertyToID("_Map"), Light = Shader.PropertyToID("_Light"), Eye = Shader.PropertyToID("_Eye"), Shade = Shader.PropertyToID("_Shade"), Letters = Shader.PropertyToID("_Letters");

        public Gl()
        {
            var shader = Resources.Load<Shader>("Usine");
            if (shader == null || !shader.isSupported) throw new InvalidOperationException("Cette carte graphique ne sait pas dessiner l'usine.");
            material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            map = new RenderTexture(Shadow, Shadow, 32, RenderTextureFormat.Shadowmap) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Ombres" };
            map.Create();
        }
        public void Dispose()
        {
            commands.Dispose(); ones?.Dispose(); map.Release();
            if (image != null) image.Release();
        }

        // Rend vrai quand l'image a changé d'objet : l'interface doit alors la reprendre.
        public bool Resize(int w, int h)
        {
            w = Math.Max(1, w); h = Math.Max(1, h);
            if (image != null && image.width == w && image.height == h) return false;
            if (image != null) { image.Release(); UnityEngine.Object.Destroy(image); }
            image = new RenderTexture(w, h, 32, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default) { antiAliasing = 4, filterMode = FilterMode.Bilinear, name = "Carte" };
            image.Create();
            return true;
        }

        public Piece Upload(Shape shape) { var m = shape.Pack(); return new Piece { mesh = m, triangles = (int)m.GetIndexCount(0) / 3 }; }
        public void Free(Piece p) { if (p != null) UnityEngine.Object.Destroy(p.mesh); }

        // Une instance de plus pour cette image. s : échelle au sol, sy : échelle verticale.
        public void Put(Piece g, double x, double y, double z, double dx = 1, double dz = 0, Color? color = null, double s = 1, double sy = -1, double pitch = 0, double glow = 0)
        {
            if (g.data == null) g.data = new One[16];
            else if (g.used == g.data.Length) Array.Resize(ref g.data, g.used * 2);
            if (g.used == 0) live.Add(g);
            var c = color ?? Color.white;
            g.data[g.used++] = new One { x = (float)x, y = (float)y, z = (float)z, pitch = (float)pitch, dx = (float)dx, dz = (float)dz, s = (float)s, sy = (float)(sy < 0 ? s : sy), r = c.r, g = c.g, b = c.b, glow = (float)glow };
        }
        public void Begin() { foreach (var g in live) g.used = 0; live.Clear(); }

        public void SetSigns(Mesh mesh, Texture atlas)
        {
            if (letters != null) UnityEngine.Object.Destroy(letters);
            letters = mesh; material.SetTexture(Letters, atlas);
        }

        void Pass(int pass)
        {
            void Draw(Piece g, int start, int count)
            {
                block.Clear(); block.SetInt(Base, start); block.SetBuffer(Ones, ones);
                commands.DrawMeshInstancedProcedural(g.mesh, 0, material, pass, count, block);
                calls++; triangles += g.triangles * count;
            }
            foreach (var g in fixedPieces) Draw(g, 0, 1);
            int at = 1;
            foreach (var g in live) { Draw(g, at, g.used); at += g.used; }
        }

        public void Render(CameraRig camera, double time, Color sky)
        {
            int n = 1; foreach (var g in live) n += g.used;
            if (all.Length < n) all = new One[n * 2];
            all[0] = new One { dx = 1, s = 1, sy = 1, r = 1, g = 1, b = 1 };                 // le décor : une instance sans déplacement
            n = 1; foreach (var g in live) { Array.Copy(g.data, 0, all, n, g.used); n += g.used; }
            if (ones == null || ones.count < all.Length) { ones?.Dispose(); ones = new GraphicsBuffer(GraphicsBuffer.Target.Structured, all.Length, 48); }
            ones.SetData(all, 0, 0, n);

            calls = triangles = 0;
            material.SetMatrix(View, camera.matrix); material.SetMatrix(Sun, SunMatrix(camera));
            material.SetVector(Light, light); material.SetVector(Eye, camera.forward);
            material.SetFloat(Clock, (float)time); material.SetFloat(Shade, .93f); material.SetTexture(Map, map);
            commands.Clear();
            commands.SetRenderTarget(map); commands.ClearRenderTarget(true, false, Color.clear, 1); Pass(1);
            commands.SetRenderTarget(image); commands.ClearRenderTarget(true, true, sky, 1); Pass(0);
            if (letters != null) commands.DrawMesh(letters, Matrix4x4.identity, material, 0, 2);
            Graphics.ExecuteCommandBuffer(commands);
        }

        // L'ombre couvre ce que la caméra voit, calée sur ses propres pixels pour ne pas scintiller.
        Matrix4x4 SunMatrix(CameraRig camera)
        {
            Vector3 f = -light, r = new Vector3(f.z, 0, -f.x).normalized, u = new Vector3(f.y * r.z - f.z * r.y, f.z * r.x - f.x * r.z, f.x * r.y - f.y * r.x);
            double size = Math.Ceiling(camera.Reach * 1.12), step = 2 * size / Shadow, far = 110;
            double Dot(Vector3 a) => a.x * camera.x + a.z * camera.z;
            double cr = Js.Round(Dot(r) / step) * step, cu = Js.Round(Dot(u) / step) * step, cf = Dot(f);
            Vector4 Row(Vector3 a, double by, double c) => new Vector4((float)(a.x / by), (float)(a.y / by), (float)(a.z / by), (float)(-c / by));
            var m = Matrix4x4.identity;
            m.SetRow(0, Row(r, size, cr)); m.SetRow(1, Row(u, size, cu)); m.SetRow(2, Row(f, far, cf));
            return m;
        }
    }
}
