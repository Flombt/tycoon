// Briques de l'interface : bloc avec ombres dures, floues et rentrées comme en CSS, texte mesuré en em, animations par images clés.
// Les couleurs et les mesures viennent de Hud.uss par des propriétés « --nom ».
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Thock
{
    public static class Css
    {
        public static float Base = 16;                                       // taille du texte : 16, ou 18,24 en « Texte agrandi »
        public static FontAsset[] Faces;                                     // 0 titres, 1 demi-gras, 2 moyen, 3 gras
        public static void Load()
        {
            if (Faces != null) return;
            FontAsset Make(string family, string style) { try { return FontAsset.CreateFontAsset(family, style, 90); } catch (Exception) { return null; } }
            FontAsset round = Make("Arial Rounded MT Bold", "Regular"); const string file = "/System/Library/Fonts/Supplemental/Arial Rounded Bold.ttf";
            if (!round && System.IO.File.Exists(file)) round = FontAsset.CreateFontAsset(file, 0, 90, 14, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
            var demi = Make("Avenir Next", "Demi Bold") ?? Make("Helvetica Neue", "Bold"); var medium = Make("Avenir Next", "Medium") ?? demi; var bold = Make("Avenir Next", "Bold") ?? demi; round = round ? round : bold;
            var plain = Make("Arial", "Bold") ?? Make("Helvetica Neue", "Bold");
            Faces = new[] { round, demi, medium, bold };
            foreach (var f in Faces) { f.fallbackFontAssetTable = new List<FontAsset>(); if (f != demi) f.fallbackFontAssetTable.Add(demi); if (plain) f.fallbackFontAssetTable.Add(plain); }
            string[] names = { "titres", "demi-gras", "moyen", "gras" }; for (int i = 0; i < 4; i++) if (string.IsNullOrEmpty(Faces[i].name)) Faces[i].name = names[i]; if (plain && string.IsNullOrEmpty(plain.name)) plain.name = "secours";
            round.boldStyleSpacing = 0; round.boldStyleWeight = 0.5f;
        }
        public static Color Hex(string s, float a = 1) { ColorUtility.TryParseHtmlString(s, out var c); c.a *= a; return c; }
        public static Color Over(Color under, Color top) { var c = Color.Lerp(under, top, top.a); c.a = Mathf.Max(under.a, top.a); return c; }

        // Courbe de Bézier des transitions CSS
        public static float Bezier(float x1, float y1, float x2, float y2, float x)
        {
            if (x <= 0) return 0; if (x >= 1) return 1; float a = 0, b = 1, t = x;
            for (int i = 0; i < 22; i++) { t = (a + b) / 2; float v = 3 * (1 - t) * (1 - t) * t * x1 + 3 * (1 - t) * t * t * x2 + t * t * t; if (v < x) a = t; else b = t; }
            return 3 * (1 - t) * (1 - t) * t * y1 + 3 * (1 - t) * t * t * y2 + t * t * t;
        }
        public static float Ease(float x) => Bezier(0.25f, 0.1f, 0.25f, 1, x);

        public static void Rounded(Painter2D p, float x, float y, float w, float h, float tl, float tr, float br, float bl)
        {
            float m = Mathf.Min(w, h) / 2; tl = Mathf.Min(tl, m); tr = Mathf.Min(tr, m); br = Mathf.Min(br, m); bl = Mathf.Min(bl, m); const float k = 0.4477f;
            p.BeginPath(); p.MoveTo(new Vector2(x + tl, y)); p.LineTo(new Vector2(x + w - tr, y)); p.BezierCurveTo(new Vector2(x + w - tr * k, y), new Vector2(x + w, y + tr * k), new Vector2(x + w, y + tr));
            p.LineTo(new Vector2(x + w, y + h - br)); p.BezierCurveTo(new Vector2(x + w, y + h - br * k), new Vector2(x + w - br * k, y + h), new Vector2(x + w - br, y + h));
            p.LineTo(new Vector2(x + bl, y + h)); p.BezierCurveTo(new Vector2(x + bl * k, y + h), new Vector2(x, y + h - bl * k), new Vector2(x, y + h - bl));
            p.LineTo(new Vector2(x, y + tl)); p.BezierCurveTo(new Vector2(x, y + tl * k), new Vector2(x + tl * k, y), new Vector2(x + tl, y)); p.ClosePath();
        }

        // Ombre floue : anneaux de sommets dont l'opacité suit la gaussienne d'un « box-shadow »
        public static void Soft(MeshGenerationContext c, float x, float y, float w, float h, float r, float blur, Color col)
        {
            const int RINGS = 9, SEG = 7; int per = 4 * (SEG + 1); float limit = Mathf.Min(w, h) / 2 - 0.5f, sigma = blur / 2;
            var m = c.Allocate(RINGS * per + 1, (RINGS - 1) * per * 6 + per * 3); float z = Vertex.nearZ; Color first = col;
            for (int i = 0; i < RINGS; i++)
            {
                float d = Mathf.Max(-limit, Mathf.Lerp(-blur, blur * 1.1f, i / (RINGS - 1f))), q = Mathf.Max(0.5f, r + d + blur * 0.35f * Mathf.InverseLerp(-blur, blur, d)), hw = w / 2 + d, hh = h / 2 + d; q = Mathf.Min(q, Mathf.Min(hw, hh));
                float a = i == RINGS - 1 ? 0 : 1 / (1 + Mathf.Exp(1.702f * d / sigma)); var tint = col; tint.a *= a; if (i == 0) first = tint;
                for (int k = 0; k < 4; k++) for (int s = 0; s <= SEG; s++)
                    {
                        float t = (k + s / (float)SEG) * Mathf.PI / 2, cx = (k == 0 || k == 3 ? 1 : -1) * (hw - q), cy = (k < 2 ? 1 : -1) * (hh - q);
                        m.SetNextVertex(new Vertex { position = new Vector3(x + w / 2 + cx + Mathf.Cos(t) * q, y + h / 2 + cy + Mathf.Sin(t) * q, z), tint = tint });
                    }
            }
            m.SetNextVertex(new Vertex { position = new Vector3(x + w / 2, y + h / 2, z), tint = first }); int mid = RINGS * per;
            for (int i = 0; i < RINGS - 1; i++) for (int s = 0; s < per; s++) { int a = i * per + s, b = i * per + (s + 1) % per, e = a + per, f = b + per; m.SetNextIndex((ushort)a); m.SetNextIndex((ushort)e); m.SetNextIndex((ushort)f); m.SetNextIndex((ushort)a); m.SetNextIndex((ushort)f); m.SetNextIndex((ushort)b); }
            for (int s = 0; s < per; s++) { m.SetNextIndex((ushort)mid); m.SetNextIndex((ushort)s); m.SetNextIndex((ushort)((s + 1) % per)); }
        }
    }

    // Bloc arrondi avec ses ombres. Tout se règle dans Hud.uss ; le code peut imposer une couleur de fond (fill).
    public class Slab : VisualElement
    {
        static readonly CustomStyleProperty<Color> FILL = new CustomStyleProperty<Color>("--fill"), DROPC = new CustomStyleProperty<Color>("--drop-color"), SOFTC = new CustomStyleProperty<Color>("--soft-color"), INSETC = new CustomStyleProperty<Color>("--inset-color"), RINGC = new CustomStyleProperty<Color>("--ring-color"), SHINE = new CustomStyleProperty<Color>("--shine");
        static readonly CustomStyleProperty<float> DROP = new CustomStyleProperty<float>("--drop"), SOFT = new CustomStyleProperty<float>("--soft"), SOFTY = new CustomStyleProperty<float>("--soft-y"), INSET = new CustomStyleProperty<float>("--inset"), RING = new CustomStyleProperty<float>("--ring"), SPREAD = new CustomStyleProperty<float>("--spread"), ROUND = new CustomStyleProperty<float>("--round");
        Color ufill, udropc, softc, uinsetc, uringc, shine; float drop, soft, softy, inset, ring, round, spread;
        public Color? fill, dropc, glow, insetc, ringc; public float? insetSize, roundSize, softSize, softY; public float bright = 1, glowSize; public bool topOnly; public Action act;   // act : ce que fait la touche Entrée quand l'élément est désigné au clavier
        public Slab(string cls = null) { pickingMode = PickingMode.Ignore; if (cls != null) foreach (var c in cls.Split(' ')) AddToClassList(c); generateVisualContent += Paint; RegisterCallback<CustomStyleResolvedEvent>(Read); }
        void Read(CustomStyleResolvedEvent e)
        {
            Color C(CustomStyleProperty<Color> p) => e.customStyle.TryGetValue(p, out var v) ? v : Color.clear; float F(CustomStyleProperty<float> p) => e.customStyle.TryGetValue(p, out var v) ? v : 0;
            ufill = C(FILL); udropc = C(DROPC); softc = C(SOFTC); uinsetc = C(INSETC); uringc = C(RINGC); shine = C(SHINE); drop = F(DROP); soft = F(SOFT); softy = F(SOFTY); inset = F(INSET); ring = F(RING); round = F(ROUND); spread = F(SPREAD); MarkDirtyRepaint();
        }
        Color Lit(Color c) => bright == 1 ? c : new Color(Mathf.Min(1, c.r * bright), Mathf.Min(1, c.g * bright), Mathf.Min(1, c.b * bright), c.a);
        void Paint(MeshGenerationContext c)
        {
            float w = layout.width, h = layout.height; if (!(w > 0 && h > 0)) return;
            var p = c.painter2D; float r = Mathf.Min(roundSize ?? round, Mathf.Min(w, h) / 2), low = topOnly ? 0 : r; Color f = fill ?? ufill, dc = dropc ?? udropc, ic = insetc ?? uinsetc, rc = ringc ?? uringc; float ins = insetSize ?? inset, sf = softSize ?? soft;
            void Fill(float x, float y, float ww, float hh, float rr, Color col) { if (col.a <= 0) return; p.fillColor = Lit(col); Css.Rounded(p, x, y, ww, hh, rr, rr, topOnly ? 0 : rr, topOnly ? 0 : rr); p.Fill(); }
            if (sf > 0) Css.Soft(c, 0, softY ?? softy, w, h, r, sf, softc);
            if (glow.HasValue && glow.Value.a > 0) Css.Soft(c, 0, 0, w, h, r, glowSize, glow.Value);
            if (spread > 0) Fill(-spread, drop - spread, w + 2 * spread, h + 2 * spread, r + spread, dc);
            if (ring > 0) Fill(-ring, -ring, w + 2 * ring, h + 2 * ring, r + ring, rc);
            if (drop > 0 && spread <= 0) Fill(0, drop, w, h, r, dc);
            if (ins > 0) { Fill(0, 0, w, h, r, Css.Over(f, ic)); if (shine.a > 0) { Fill(0, 0, w, h - ins, r, Css.Over(f, shine)); Fill(0, 2, w, h - ins - 2, r, f); } else Fill(0, 0, w, h - ins, r, f); }
            else Fill(0, 0, w, h, r, f);
        }
    }

    // Texte : taille en em (« --em »), hauteur de ligne en em (« --lh »), graisse (« --face »).
    public sealed class Txt : UnityEngine.UIElements.TextElement
    {
        static readonly CustomStyleProperty<float> EM = new CustomStyleProperty<float>("--em"), LH = new CustomStyleProperty<float>("--lh"), FACE = new CustomStyleProperty<float>("--face"), PX = new CustomStyleProperty<float>("--px");
        public float size = 16, lh; float em = 1, px, own; string raw = ""; bool flow;
        public Txt(string text = "", string cls = null, bool flow = false) { this.flow = flow; pickingMode = PickingMode.Ignore; enableRichText = flow; if (cls != null) foreach (var c in cls.Split(' ')) AddToClassList(c); style.whiteSpace = flow ? WhiteSpace.Normal : WhiteSpace.NoWrap; AddToClassList(flow ? "txt-flow" : "txt"); RegisterCallback<CustomStyleResolvedEvent>(Read); style.unityFontDefinition = new StyleFontDefinition(Css.Faces[1]); Fit(); Say(text); }
        // Unity rapproche trop « r. » et « v. » : le point disparaît sous la lettre. Un joint invisible sépare la paire.
        static readonly System.Text.RegularExpressions.Regex PAIR = new System.Text.RegularExpressions.Regex("(?<=[rvyfTVYPF])(?=[.,])");
        public void Say(string t) { if (raw == t && text.Length > 0) return; raw = t; t = PAIR.Replace(t, "\u2060"); text = flow && lh > 0 ? "<line-height=" + lh.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "em>" + t : t; }
        void Read(CustomStyleResolvedEvent e)
        {
            float F(CustomStyleProperty<float> p, float d) => e.customStyle.TryGetValue(p, out var v) ? v : d;
            em = F(EM, 1); px = F(PX, 0); lh = F(LH, 0); int face = (int)F(FACE, 1); Fit(); style.unityFontDefinition = new StyleFontDefinition(Css.Faces[face]); style.unityFontStyleAndWeight = face == 0 ? FontStyle.Bold : FontStyle.Normal;
            if (flow && lh > 0) { string t = raw; raw = null; Say(t); }
        }
        public void Refit() => Fit();
        public void Pixels(float v) { own = v; Fit(); }
        void Fit() { size = own > 0 ? own : px > 0 ? px : em * Css.Base; style.fontSize = size; if (!flow && lh > 0) style.height = lh * size; }
    }

    // Animations de style.css : chaque pas est interpolé avec la courbe « ease », comme les images clés du navigateur.
    public struct Pose { public float at, x, y, s, r, o, b; public Pose(float at, float x = 0, float y = 0, float s = 1, float r = 0, float o = 1, float b = 1) { this.at = at; this.x = x; this.y = y; this.s = s; this.r = r; this.o = o; this.b = b; } }
    public sealed class Anims
    {
        sealed class Run { public VisualElement e; public Pose[] k; public float t, d; public bool loop, linear; public Func<float, float> curve; }
        readonly List<Run> runs = new List<Run>(); public Func<bool> calm = () => false;
        public static readonly Pose[] BUMP = { new Pose(0), new Pose(0.4f, 0, 0, 1.32f, -7), new Pose(1) }, HOP = { new Pose(0), new Pose(0.35f, 0, -9, 1.06f), new Pose(1) }, TICK = { new Pose(0), new Pose(0.4f, 0, 0, 1.22f), new Pose(1) },
            PAY = { new Pose(0), new Pose(0.3f, 0, 5, 0.97f, 0, 1, 1.35f), new Pose(1) }, NO = { new Pose(0), new Pose(0.25f, -5), new Pose(0.5f, 5), new Pose(0.75f, -5), new Pose(1) }, POP = { new Pose(0, 0, 0, 0.82f, 0, 0), new Pose(1) },
            SHAKE = { new Pose(0), new Pose(0.5f, 3, 0, 1, 1.4f), new Pose(1) }, LAND = { new Pose(0, 0, 0, 0.35f), new Pose(1) }, TYPE = { new Pose(0), new Pose(0.04f, 0, 9, 0.97f), new Pose(0.09f), new Pose(1) }, TURN = { new Pose(0), new Pose(1, 0, 0, 1, 360) };
        public void Play(VisualElement e, Pose[] k, float seconds, bool loop = false, float delay = 0, Func<float, float> curve = null, bool linear = false)
        {
            Stop(e); if (calm()) { if (loop) return; seconds = 0.01f; }
            var r = new Run { e = e, k = k, d = seconds, loop = loop, t = -delay, curve = curve, linear = linear }; runs.Add(r); if (delay <= 0) Set(r, 0);
        }
        public void Stop(VisualElement e) { for (int i = runs.Count - 1; i >= 0; i--) if (runs[i].e == e) { Clear(runs[i]); runs.RemoveAt(i); } }
        static void Clear(Run r) { var s = r.e.style; s.translate = StyleKeyword.Null; s.scale = StyleKeyword.Null; s.rotate = StyleKeyword.Null; foreach (var p in r.k) if (p.o != 1) { s.opacity = StyleKeyword.Null; break; } if (r.e is Slab b && b.bright != 1) { b.bright = 1; b.MarkDirtyRepaint(); } }
        void Set(Run r, float t)
        {
            int i = 0; while (i < r.k.Length - 2 && t >= r.k[i + 1].at) i++; Pose a = r.k[i], b = r.k[i + 1]; float q = Mathf.Clamp01((t - a.at) / (b.at - a.at)); q = r.linear ? q : r.curve != null ? r.curve(q) : Css.Ease(q);
            float L(float x, float y) => x + (y - x) * q; var s = r.e.style; s.translate = new Translate(L(a.x, b.x), L(a.y, b.y)); float z = L(a.s, b.s); s.scale = new Scale(new Vector2(z, z)); if (a.r != 0 || b.r != 0) s.rotate = new Rotate(L(a.r, b.r)); if (a.o != 1 || b.o != 1) s.opacity = Mathf.Clamp01(L(a.o, b.o));
            if ((a.b != 1 || b.b != 1) && r.e is Slab sl) { sl.bright = L(a.b, b.b); sl.MarkDirtyRepaint(); }
        }
        public void Tick(float dt)
        {
            for (int i = 0; i < runs.Count; i++)
            {
                var r = runs[i]; r.t += dt; if (r.t < 0) continue;
                if (r.e.panel == null || !r.loop && r.t >= r.d) { Clear(r); runs.RemoveAt(i--); continue; }
                Set(r, r.t % r.d / r.d);
            }
        }
    }
}
