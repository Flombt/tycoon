// Pictogrammes : les mêmes tracés SVG que js/ui/hud.js, lus et dessinés par Unity (cercles, rectangles, chemins).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;

namespace Thock
{
    public static class Icons
    {
        public static readonly Dictionary<string, string> I = new Dictionary<string, string>
        {
            ["coin"] = "<circle cx=\"12\" cy=\"13\" r=\"10\" fill=\"#c67d0d\"/><circle cx=\"12\" cy=\"11.6\" r=\"10\" fill=\"#ffce3a\"/><circle cx=\"12\" cy=\"11.6\" r=\"7\" fill=\"#f3ab1c\"/><rect x=\"8.4\" y=\"8\" width=\"7.2\" height=\"7.2\" rx=\"2\" fill=\"#fff0a8\"/>",
            ["gem"] = "<path d=\"M12 22 2 9.5 6.5 3h11L22 9.5z\" fill=\"#1fb9cf\" stroke=\"#0d5b78\" stroke-width=\"1.6\" stroke-linejoin=\"round\"/><path d=\"m7 4.5-3 4.6h6z\" fill=\"#a9f3f7\"/><path d=\"M8.5 9.5h7L12 19z\" fill=\"#5fe0ea\"/>",
            ["plate"] = "<rect x=\"2\" y=\"6\" width=\"20\" height=\"13\" rx=\"3\" fill=\"#b97a12\"/><rect x=\"2\" y=\"4\" width=\"20\" height=\"13\" rx=\"3\" fill=\"#ffd257\"/><path d=\"M5 8h3v3H5zm5 0h3v3h-3zm5 0h4v3h-4zM5 12.5h14v2H5z\" fill=\"#c98b1c\"/>",
            ["usine"] = "<path d=\"M3 21V10l5 3v-3l5 3V4h4l1 9h3v8z\" fill=\"currentColor\"/>",
            ["kits"] = "<rect x=\"3\" y=\"4\" width=\"8\" height=\"8\" rx=\"2.2\" fill=\"currentColor\"/><rect x=\"13\" y=\"4\" width=\"8\" height=\"8\" rx=\"2.2\" fill=\"currentColor\" opacity=\".6\"/><rect x=\"3\" y=\"14\" width=\"18\" height=\"6.5\" rx=\"2.2\" fill=\"currentColor\"/>",
            ["buts"] = "<path d=\"M6 3h12v2h3v3a4 4 0 0 1-4 4 5 5 0 0 1-4 3v2h3v4H8v-4h3v-2a5 5 0 0 1-4-3 4 4 0 0 1-4-4V5h3z\" fill=\"currentColor\"/>",
            ["gen"] = "<path d=\"M12 3a9 9 0 0 1 8.5 6H22l-3.5 4.5L15 9h2.3A6 6 0 0 0 6.6 9.3L4 8a9 9 0 0 1 8-5zm0 18a9 9 0 0 1-8.5-6H2l3.500-4.500L9 15H6.700a6 6 0 0 0 10.700-.3L20 16a9 9 0 0 1-8 5z\" fill=\"currentColor\"/>",
            ["regl"] = "<path d=\"M4 6h9M17 6h3M4 12h3M11 12h9M4 18h9M17 18h3\" stroke=\"currentColor\" stroke-width=\"2.6\" stroke-linecap=\"round\"/><circle cx=\"15\" cy=\"6\" r=\"2.4\" fill=\"currentColor\"/><circle cx=\"9\" cy=\"12\" r=\"2.4\" fill=\"currentColor\"/><circle cx=\"15\" cy=\"18\" r=\"2.4\" fill=\"currentColor\"/>",
            ["croix"] = "<path d=\"m6 6 12 12M18 6 6 18\" stroke=\"currentColor\" stroke-width=\"3\" stroke-linecap=\"round\"/>",
            ["cible"] = "<circle cx=\"12\" cy=\"12\" r=\"6\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2.4\"/><path d=\"M12 2v5M12 17v5M2 12h5M17 12h5\" stroke=\"currentColor\" stroke-width=\"2.4\" stroke-linecap=\"round\"/>",
            ["lock"] = "<path d=\"M7 10V8a5 5 0 0 1 10 0v2h1.500v11h-13V10zm2.600 0h4.800V8a2.400 2.400 0 0 0-4.800 0z\" fill=\"currentColor\"/>"
        };
        // Pictogrammes des machines, dessinés sur une touche
        public static readonly Dictionary<string, string> P = new Dictionary<string, string>
        {
            ["moule"] = "<path d=\"M4 9h16v3H4zM7 12h10l-2 4H9zM10 17h4v4h-4zM8 3h8l1 5H7z\"/>",
            ["circuit"] = "<path d=\"M7 7h10v10H7zM9 3v4M15 3v4M9 17v4M15 17v4M3 9h4M3 15h4M17 9h4M17 15h4\" stroke=\"currentColor\" stroke-width=\"2.200\" fill=\"none\"/><path d=\"M10 10h4v4h-4z\"/>",
            ["mousse"] = "<rect x=\"3\" y=\"4\" width=\"18\" height=\"4.500\" rx=\"2.200\"/><rect x=\"3\" y=\"10\" width=\"18\" height=\"4.500\" rx=\"2.200\" opacity=\".65\"/><rect x=\"3\" y=\"16\" width=\"18\" height=\"4.500\" rx=\"2.200\"/>",
            ["switch"] = "<path d=\"M10 3h4v3h3v4H7V6h3z\"/><path d=\"M5 11h14v7H5zM7.500 18h2v3h-2zM14.500 18h2v3h-2z\"/>",
            ["keycap"] = "<path d=\"M7 4h10l4 15a1.500 1.500 0 0 1-1.500 1.500h-15A1.500 1.500 0 0 1 3 19z\"/><path d=\"M8.800 6.500h6.400l1.300 8h-9z\" fill=\"#26343b\" opacity=\".4\"/>",
            ["rgb"] = "<path d=\"M4 20v-7a8 8 0 0 1 16 0v7h-3v-7a5 5 0 0 0-10 0v7z\"/><circle cx=\"12\" cy=\"17\" r=\"2.500\"/>",
            ["test"] = "<path d=\"m4 13 5 5L20 6\" stroke=\"currentColor\" stroke-width=\"4\" fill=\"none\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>",
            ["colis"] = "<path d=\"M3 9h18v12H3zM2 5h20v3.500H2z\"/><path d=\"M10 5h4v16h-4z\" fill=\"#26343b\" opacity=\".45\"/>",
            ["cadence"] = "<path d=\"M13 2 4 14h7l-1 8 9-12h-7z\"/>",
            ["model"] = "<path d=\"M2 6h20v12H2z\"/><path d=\"M4.500 8.500h2.500V11H4.500zM8.500 8.500H11V11H8.500zM12.500 8.500H15V11h-2.500zM16.500 8.500h3V11h-3zM4.500 13h15v2.500h-15z\" fill=\"#26343b\" opacity=\".6\"/>",
            ["halls"] = "<path d=\"M2 21V9l5-4 5 4v12zM13 21V9.500L17.500 6 22 9.500V21z\"/><path d=\"M5 14h4v7H5zM15.500 14h4v7h-4z\" fill=\"#26343b\" opacity=\".5\"/>",
            ["vers"] = "<path d=\"M3 12h17M13.500 5.500 20 12l-6.500 6.500\" stroke=\"currentColor\" stroke-width=\"3\" fill=\"none\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>"
        };
        public static readonly Color[] TINTS = Array.ConvertAll(new[] { "#ef6a3a", "#35a36c", "#e87aa0", "#4f86dc", "#e2a51c", "#8a5be0", "#2fb0aa", "#d9704e" }, s => Css.Hex(s));
    }

    public sealed class Ico : VisualElement
    {
        static readonly CustomStyleProperty<float> EM = new CustomStyleProperty<float>("--em");
        enum Op { Move, Line, Curve, Close }
        sealed class Shape { public List<(Op op, Vector2 a, Vector2 b, Vector2 c)> path = new List<(Op, Vector2, Vector2, Vector2)>(); public string fill, stroke; public float width = 1, opacity = 1; public bool round, join; }
        static readonly Dictionary<string, List<Shape>> cache = new Dictionary<string, List<Shape>>();
        List<Shape> shapes; readonly string baseFill;
        public Ico(string body, string cls = null, string baseFill = "#000") { this.baseFill = baseFill; pickingMode = PickingMode.Ignore; style.flexShrink = 0; if (cls != null) foreach (var c in cls.Split(' ')) AddToClassList(c); Draw(body); generateVisualContent += Paint; RegisterCallback<CustomStyleResolvedEvent>(e => { if (e.customStyle.TryGetValue(EM, out float v)) { em = v; Refit(); } MarkDirtyRepaint(); }); }
        float em; public void Refit() { if (em > 0) style.width = style.height = em * Css.Base * 1.2f; }
        public void Draw(string body) { string key = baseFill + body; if (!cache.TryGetValue(key, out shapes)) cache[key] = shapes = Parse(body, baseFill); MarkDirtyRepaint(); }

        static float N(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        static List<Shape> Parse(string svg, string fill)
        {
            var list = new List<Shape>();
            foreach (Match tag in Regex.Matches(svg, "<(circle|rect|path)([^>]*)>"))
            {
                var at = new Dictionary<string, string>(); foreach (Match m in Regex.Matches(tag.Groups[2].Value, "([a-z0-9-]+)=\"([^\"]*)\"")) at[m.Groups[1].Value] = m.Groups[2].Value;
                float A(string k, float d = 0) => at.TryGetValue(k, out var v) ? N(v) : d; string S(string k, string d) => at.TryGetValue(k, out var v) ? v : d;
                var s = new Shape { fill = S("fill", fill), stroke = S("stroke", "none"), width = A("stroke-width", 1), opacity = A("opacity", 1), round = S("stroke-linecap", "") == "round", join = S("stroke-linejoin", "") == "round" };
                Vector2 V(float x, float y) => new Vector2(x, y); const float k = 0.5523f;
                if (tag.Groups[1].Value == "circle") { float x = A("cx"), y = A("cy"), r = A("r"), q = r * k; s.path.Add((Op.Move, V(x + r, y), default, default)); s.path.Add((Op.Curve, V(x + r, y + q), V(x + q, y + r), V(x, y + r))); s.path.Add((Op.Curve, V(x - q, y + r), V(x - r, y + q), V(x - r, y))); s.path.Add((Op.Curve, V(x - r, y - q), V(x - q, y - r), V(x, y - r))); s.path.Add((Op.Curve, V(x + q, y - r), V(x + r, y - q), V(x + r, y))); s.path.Add((Op.Close, default, default, default)); }
                else if (tag.Groups[1].Value == "rect")
                {
                    float x = A("x"), y = A("y"), w = A("width"), h = A("height"), r = Mathf.Min(A("rx"), Mathf.Min(w, h) / 2), q = r * (1 - k);
                    s.path.Add((Op.Move, V(x + r, y), default, default)); s.path.Add((Op.Line, V(x + w - r, y), default, default)); s.path.Add((Op.Curve, V(x + w - q, y), V(x + w, y + q), V(x + w, y + r))); s.path.Add((Op.Line, V(x + w, y + h - r), default, default)); s.path.Add((Op.Curve, V(x + w, y + h - q), V(x + w - q, y + h), V(x + w - r, y + h)));
                    s.path.Add((Op.Line, V(x + r, y + h), default, default)); s.path.Add((Op.Curve, V(x + q, y + h), V(x, y + h - q), V(x, y + h - r))); s.path.Add((Op.Line, V(x, y + r), default, default)); s.path.Add((Op.Curve, V(x, y + q), V(x + q, y), V(x + r, y))); s.path.Add((Op.Close, default, default, default));
                }
                else Path(S("d", ""), s.path);
                list.Add(s);
            }
            return list;
        }
        static void Path(string d, List<(Op, Vector2, Vector2, Vector2)> o)
        {
            Vector2 p = default, start = default; char cmd = 'M'; int i = 0;
            void Skip() { while (i < d.Length && (d[i] == ' ' || d[i] == ',' || d[i] == '\n')) i++; }
            float F() { Skip(); int s = i; if (i < d.Length && (d[i] == '-' || d[i] == '+')) i++; bool dot = false; while (i < d.Length && (char.IsDigit(d[i]) || d[i] == '.' && !dot)) { if (d[i] == '.') dot = true; i++; } return N(d.Substring(s, i - s)); }
            float Flag() { Skip(); return d[i++] == '1' ? 1 : 0; }
            while (true)
            {
                Skip(); if (i >= d.Length) return; if (char.IsLetter(d[i])) cmd = d[i++]; bool rel = char.IsLower(cmd); Vector2 b = rel ? p : default;
                switch (char.ToUpperInvariant(cmd))
                {
                    case 'M': p = b + new Vector2(F(), F()); start = p; o.Add((Op.Move, p, default, default)); cmd = rel ? 'l' : 'L'; break;
                    case 'L': p = b + new Vector2(F(), F()); o.Add((Op.Line, p, default, default)); break;
                    case 'H': p.x = b.x + F(); o.Add((Op.Line, p, default, default)); break;
                    case 'V': p.y = b.y + F(); o.Add((Op.Line, p, default, default)); break;
                    case 'C': { var a = b + new Vector2(F(), F()); var c = b + new Vector2(F(), F()); p = b + new Vector2(F(), F()); o.Add((Op.Curve, a, c, p)); break; }
                    case 'A': { float rx = F(), ry = F(); F(); bool large = Flag() > 0, sweep = Flag() > 0; var e = b + new Vector2(F(), F()); Arc(p, e, rx, ry, large, sweep, o); p = e; break; }
                    case 'Z': p = start; o.Add((Op.Close, default, default, default)); break;
                    default: throw new FormatException("Tracé inconnu : " + cmd);
                }
            }
        }
        // Arc d'ellipse (sans rotation) en courbes de Bézier, d'après la norme SVG
        static void Arc(Vector2 a, Vector2 b, float rx, float ry, bool large, bool sweep, List<(Op, Vector2, Vector2, Vector2)> o)
        {
            Vector2 m = (a - b) / 2; float l = m.x * m.x / (rx * rx) + m.y * m.y / (ry * ry); if (l > 1) { l = Mathf.Sqrt(l); rx *= l; ry *= l; }
            float n = rx * rx * ry * ry - rx * rx * m.y * m.y - ry * ry * m.x * m.x, q = (large == sweep ? -1 : 1) * Mathf.Sqrt(Mathf.Max(0, n / (rx * rx * m.y * m.y + ry * ry * m.x * m.x)));
            var c = new Vector2(q * rx * m.y / ry, -q * ry * m.x / rx); var mid = c + (a + b) / 2; float t0 = Mathf.Atan2((m.y - c.y) / ry, (m.x - c.x) / rx), t1 = Mathf.Atan2((-m.y - c.y) / ry, (-m.x - c.x) / rx), dt = t1 - t0;
            if (sweep && dt < 0) dt += Mathf.PI * 2; if (!sweep && dt > 0) dt -= Mathf.PI * 2; int seg = Mathf.CeilToInt(Mathf.Abs(dt) / (Mathf.PI / 2) - 1e-4f); float h = dt / seg, k = 4f / 3 * Mathf.Tan(h / 4);
            for (int s = 0; s < seg; s++) { float u = t0 + s * h, v = u + h; Vector2 P(float x, float y) => mid + new Vector2(x * rx, y * ry); float cu = Mathf.Cos(u), su = Mathf.Sin(u), cv = Mathf.Cos(v), sv = Mathf.Sin(v); o.Add((Op.Curve, P(cu - k * su, su + k * cu), P(cv + k * sv, sv - k * cv), P(cv, sv))); }
        }
        Color Ink(string c, float a) { var q = c == "currentColor" ? resolvedStyle.color : Css.Hex(c.Length == 4 ? "#" + c[1] + c[1] + c[2] + c[2] + c[3] + c[3] : c); q.a *= a; return q; }
        void Paint(MeshGenerationContext c)
        {
            float w = contentRect.width, h = contentRect.height; if (!(w > 0 && h > 0)) return; float k = Mathf.Min(w, h) / 24; var off = new Vector2((w - 24 * k) / 2, (h - 24 * k) / 2); var p = c.painter2D; Vector2 V(Vector2 a) => off + a * k;
            foreach (var s in shapes)
            {
                p.BeginPath(); foreach (var o in s.path) switch (o.op) { case Op.Move: p.MoveTo(V(o.a)); break; case Op.Line: p.LineTo(V(o.a)); break; case Op.Curve: p.BezierCurveTo(V(o.a), V(o.b), V(o.c)); break; default: p.ClosePath(); break; }
                if (s.fill != "none") { p.fillColor = Ink(s.fill, s.opacity); p.Fill(FillRule.NonZero); }
                if (s.stroke != "none") { p.strokeColor = Ink(s.stroke, s.opacity); p.lineWidth = s.width * k; p.lineCap = s.round ? LineCap.Round : LineCap.Butt; p.lineJoin = s.join ? LineJoin.Round : LineJoin.Miter; p.Stroke(); }
            }
        }
    }
}
