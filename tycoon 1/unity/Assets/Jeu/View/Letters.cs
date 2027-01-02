// La police du jeu et les lettres des enseignes. Le web demande « Avenir Next » au système : ici aussi, avec les mêmes graisses.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;

namespace Usine
{
    public static class Fonts
    {
        static readonly Dictionary<int, FontAsset> made = new Dictionary<int, FontAsset>();
        public static string Family { get; private set; } = "";

        // 600 : texte courant ; 700 ; 800 et 900 : la graisse la plus forte.
        public static FontAsset Weight(int w)
        {
            w = w >= 800 ? 800 : w >= 700 ? 700 : 600;
            if (!made.TryGetValue(w, out var f)) { made[w] = f = Make(w); if (w == 600) f.fontWeightTable[7].regularTypeface = Weight(800); }      // <b> dans une phrase
            return f;
        }
        // Largeur d'un texte sur une ligne, pour une lettre de « size » points.
        public static float Measure(string text, int w, float size)
        {
            var f = Weight(w); f.TryAddCharacters(text); float k = 0;
            foreach (char c in text) if (f.characterLookupTable.TryGetValue(c, out var q)) k += q.glyph.metrics.horizontalAdvance;
            return k * size / f.faceInfo.pointSize;
        }
        public static FontAsset Make(int w)
        {
            string style = w >= 800 ? "Heavy" : w >= 700 ? "Bold" : "Demi Bold";
            foreach (var (family, face) in new[] { ("Avenir Next", style), ("Nunito", w >= 800 ? "ExtraBold" : w >= 700 ? "Bold" : "SemiBold"), ("Trebuchet MS", "Bold"), ("Helvetica Neue", "Bold"), ("Arial", "Bold") })
            {
                FontAsset f = null;
                try { f = FontAsset.CreateFontAsset(family, face, 90); } catch (Exception e) { Debug.Log("Police " + family + " " + face + " : " + e.Message); }
                if (f == null) continue;
                f.name = family + " " + face; f.hideFlags = HideFlags.HideAndDontSave; Family = family;
                return f;
            }
            throw new InvalidOperationException("Aucune police utilisable sur cet ordinateur.");
        }
    }

    // Enseignes : un maillage de lettres posé dans le monde, en champ de distance.
    public sealed class Letters
    {
        const float Cell = 64;                                   // hauteur utile d'un mot, en pixels, sur le web
        readonly FontAsset font = Fonts.Make(900);
        readonly List<Vector3> v = new List<Vector3>(); readonly List<Vector2> u = new List<Vector2>(); readonly List<Color> c = new List<Color>(); readonly List<int> i = new List<int>();
        public Texture Atlas => font.atlasTexture;

        public void Begin() { v.Clear(); u.Clear(); c.Clear(); i.Clear(); }
        public float fit = 1;                                    // 1, ou moins quand le mot a dû rétrécir pour tenir en largeur
        public void Write(string text, Color color, double x, double y, double z, double width, double height)
        {
            font.TryAddCharacters(text);
            float unit = 1f / font.faceInfo.pointSize, advance = 0;                     // tout est ramené à une lettre d'un pixel de haut
            foreach (char k in text) if (font.characterLookupTable.TryGetValue(k, out var q)) advance += q.glyph.metrics.horizontalAdvance * unit;
            float size = 54; while (size > 1 && advance * size > 500) size--;
            float w = advance * size + 12, h = (float)height * 1.32f, l = h * w / Cell;
            fit = l > width ? (float)width / l : 1; h *= fit;
            float px = h / Cell, k0 = size * unit * px, pen = (float)x - advance * size * px / 2, bottom = (float)y - (4 + .317f * size) * px;
            int pad = font.atlasPadding; float aw = font.atlasWidth, ah = font.atlasHeight;
            foreach (char k in text)
            {
                if (!font.characterLookupTable.TryGetValue(k, out var q)) continue;
                var g = q.glyph; var m = g.metrics; var r = g.glyphRect;
                if (r.width > 0)
                {
                    float x0 = pen + (m.horizontalBearingX - pad) * k0, x1 = x0 + (r.width + pad * 2) * k0, y1 = bottom + (m.horizontalBearingY + pad) * k0, y0 = y1 - (r.height + pad * 2) * k0;
                    float u0 = (r.x - pad) / aw, u1 = (r.x + r.width + pad) / aw, v0 = (r.y - pad) / ah, v1 = (r.y + r.height + pad) / ah;
                    int n = v.Count;
                    v.Add(new Vector3(x0, y0, (float)z)); v.Add(new Vector3(x1, y0, (float)z)); v.Add(new Vector3(x1, y1, (float)z)); v.Add(new Vector3(x0, y1, (float)z));
                    u.Add(new Vector2(u0, v0)); u.Add(new Vector2(u1, v0)); u.Add(new Vector2(u1, v1)); u.Add(new Vector2(u0, v1));
                    for (int e = 0; e < 4; e++) c.Add(color);
                    i.Add(n); i.Add(n + 1); i.Add(n + 2); i.Add(n); i.Add(n + 2); i.Add(n + 3);
                }
                pen += m.horizontalAdvance * k0;
            }
        }
        public Mesh End()
        {
            var mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(v); mesh.SetUVs(0, u); mesh.SetColors(c); mesh.SetTriangles(i, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000);
            return mesh;
        }
    }
}
