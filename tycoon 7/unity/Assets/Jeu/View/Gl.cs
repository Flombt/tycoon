// Moteur de rendu : tampons de sommets et d'instances, ombre portée, halos, planche des enseignes. Port de js/view/gl.js.
// La ville est dessinée dans une image à part, au grain voulu, puis posée derrière l'interface.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace ClesEnMain
{
    public sealed class Gl : Rendu, IDisposable
    {
        const int OMBRE = 2048;
        sealed class Tampons { public GraphicsBuffer sommets, indices; public int n; public readonly MaterialPropertyBlock bloc = new MaterialPropertyBlock(); }

        readonly Material ville, lettres; readonly CommandBuffer cmd = new CommandBuffer { name = "Ville" };
        GraphicsBuffer instances, tamponHalos; Instance[] f = new Instance[4096]; Halo[] h = new Halo[64]; RenderTexture carte, signes; Font ronde, serif;
        public RenderTexture Image { get; private set; }
        public int dessins, tris, n;

        public Gl(Shader ville, Shader enseigne)
        {
            this.ville = new Material(ville) { hideFlags = HideFlags.HideAndDontSave }; lettres = new Material(enseigne) { hideFlags = HideFlags.HideAndDontSave };
            carte = new RenderTexture(OMBRE, OMBRE, 24, RenderTextureFormat.Shadowmap) { name = "Ombre", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; carte.Create();
            signes = new RenderTexture(1024, 1024, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { name = "Enseignes", useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, anisoLevel = 4, wrapMode = TextureWrapMode.Clamp }; signes.Create();
            Instancier(4096);
        }
        void Instancier(int k) { instances?.Dispose(); instances = new GraphicsBuffer(GraphicsBuffer.Target.Structured, k, Marshal.SizeOf<Instance>()); }
        public void Taille(int w, int hauteur)
        {
            w = Math.Max(16, w); hauteur = Math.Max(16, hauteur); if (Image != null && Image.width == w && Image.height == hauteur) return;
            if (Image != null) { Image.Release(); UnityEngine.Object.Destroy(Image); }
            Image = new RenderTexture(w, hauteur, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { name = "Ville", antiAliasing = 4, filterMode = FilterMode.Bilinear }; Image.Create();
        }
        protected override void Charger(Maillage m)
        {
            var t = new Tampons { n = m.forme.i.Count }; var o = m.forme.octets();
            t.sommets = new GraphicsBuffer(GraphicsBuffer.Target.Structured, o.Length / 32, 32); t.sommets.SetData(o);
            // sans `UsageFlags.None`, un tampon d'indices se verrouille et peut figer le jeu au premier envoi (Metal)
            t.indices = new GraphicsBuffer(GraphicsBuffer.Target.Index, GraphicsBuffer.UsageFlags.None, t.n, 4); t.indices.SetData(m.forme.i.ToArray());
            t.bloc.SetBuffer("_Sommets", t.sommets); m.carte = t; m.forme = null;
        }
        protected override void Liberer(Maillage m) { var t = (Tampons)m.carte; t.sommets.Dispose(); t.indices.Dispose(); }
        public void Dispose()
        {
            foreach (var m in lots) Liberer(m); lots.Clear(); instances?.Dispose(); tamponHalos?.Dispose(); cmd.Dispose();
            foreach (var r in new[] { carte, signes, Image }) if (r != null) { r.Release(); UnityEngine.Object.Destroy(r); }
        }

        static Matrix4x4 Matrice(double[] v) { var m = new Matrix4x4(); for (int c = 0; c < 4; c++) for (int l = 0; l < 4; l++) m[l, c] = (float)v[c * 4 + l]; return m; }
        static Vector4 V(double[] v) => new Vector4((float)v[0], (float)v[1], (float)v[2], 0);
        static double Point(double[] a, double[] b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];

        public override void Finir(CameraRig cam, Lumiere lum)
        {
            n = 0; foreach (var m in lots) n += m.lot.Count;
            if (n > f.Length) { f = new Instance[n * 7 / 5]; Instancier(f.Length); }
            int k = 0; foreach (var m in lots) { ((Tampons)m.carte).bloc.SetInteger("_Debut", k); m.lot.CopyTo(f, k); k += m.lot.Count; }
            instances.SetData(f, 0, 0, n); dessins = tris = 0;

            // l'ombre suit la vue, calée sur ses texels pour ne pas scintiller
            double[] L = lum.soleil, d = CameraRig.Unit(CameraRig.Croix(new double[] { 0, 1, 0 }, L)), u = CameraRig.Croix(L, d), c = { cam.x, 0, cam.z };
            double r = cam.rayon, pas = 2 * r / OMBRE, a = Js.Round(Point(d, c) / pas) * pas, b = Js.Round(Point(u, c) / pas) * pas, e = Point(L, c); var centre = new double[3];
            for (int i = 0; i < 3; i++) centre[i] = d[i] * a + u[i] * b + L[i] * e;
            var ombre = Matrice(CameraRig.Orthographique(d, u, L, centre, r, r, r + 60));

            cmd.Clear();
            cmd.SetGlobalBuffer("_Instances", instances); cmd.SetGlobalTexture("_Signes", signes);
            cmd.SetGlobalMatrix("_Vp", GL.GetGPUProjectionMatrix(Matrice(cam.vp), true)); cmd.SetGlobalMatrix("_VpOmbre", GL.GetGPUProjectionMatrix(ombre, true)); cmd.SetGlobalMatrix("_Ombre", ombre);
            cmd.SetGlobalFloat("_Temps", (float)lum.t); cmd.SetGlobalFloat("_Nuit", (float)lum.nuit); cmd.SetGlobalFloat("_Force", (float)lum.force);
            cmd.SetGlobalVector("_Marque", V(lum.marque)); cmd.SetGlobalVector("_Feuille", V(lum.feuille)); cmd.SetGlobalVector("_Soleil", V(lum.soleil)); cmd.SetGlobalVector("_Oeil", V(lum.oeil));
            cmd.SetGlobalVector("_Lumiere", V(lum.lumiere)); cmd.SetGlobalVector("_Ciel", V(lum.ciel)); cmd.SetGlobalVector("_Sol", V(lum.sol));

            cmd.SetRenderTarget(carte); cmd.ClearRenderTarget(true, false, Color.clear); Passe(1, true);
            cmd.SetGlobalTexture("_Carte", carte);
            cmd.SetRenderTarget(Image); cmd.ClearRenderTarget(true, true, new Color((float)lum.fond[0], (float)lum.fond[1], (float)lum.fond[2], 1)); Passe(0, false);
            if (lum.nuit > .02 && halos.Count > 0)
            {
                if (tamponHalos == null || halos.Count > h.Length || tamponHalos.count < h.Length) { h = new Halo[Math.Max(h.Length, halos.Count * 7 / 5)]; tamponHalos?.Dispose(); tamponHalos = new GraphicsBuffer(GraphicsBuffer.Target.Structured, h.Length, Marshal.SizeOf<Halo>()); }
                halos.CopyTo(h); tamponHalos.SetData(h, 0, 0, halos.Count); cmd.SetGlobalBuffer("_Halos", tamponHalos);
                cmd.DrawProcedural(Matrix4x4.identity, ville, 2, MeshTopology.Triangles, 6, halos.Count);
            }
            Graphics.ExecuteCommandBuffer(cmd);
        }
        void Passe(int passe, bool ombre)
        {
            foreach (var m in lots)
            {
                if (m.lot.Count == 0 || ombre && m.sansOmbre) continue; var t = (Tampons)m.carte;
                cmd.DrawProcedural(t.indices, Matrix4x4.identity, ville, passe, MeshTopology.Triangles, t.n, m.lot.Count, t.bloc); dessins++; tris += t.n / 3 * m.lot.Count;
            }
        }

        // ------------------------------------------------------------------ enseignes
        struct Bloc { public string cle, texte, bord; public Color fond, encre; public int corps; public bool serif; }
        static Color C(string hex) { Rvb c = hex; return new Color((float)(c.r / 255), (float)(c.v / 255), (float)(c.b / 255), 1); }
        string nom = "", marque = "#e8503a";
        public override void Texte(string n, string m) { nom = n; marque = m; Enseignes(); }
        public void Enseignes()
        {
            if (ronde == null)
            {
                ronde = Font.CreateDynamicFontFromOSFont(new[] { "Arial Rounded MT Bold", "Avenir Next", "Arial" }, 92); serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman" }, 74);
                Font.textureRebuilt += q => { if (q == ronde || q == serif) refaire = true; };
            }
            var blocs = new List<Bloc>();
            void B(string cle, string fond, string encre, string texte, int corps, bool s = false, string bord = null) => blocs.Add(new Bloc { cle = cle, fond = C(fond), encre = C(encre), texte = texte, corps = corps, serif = s, bord = bord });
            B("enseigne", "#fffaf0", marque, string.IsNullOrEmpty(nom) ? "Clés en Main" : nom, 92);
            B("vendre", "#fffaf0", marque, "À VENDRE", 104, false, marque); B("vendu", "#1f9d63", "#ffffff", "VENDU", 118, false, "#bdf0d2");
            B("notaire", "#24344c", "#f6cf73", "NOTAIRE", 74, true); B("garage", marque, "#ffffff", "GARAGE", 78);
            B("lilas", "#6d4a94", "#fff3da", "LES LILAS", 74, true); B("horizon", "#14364c", "#c9f3ff", "HORIZON", 80);
            B("parking", "#2166c4", "#ffffff", "P", 132); B("demenage", "#f4b63f", "#5a3410", "DÉMÉNAGEMENTS", 62);
            B("tele", "#ffffff", "#d23a4b", "TV 7", 84); B("car", "#fff6de", "#0e7f86", "PORTES OUVERTES", 68); B("manufacture", "#7c3f2c", "#ffe9c8", "LA MANUFACTURE", 66, true);
            // toutes les lettres d'abord : la planche d'une police peut être refaite en cours de route
            for (int essai = 0; essai < 3; essai++) { refaire = false; foreach (var b in blocs) (b.serif ? serif : ronde).RequestCharactersInTexture(b.texte, b.corps, FontStyle.Bold); if (!refaire) break; }
            var avant = RenderTexture.active; Graphics.SetRenderTarget(signes); GL.Clear(false, true, Color.clear);
            GL.PushMatrix(); GL.LoadPixelMatrix(0, 1024, 1024, 0);
            foreach (var b in blocs)
            {
                var r = Modeles.REG[b.cle]; float x = (float)r[0], y = (float)r[1], w = (float)r[2], hb = (float)r[3];
                lettres.SetFloat("_Lettres", 0); lettres.SetPass(0); GL.Begin(GL.QUADS); GL.Color(b.fond); Rect(x, y, w, hb);
                if (b.bord != null) { GL.Color(C(b.bord)); Rect(x + 6, y + 6, w - 12, 12); Rect(x + 6, y + hb - 18, w - 12, 12); Rect(x + 6, y + 6, 12, hb - 12); Rect(x + w - 18, y + 6, 12, hb - 12); }
                GL.End();
                var p = b.serif ? serif : ronde; float l = 0; foreach (char c in b.texte) if (p.GetCharacterInfo(c, out var i, b.corps, FontStyle.Bold)) l += i.advance;
                float e = Math.Min(1, (w - 56) / Math.Max(1, l)), px = x + w / 2 - l * e / 2, py = y + hb / 2 + 5 + b.corps * (b.serif ? .30f : .325f);
                lettres.SetFloat("_Lettres", 1); lettres.mainTexture = p.material.mainTexture; lettres.SetPass(0); GL.Begin(GL.QUADS); GL.Color(b.encre);
                foreach (char c in b.texte)
                {
                    if (!p.GetCharacterInfo(c, out var i, b.corps, FontStyle.Bold)) continue; float x0 = px + i.minX * e, x1 = px + i.maxX * e, y0 = py - i.maxY, y1 = py - i.minY; px += i.advance * e;
                    GL.TexCoord(i.uvTopLeft); GL.Vertex3(x0, y0, 0); GL.TexCoord(i.uvTopRight); GL.Vertex3(x1, y0, 0); GL.TexCoord(i.uvBottomRight); GL.Vertex3(x1, y1, 0); GL.TexCoord(i.uvBottomLeft); GL.Vertex3(x0, y1, 0);
                }
                GL.End();
            }
            GL.PopMatrix(); RenderTexture.active = avant; signes.GenerateMips();
        }
        bool refaire;
        static void Rect(float x, float y, float w, float h) { GL.Vertex3(x, y, 0); GL.Vertex3(x + w, y, 0); GL.Vertex3(x + w, y + h, 0); GL.Vertex3(x, y + h, 0); }
        public RenderTexture Signes => signes;
    }
}
