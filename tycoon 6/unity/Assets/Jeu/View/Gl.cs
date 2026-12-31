// Port de la classe Scene de js/view/gl.js : objets répétés, une ombre portée, un sol peint par le shader.
// Aucun GameObject par objet : chaque modèle est dessiné une fois, avec la liste de ses poses.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Trone
{
    public sealed class Maille
    {
        public GraphicsBuffer vb, ib, poses;
        public int count, n;
        public bool shadow = true;
        public float[] data = new float[16 * 16];
        public readonly MaterialPropertyBlock props = new MaterialPropertyBlock();
    }

    public struct Sol { public int count; public Vector4 yard; public float[] bays; }

    public sealed class Scene
    {
        public const int RECTS = 34;
        const int OBJETS = 0, OMBRE = 1, SOL = 2, FAR = 150;
        static readonly double[] LIGHT = Unite(-0.46, 0.78, -0.42);
        static double[] Unite(double x, double y, double z) { double n = Js.Hypot(x, y, z); return new[] { x / n, y / n, z / n }; }

        readonly Camera camera; readonly Material material;
        readonly RenderTexture shadow; readonly CommandBuffer ombres = new CommandBuffer { name = "Ombres" }, vue = new CommandBuffer { name = "Monde" };
        readonly List<Maille> meshes = new List<Maille>();
        public readonly Vector4[] rects = new Vector4[RECTS], tones = new Vector4[RECTS];
        static readonly Vector4[] lieux = Array.ConvertAll(Paysage.Lieux, l => new Vector4((float)l.x, (float)l.z, (float)l.rx, (float)l.rz)), genres = Array.ConvertAll(Paysage.Lieux, l => new Vector4((float)l.g, (float)Math.Cos(l.a), (float)Math.Sin(l.a)));

        public Scene(Camera camera, Material material)
        {
            this.camera = camera; this.material = material;
            shadow = new RenderTexture(2048, 2048, 24, RenderTextureFormat.Shadowmap) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Ombre" };
            shadow.Create();
            camera.orthographic = true; camera.nearClipPlane = 0.01f; camera.farClipPlane = 2 * FAR; camera.cullingMask = 0; camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.55f, 0.76f, 0.33f, 1); camera.allowMSAA = true; camera.allowHDR = false; camera.useOcclusionCulling = false;
            camera.AddCommandBuffer(CameraEvent.BeforeForwardOpaque, vue);
        }
        public void Dispose()
        {
            foreach (var m in meshes.ToArray()) Free(m);
            if (camera) camera.RemoveCommandBuffer(CameraEvent.BeforeForwardOpaque, vue);
            ombres.Release(); vue.Release(); shadow.Release();
        }

        public Maille Mesh(Forme f)
        {
            int vertices = f.v.Count / 10, quads = vertices / 4; var v = new Vector4[vertices * 3]; var index = new int[quads * 6];
            for (int k = 0; k < vertices; k++)
            {
                int o = k * 10; var l = f.v;
                v[k * 3] = new Vector4(l[o], l[o + 1], l[o + 2], l[o + 9]); v[k * 3 + 1] = new Vector4(l[o + 3], l[o + 4], l[o + 5]); v[k * 3 + 2] = new Vector4(l[o + 6], l[o + 7], l[o + 8]);
            }
            for (int q = 0; q < quads; q++) { int o = q * 6, a = q * 4; index[o] = a; index[o + 1] = a + 1; index[o + 2] = a + 2; index[o + 3] = a; index[o + 4] = a + 2; index[o + 5] = a + 3; }
            // Toujours UsageFlags.None : sans lui, Unity prend un tampon d'indices verrouillable, et le premier SetData peut attendre sans fin sur Metal.
            var m = new Maille { count = index.Length, vb = new GraphicsBuffer(GraphicsBuffer.Target.Structured, GraphicsBuffer.UsageFlags.None, vertices, 48), ib = new GraphicsBuffer(GraphicsBuffer.Target.Index, GraphicsBuffer.UsageFlags.None, index.Length, 4) };
            m.vb.SetData(v); m.ib.SetData(index); m.props.SetBuffer("_Sommets", m.vb); meshes.Add(m);
            return m;
        }
        public void Free(Maille m) { m.vb.Dispose(); m.ib.Dispose(); m.poses?.Dispose(); meshes.Remove(m); }

        public void Add(Maille m, in Mat M) => Add(m, M, 1, 1, 1, 0);
        public void Add(Maille m, in Mat M, Rgb c, double flash = 0) => Add(m, M, c.r, c.g, c.b, flash);
        public void Add(Maille m, in Mat M, double r, double g, double b, double flash = 0)
        {
            int o = m.n++ * 16; if (o >= m.data.Length) Array.Resize(ref m.data, m.data.Length * 2);
            var d = m.data;
            d[o] = (float)M.a; d[o + 1] = (float)M.b; d[o + 2] = (float)M.c; d[o + 3] = (float)M.d; d[o + 4] = (float)M.e; d[o + 5] = (float)M.f; d[o + 6] = (float)M.g; d[o + 7] = (float)M.h;
            d[o + 8] = (float)M.i; d[o + 9] = (float)M.j; d[o + 10] = (float)M.k; d[o + 11] = (float)M.l; d[o + 12] = (float)r; d[o + 13] = (float)g; d[o + 14] = (float)b; d[o + 15] = (float)flash;
        }

        static Vector3 V(double[] a) => new Vector3((float)a[0], (float)a[1], (float)a[2]);
        // cam : axes de l'écran, centre visé, demi-dimensions en mètres.
        public void Render(CameraRig cam, double w, double h, Sol floor, double time, int largeur)
        {
            double[] r = CameraRig.R, u = CameraRig.U, f = CameraRig.F, L = LIGHT;
            camera.orthographicSize = (float)h;
            camera.transform.SetPositionAndRotation(new Vector3((float)(cam.x - f[0] * FAR), (float)(-f[1] * FAR), (float)(cam.z - f[2] * FAR)), Quaternion.LookRotation(V(f), V(u)));

            // Le soleil : même cadrage que le web, aligné au pixel pour que l'ombre ne scintille pas.
            double[] sf = { -L[0], -L[1], -L[2] }; double l = Js.Hypot(sf[2], 0, -sf[0]); double[] sr = { sf[2] / l, 0, -sf[0] / l };
            double[] su = { sf[1] * sr[2] - sf[2] * sr[1], sf[2] * sr[0] - sf[0] * sr[2], sf[0] * sr[1] - sf[1] * sr[0] };
            double size = Math.Min(75, Js.Hypot(w, h / 0.72) * 1.02 + 4), pas = size * 2 / 2048;
            double cr = Js.Round((sr[0] * cam.x + sr[2] * cam.z) / pas) * pas, cu = Js.Round((su[0] * cam.x + su[2] * cam.z) / pas) * pas;
            double[] c = { sr[0] * cr + su[0] * cu, sr[1] * cr + su[1] * cu, sr[2] * cr + su[2] * cu };
            Vector4 Ligne(double[] a, double t) => new Vector4((float)(a[0] / t), (float)(a[1] / t), (float)(a[2] / t), (float)(-(a[0] * c[0] + a[1] * c[1] + a[2] * c[2]) / t));

            Shader.SetGlobalVector("_SunX", Ligne(sr, size)); Shader.SetGlobalVector("_SunY", Ligne(su, size)); Shader.SetGlobalVector("_SunZ", Ligne(sf, 150));
            Shader.SetGlobalVector("_L", V(L)); Shader.SetGlobalVector("_Eye", -V(f)); Shader.SetGlobalFloat("_Temps", (float)time); Shader.SetGlobalTexture("_Ombre", shadow);
            float R = (float)(Js.Hypot(w, h / 0.72) + 4);
            Shader.SetGlobalVector("_Aire", new Vector4((float)cam.x, (float)cam.z, R, R)); Shader.SetGlobalVectorArray("_Rect", rects); Shader.SetGlobalVectorArray("_Tone", tones); Shader.SetGlobalInt("_Nombre", floor.count); Shader.SetGlobalVectorArray("_Lieu", lieux); Shader.SetGlobalVectorArray("_Genre", genres);
            Shader.SetGlobalVector("_Cour", floor.yard); Shader.SetGlobalFloatArray("_Portes", floor.bays); Shader.SetGlobalFloat("_Px", (float)(w * 2 / largeur * 1.3));

            ombres.Clear(); vue.Clear();
            ombres.SetRenderTarget(shadow); ombres.ClearRenderTarget(true, false, Color.clear);
            vue.DrawProcedural(Matrix4x4.identity, material, SOL, MeshTopology.Triangles, 6);
            foreach (var m in meshes)
            {
                if (m.n == 0) continue;
                if (m.poses == null || m.poses.count < m.n) { m.poses?.Dispose(); m.poses = new GraphicsBuffer(GraphicsBuffer.Target.Structured, GraphicsBuffer.UsageFlags.None, m.data.Length / 16, 64); m.props.SetBuffer("_Poses", m.poses); }
                m.poses.SetData(m.data, 0, 0, m.n * 16);
                if (m.shadow) ombres.DrawProcedural(m.ib, Matrix4x4.identity, material, OMBRE, MeshTopology.Triangles, m.count, m.n, m.props);
                vue.DrawProcedural(m.ib, Matrix4x4.identity, material, OBJETS, MeshTopology.Triangles, m.count, m.n, m.props);
                m.n = 0;
            }
            Graphics.ExecuteCommandBuffer(ombres);
        }
    }
}
