// Lettres du clavier : une planche 8 × 8 dessinée au démarrage avec la police du système (Renderer.glyphs dans js/view/gl.js).
using UnityEngine;
using UnityEngine.Rendering;

namespace Thock
{
    public static class Glyphs
    {
        const int S = 128; const float MIDDLE = 0.276f;                 // écart entre « middle » et la ligne de base, mesuré dans le navigateur
        public static RenderTexture Sheet(string[] labels)
        {
            var font = Font.CreateDynamicFontFromOSFont(new[] { "Arial Rounded MT Bold", "Avenir Next", "Apple Symbols", "Arial Unicode MS" }, 62);
            var sheet = new RenderTexture(new RenderTextureDescriptor(S * 8, S * 8, RenderTextureFormat.R8, 0) { useMipMap = true, autoGenerateMips = false, sRGB = false }) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, name = "Lettres" }; sheet.Create();
            int Px(string t) => t.Length > 3 ? 27 : t.Length > 1 ? 36 : 62;
            foreach (var t in labels) font.RequestCharactersInTexture(t, Px(t), FontStyle.Bold);
            var pos = new System.Collections.Generic.List<Vector3>(); var uv = new System.Collections.Generic.List<Vector2>(); var tri = new System.Collections.Generic.List<int>();
            for (int i = 0; i < labels.Length; i++)
            {
                if (labels[i] == "⌫") continue;
                int px = Px(labels[i]); float w = 0; foreach (char c in labels[i]) if (font.GetCharacterInfo(c, out var m, px, FontStyle.Bold)) w += m.advance;
                float x = (i % 8 + 0.5f) * S - w / 2, y = (i / 8 + 0.52f) * S + px * MIDDLE;
                foreach (char c in labels[i])
                {
                    if (!font.GetCharacterInfo(c, out var g, px, FontStyle.Bold)) continue; int n = pos.Count;
                    pos.Add(new Vector3(x + g.minX, y - g.minY)); uv.Add(g.uvBottomLeft); pos.Add(new Vector3(x + g.minX, y - g.maxY)); uv.Add(g.uvTopLeft); pos.Add(new Vector3(x + g.maxX, y - g.maxY)); uv.Add(g.uvTopRight); pos.Add(new Vector3(x + g.maxX, y - g.minY)); uv.Add(g.uvBottomRight);
                    tri.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 }); x += g.advance;
                }
            }
            var solid = new System.Collections.Generic.List<Vector3>(); var fan = new System.Collections.Generic.List<int>();
            // « ⌫ » est tracé : le signe des polices est trop maigre à cette taille
            int erase = System.Array.IndexOf(labels, "⌫"); if (erase >= 0)
            {
                float cx = (erase % 8 + 0.5f) * S, cy = (erase / 8 + 0.52f) * S; const float R = 4.5f; Vector2 V(float a, float b) => new Vector2(cx + a, cy + b);
                void Line(Vector2 a, Vector2 b)
                {
                    var side = new Vector2(a.y - b.y, b.x - a.x).normalized * R; int k = solid.Count; solid.Add(a + side); solid.Add(b + side); solid.Add(b - side); solid.Add(a - side); fan.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
                    foreach (var c in new[] { a, b }) { k = solid.Count; solid.Add(c); for (int i = 0; i < 16; i++) solid.Add(c + new Vector2(Mathf.Cos(i * Mathf.PI / 8), Mathf.Sin(i * Mathf.PI / 8)) * R); for (int i = 0; i < 16; i++) fan.AddRange(new[] { k, k + 1 + i, k + 1 + (i + 1) % 16 }); }
                }
                var edge = new[] { V(-36, 0), V(-14, -23), V(34, -23), V(34, 23), V(-14, 23) }; for (int i = 0; i < 5; i++) Line(edge[i], edge[(i + 1) % 5]); Line(V(1, -9), V(19, 9)); Line(V(19, -9), V(1, 9));
            }
            var plain = new Mesh(); plain.SetVertices(solid); plain.SetUVs(0, new Vector2[solid.Count]); plain.SetTriangles(fan, 0); var white = new Material(Resources.Load<Shader>("Lettre")) { mainTexture = Texture2D.whiteTexture };
            var mesh = new Mesh(); mesh.SetVertices(pos); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
            var mat = new Material(Resources.Load<Shader>("Lettre")) { mainTexture = font.material.mainTexture };
            using (var cmd = new CommandBuffer()) { cmd.SetRenderTarget(sheet); cmd.ClearRenderTarget(false, true, Color.black); cmd.DrawMesh(mesh, Matrix4x4.identity, mat); if (solid.Count > 0) cmd.DrawMesh(plain, Matrix4x4.identity, white); cmd.GenerateMips(sheet); Graphics.ExecuteCommandBuffer(cmd); }
            Object.Destroy(mesh); Object.Destroy(mat); Object.Destroy(plain); Object.Destroy(white); return sheet;
        }
    }
}
