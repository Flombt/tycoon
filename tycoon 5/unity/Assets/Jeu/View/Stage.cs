// Petit moteur de rendu : maillages instanciés, ombre portée, ciel calculé, halos, portraits. Équivalent de js/view/gl.js.
// L'image se compose dans une texture à part, en valeurs d'écran comme sur le web, puis s'affiche d'un bloc.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Orbitri
{
    public sealed class Look
    {
        public Vector3 Glow, Ambient, Sea, Land, Cloud, Air, Deep;
        public double Dirt, Belt;
        public Look Copy() => (Look)MemberwiseClone();
    }

    [StructLayout(LayoutKind.Sequential)] struct Instance { public Vector4 R0, R1, R2, Tint; }
    [StructLayout(LayoutKind.Sequential)] struct Glow { public Vector4 At, Col; }

    public sealed class Batch
    {
        public readonly int N;
        public readonly bool Glass, Flat;
        public readonly float Alpha;
        public readonly double[] Box;
        internal GraphicsBuffer Vertices, Index;
        internal Instance[] Data = new Instance[8];
        internal int Count, At;

        public Batch(Kit kit)
        {
            N = kit.I.Count; Alpha = (float)kit.Alpha; Glass = kit.Alpha < 1; Flat = kit.Flat; Box = kit.Box();
            Vertices = new GraphicsBuffer(GraphicsBuffer.Target.Structured, kit.N, 40); Vertices.SetData(kit.V);
            Index = new GraphicsBuffer(GraphicsBuffer.Target.Index, GraphicsBuffer.UsageFlags.None, N, 4);   // sans « None », Unity prend LockBufferForWrite pour un tampon d’indices, et SetData peut y attendre pour toujours
            Index.SetData(kit.I);
        }
        public void Push(in M m, double r = 1, double g = 1, double b = 1, double e = 0)
        {
            if (Count == Data.Length) Array.Resize(ref Data, Count * 2);
            ref Instance o = ref Data[Count++];
            o.R0 = new Vector4((float)m.A, (float)m.B, (float)m.C, (float)m.X); o.R1 = new Vector4((float)m.D, (float)m.E, (float)m.F, (float)m.Y); o.R2 = new Vector4((float)m.G, (float)m.H, (float)m.I, (float)m.Z);
            o.Tint = new Vector4((float)r, (float)g, (float)b, (float)e);
        }
        public void Free() { Vertices?.Dispose(); Index?.Dispose(); Vertices = Index = null; }
    }

    public sealed class Stage : IDisposable
    {
        enum Pass { Solid, Glass, Shadow, Sky, Stars, Glow, Dials, Show }
        const int GLOWS = 1200, MARKS = 128;
        static readonly V3 Sun = Unit(new V3(-.52, 1, -.5));

        readonly Material mat;
        readonly CommandBuffer cmd = new CommandBuffer { name = "Orbitri" };
        readonly List<Batch> meshes = new List<Batch>();
        readonly RenderTexture shadow;
        RenderTexture dome;
        public RenderTexture Image { get; private set; }
        // image de l'écran, encore en valeurs d'écran : la scène, puis l'interface que UI Toolkit y dessine par-dessus
        public RenderTexture Final { get; private set; }
        GraphicsBuffer instances;
        Instance[] all = new Instance[1024];
        readonly GraphicsBuffer glowBuffer, markBuffer;
        readonly Glow[] glows = new Glow[GLOWS], marks = new Glow[MARKS];
        int glowCount, markCount;
        double ratio = 1, cssW, cssH;

        static readonly int BaseId = Shader.PropertyToID("_Base"), VerticesId = Shader.PropertyToID("_Vertices"), AlphaId = Shader.PropertyToID("_Alpha");

        public Stage(Material material)
        {
            mat = material;
            shadow = new RenderTexture(2048, 2048, 24, RenderTextureFormat.Shadowmap) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Ombre" };
            shadow.Create();
            glowBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, GLOWS, 32);
            markBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, MARKS, 32);
            instances = new GraphicsBuffer(GraphicsBuffer.Target.Structured, all.Length, 64);
        }
        public void Dispose()
        {
            foreach (var m in meshes) m.Free();
            meshes.Clear(); glowBuffer.Dispose(); markBuffer.Dispose(); instances.Dispose(); cmd.Dispose(); shadow.Release(); if (dome) dome.Release(); if (Image) Image.Release(); if (Final) Final.Release();
        }
        static V3 Unit(V3 v) { double l = Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z); return new V3(v.X / l, v.Y / l, v.Z / l); }
        static double Dot(V3 a, V3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        static Vector4 Vec(V3 v) => new Vector4((float)v.X, (float)v.Y, (float)v.Z, 0);

        public Batch Mesh(Kit kit) { var b = new Batch(kit); meshes.Add(b); return b; }
        public void Forget(Batch b) { if (b != null && meshes.Remove(b)) b.Free(); }
        // halo additif, ou fumée opaque si l'opacité est négative
        public void Glow(double x, double y, double z, double size, double r, double g, double b, double a)
        {
            if (glowCount >= GLOWS) return;
            glows[glowCount++] = new Glow { At = new Vector4((float)x, (float)y, (float)z, (float)size), Col = new Vector4((float)r, (float)g, (float)b, (float)a) };
        }
        // cadran : centre et rayon en pixels de l'interface, part écoulée
        public void Dial(double x, double y, double r, double part, bool gold)
        {
            if (markCount >= MARKS) return;
            marks[markCount++] = new Glow { At = new Vector4((float)x, (float)y, (float)r, (float)part), Col = gold ? new Vector4(1, .6039f, .2392f, 1) : new Vector4(1, .7882f, .2353f, 1) };
        }

        static RenderTexture Target(int w, int h, int depth, int samples, string name)
        {
            var t = new RenderTexture(w, h, depth, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { antiAliasing = samples, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = name, useMipMap = false };
            t.Create();
            return t;
        }
        // w et h en pixels de l'interface, ratio : pixels réels par pixel d'interface
        public bool Size(double w, double h, double r, int fullW, int fullH)
        {
            if (!Final || Final.width != fullW || Final.height != fullH) { if (Final) Final.Release(); Final = Target(fullW, fullH, 32, 1, "Écran"); }
            int W = Math.Max(1, (int)Js.Round(w * r)), H = Math.Max(1, (int)Js.Round(h * r));
            ratio = r; cssW = w; cssH = h;
            if (Image && Image.width == W && Image.height == H) return false;
            if (Image) Image.Release();
            if (dome) dome.Release();
            Image = Target(W, H, 32, 4, "Image"); dome = Target(Math.Max(8, (int)Js.Round(w * .6)), Math.Max(8, (int)Js.Round(h * .6)), 0, 1, "Ciel");
            return true;
        }

        static Matrix4x4 Ortho(V3 R, V3 U, V3 F, V3 c, double hw, double hh, double near, double far)
        {
            double k = 2 / (far - near);
            var o = Matrix4x4.identity;
            o.SetRow(0, new Vector4((float)(R.X / hw), (float)(R.Y / hw), (float)(R.Z / hw), (float)(-Dot(R, c) / hw)));
            o.SetRow(1, new Vector4((float)(U.X / hh), (float)(U.Y / hh), (float)(U.Z / hh), (float)(-Dot(U, c) / hh)));
            o.SetRow(2, new Vector4((float)(F.X * k), (float)(F.Y * k), (float)(F.Z * k), (float)(-Dot(F, c) * k - (far + near) / (far - near))));
            return o;
        }
        static Matrix4x4 Light(V3 center, double reach)
        {
            V3 L = Sun, F = new V3(-L.X, -L.Y, -L.Z);
            double s = Math.Sqrt(L.X * L.X + L.Z * L.Z);
            V3 R = new V3(L.Z / s, 0, -L.X / s), U = new V3(F.Y * R.Z - F.Z * R.Y, F.Z * R.X - F.X * R.Z, F.X * R.Y - F.Y * R.X);
            if (U.Y < 0) U = new V3(-U.X, -U.Y, -U.Z);
            // calé sur le grain de l'ombre : elle ne scintille pas quand la vue glisse
            double grain = reach * 2 / 2048;
            double Snap(V3 v) { double d = Dot(v, center); return Js.Round(d / grain) * grain - d; }
            double a = Snap(R), b = Snap(U);
            return Ortho(R, U, F, new V3(center.X + R.X * a + U.X * b, center.Y + R.Y * a + U.Y * b, center.Z + R.Z * a + U.Z * b), reach, reach, -90, 90);
        }

        void Upload()
        {
            int n = 0;
            foreach (var m in meshes) { m.At = n; n += m.Count; }
            if (n > all.Length)
            {
                all = new Instance[Mathf.NextPowerOfTwo(n)];
                instances.Dispose(); instances = new GraphicsBuffer(GraphicsBuffer.Target.Structured, all.Length, 64);
            }
            foreach (var m in meshes) Array.Copy(m.Data, 0, all, m.At, m.Count);
            if (n > 0) instances.SetData(all, 0, 0, n);
        }
        void Draw(Pass pass)
        {
            foreach (var m in meshes)
            {
                if (m.Count == 0 || (pass == Pass.Shadow ? m.Glass || m.Flat : m.Glass != (pass == Pass.Glass))) continue;
                cmd.SetGlobalBuffer(VerticesId, m.Vertices); cmd.SetGlobalInt(BaseId, m.At);
                if (pass != Pass.Shadow) cmd.SetGlobalFloat(AlphaId, pass == Pass.Glass ? m.Alpha : 1);
                cmd.DrawProcedural(m.Index, Matrix4x4.identity, mat, (int)pass, MeshTopology.Triangles, m.N, m.Count);
            }
        }
        void Shadows()
        {
            cmd.SetRenderTarget(shadow); cmd.ClearRenderTarget(true, false, Color.clear);
            Draw(Pass.Shadow);
        }
        void Scene(V3 eye, Look look, double move)
        {
            cmd.SetGlobalTexture("_Shadow", shadow);
            cmd.SetGlobalVector("_Light", Vec(Sun)); cmd.SetGlobalVector("_Eye", Vec(eye)); cmd.SetGlobalVector("_Glow", look.Glow); cmd.SetGlobalVector("_Ambient", look.Ambient);
            cmd.SetGlobalFloat("_Belt", (float)look.Belt); cmd.SetGlobalFloat("_Move", (float)move);
            Draw(Pass.Solid); Draw(Pass.Glass);
        }
        void Begin(in Matrix4x4 view, in Matrix4x4 sun)
        {
            Upload();
            cmd.Clear();
            cmd.SetGlobalBuffer("_Instances", instances); cmd.SetGlobalMatrix("_View", view); cmd.SetGlobalMatrix("_Sun", sun);
            Shadows();
        }

        public void Render(CameraRig cam, Look look, double time, double move)
        {
            double hh = cam.Half, hw = hh * Image.width / Image.height;
            var at = new V3(cam.X, 0, cam.Z);
            double deep = hh / Math.Sin(CameraRig.Pitch);
            // l'ombre couvre ce qui est visible au sol
            Begin(Ortho(cam.R, cam.U, cam.F, at, hw, hh, -120, 160), Light(at, Math.Min(62, Math.Sqrt(hw * hw + deep * deep) + 3)));
            var pan = new Vector4((float)(cam.X * .0085), (float)(cam.Z * .0085));
            cmd.SetGlobalVector("_Pan", pan); cmd.SetGlobalFloat("_Clock", (float)time);
            cmd.SetRenderTarget(dome);
            cmd.SetGlobalVector("_Size", new Vector4(dome.width, dome.height)); cmd.SetGlobalFloat("_Dirt", (float)look.Dirt); cmd.SetGlobalFloat("_Zoom", (float)(.82 + cam.Half * .0115));
            cmd.SetGlobalVector("_Sea", look.Sea); cmd.SetGlobalVector("_Land", look.Land); cmd.SetGlobalVector("_Cloud", look.Cloud); cmd.SetGlobalVector("_Air", look.Air); cmd.SetGlobalVector("_Deep", look.Deep);
            cmd.DrawProcedural(Matrix4x4.identity, mat, (int)Pass.Sky, MeshTopology.Triangles, 3);
            cmd.SetRenderTarget(Image); cmd.ClearRenderTarget(true, true, Color.black);
            cmd.SetGlobalTexture("_Dome", dome); cmd.SetGlobalVector("_Size", new Vector4(Image.width, Image.height)); cmd.SetGlobalFloat("_Ratio", (float)ratio);
            cmd.DrawProcedural(Matrix4x4.identity, mat, (int)Pass.Stars, MeshTopology.Triangles, 3);
            Scene(cam.F, look, move);
            if (glowCount > 0)
            {
                glowBuffer.SetData(glows, 0, 0, glowCount);
                cmd.SetGlobalBuffer("_Glows", glowBuffer); cmd.SetGlobalVector("_Scale", new Vector4((float)(1 / hw), (float)(1 / hh)));
                cmd.DrawProcedural(Matrix4x4.identity, mat, (int)Pass.Glow, MeshTopology.Triangles, 6, glowCount);
            }
            cmd.SetRenderTarget(Final); cmd.ClearRenderTarget(true, true, Color.black);
            cmd.SetGlobalTexture("_Picture", Image); cmd.SetGlobalFloat("_Encode", 0);
            cmd.DrawProcedural(Matrix4x4.identity, mat, (int)Pass.Show, MeshTopology.Triangles, 3);
            if (markCount > 0)
            {
                markBuffer.SetData(marks, 0, 0, markCount);
                cmd.SetGlobalBuffer("_Marks", markBuffer); cmd.SetGlobalVector("_Screen", new Vector4((float)cssW, (float)cssH));
                cmd.DrawProcedural(Matrix4x4.identity, mat, (int)Pass.Dials, MeshTopology.Triangles, 6, markCount);
            }
            Graphics.ExecuteCommandBuffer(cmd);
            Clear();
        }
        // dernière étape, branchée sur la caméra de la scène
        public void Show(CommandBuffer to)
        {
            to.Clear(); to.SetRenderTarget(BuiltinRenderTextureType.CameraTarget); to.SetGlobalTexture("_Picture", Final); to.SetGlobalFloat("_Encode", 1);
            to.DrawProcedural(Matrix4x4.identity, mat, (int)Pass.Show, MeshTopology.Triangles, 3);
        }
        public void Clear() { foreach (var m in meshes) m.Count = 0; glowCount = markCount = 0; }

        // Portrait d'un vrai modèle : la fiche montre toujours le niveau construit. `draw` pousse les instances.
        public Texture2D Portrait(Action draw, double[] box, Look look, int px)
        {
            int S = px * 2;
            const double pitch = .62, yaw = .5;
            Clear(); draw();
            double sp = Math.Sin(pitch), cp = Math.Cos(pitch), sa = Math.Sin(yaw), ca = Math.Cos(yaw);
            V3 R = new V3(ca, 0, sa), U = new V3(-sa * sp, cp, ca * sp), F = new V3(-sa * cp, -sp, ca * cp), c = new V3((box[0] + box[3]) / 2, (box[1] + box[4]) / 2, (box[2] + box[5]) / 2);
            double reach = 0;
            for (int k = 0; k < 8; k++)
            {
                var p = new V3(box[(k & 1) != 0 ? 3 : 0] - c.X, box[(k & 2) != 0 ? 4 : 1] - c.Y, box[(k & 4) != 0 ? 5 : 2] - c.Z);
                reach = Math.Max(reach, Math.Max(Math.Abs(Dot(R, p)), Math.Abs(Dot(U, p))));
            }
            var t = Target(S, S, 32, 1, "Portrait");
            Begin(Ortho(R, U, F, c, reach * .93, reach * .93, -60, 60), Light(c, reach * 1.9));
            cmd.SetRenderTarget(t); cmd.ClearRenderTarget(true, true, Color.clear);
            Scene(F, look, 0);
            Graphics.ExecuteCommandBuffer(cmd);
            Clear();
            var was = RenderTexture.active; RenderTexture.active = t;
            var o = new Texture2D(S, S, TextureFormat.RGBA32, true, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, name = "Portrait" };
            o.ReadPixels(new Rect(0, 0, S, S), 0, 0, false);
            RenderTexture.active = was; t.Release(); UnityEngine.Object.Destroy(t);
            Bleed(o, S);
            o.Apply(true, true);
            return o;
        }
        // Les pixels vides prennent la couleur de leurs voisins, sinon la réduction borde le portrait de noir.
        static void Bleed(Texture2D t, int S)
        {
            var p = t.GetPixels32(); var q = (Color32[])p.Clone();
            long R = 0, G = 0, B = 0, n = 0;
            foreach (var c in p) if (c.a > 0) { R += c.r; G += c.g; B += c.b; n++; }
            if (n == 0) return;
            var mean = new Color32((byte)(R / n), (byte)(G / n), (byte)(B / n), 0);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                if (p[y * S + x].a > 0) continue;
                int r = 0, g = 0, b = 0, k = 0;
                for (int j = Math.Max(0, y - 2); j <= Math.Min(S - 1, y + 2); j++) for (int i = Math.Max(0, x - 2); i <= Math.Min(S - 1, x + 2); i++) { var c = p[j * S + i]; if (c.a > 0) { r += c.r; g += c.g; b += c.b; k++; } }
                q[y * S + x] = k > 0 ? new Color32((byte)(r / k), (byte)(g / k), (byte)(b / k), 0) : mean;
            }
            t.SetPixels32(q);
        }
    }

    // Bibliothèque : chaque maillage est construit à sa première apparition.
    public sealed class Library
    {
        readonly Stage stage;
        readonly Dictionary<(string, int), Batch> cache = new Dictionary<(string, int), Batch>();
        public Library(Stage stage) { this.stage = stage; }
        public Batch Mesh(string name, int arg = 0)
        {
            if (cache.TryGetValue((name, arg), out var b)) return b;
            var kit = Models.Make(name, arg);
            return cache[(name, arg)] = kit.I.Count > 0 ? stage.Mesh(kit) : null;
        }
        public void Push(string name, int arg, in M m, double r = 1, double g = 1, double b = 1, double e = 0) => Mesh(name, arg)?.Push(m, r, g, b, e);
        public void Push(string name, in M m, double r = 1, double g = 1, double b = 1, double e = 0) => Mesh(name)?.Push(m, r, g, b, e);
        public double[] Box(string name, int arg = 0) => Mesh(name, arg)?.Box;
        public void Own(string name, Kit kit)
        {
            if (cache.TryGetValue((name, 0), out var old)) stage.Forget(old);
            cache[(name, 0)] = kit != null && kit.I.Count > 0 ? stage.Mesh(kit) : null;
        }
    }
}
