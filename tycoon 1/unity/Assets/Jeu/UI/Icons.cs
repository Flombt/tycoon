// Pictogrammes dessinés pour le jeu, et mise en forme des nombres : port de js/ui/icons.js.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace Usine
{
    // Un tracé SVG prêt à dessiner. Les arcs sont convertis en courbes de Bézier.
    public sealed class Glyph
    {
        struct Step { public char kind; public Vector2 a, b, c; }
        sealed class Stroke { public readonly List<Step> steps = new List<Step>(); public bool evenOdd, round, joinRound; public Color? fill, line; public bool fillCurrent, lineCurrent; public float alpha = 1, width = 1; }
        readonly List<Stroke> strokes = new List<Stroke>();

        public Glyph(string svg)
        {
            int at = 0;
            while ((at = svg.IndexOf('<', at)) >= 0)
            {
                int end = svg.IndexOf("/>", at, StringComparison.Ordinal); string tag = svg.Substring(at + 1, end - at - 1); at = end;
                var d = Attributes(tag); var s = new Stroke();
                string Get(string k) => d.TryGetValue(k, out var v) ? v : null;
                (s.fill, s.fillCurrent) = Paint(Get("fill")); (s.line, s.lineCurrent) = Paint(Get("stroke"));
                if (Get("fill-opacity") is string o) s.alpha = Num(o);
                if (Get("stroke-width") is string w) s.width = Num(w);
                s.evenOdd = Get("fill-rule") == "evenodd"; s.round = Get("stroke-linecap") == "round"; s.joinRound = Get("stroke-linejoin") == "round";
                if (tag.StartsWith("circle")) { float x = Num(Get("cx")), y = Num(Get("cy")), r = Num(Get("r")); Path(s, FormattableString.Invariant($"M{x - r} {y}a{r} {r} 0 1 1 {2 * r} 0a{r} {r} 0 1 1 {-2 * r} 0z")); }
                else Path(s, Get("d"));
                strokes.Add(s);
            }
        }
        static float Num(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        static (Color?, bool) Paint(string s)
        {
            if (s == null || s == "none") return (null, false);
            if (s == "currentColor") return (null, true);
            if (s.Length == 4) s = "#" + s[1] + s[1] + s[2] + s[2] + s[3] + s[3];
            return (Tone.Rgb(s), false);
        }
        static Dictionary<string, string> Attributes(string tag)
        {
            var d = new Dictionary<string, string>();
            int i = 0;
            while ((i = tag.IndexOf("='", i, StringComparison.Ordinal)) > 0)
            {
                int k = i; while (k > 0 && tag[k - 1] != ' ') k--;
                int e = tag.IndexOf('\'', i + 2); d[tag.Substring(k, i - k)] = tag.Substring(i + 2, e - i - 2); i = e;
            }
            return d;
        }

        static void Path(Stroke s, string d)
        {
            int i = 0; char cmd = ' '; Vector2 p = default, start = default, ctrl = default; char last = ' ';
            void Skip() { while (i < d.Length && (d[i] == ' ' || d[i] == ',')) i++; }
            float N()
            {
                Skip(); int b = i; bool dot = false;
                if (d[i] == '-' || d[i] == '+') i++;
                while (i < d.Length && (char.IsDigit(d[i]) || d[i] == '.' && !dot)) { if (d[i] == '.') dot = true; i++; }
                return Num(d.Substring(b, i - b));
            }
            bool Flag() { Skip(); return d[i++] == '1'; }
            void Cubic(Vector2 a, Vector2 b, Vector2 c) { s.steps.Add(new Step { kind = 'C', a = a, b = b, c = c }); ctrl = b; p = c; }
            void LineTo(Vector2 q) { s.steps.Add(new Step { kind = 'L', a = q }); p = q; }
            while (true)
            {
                Skip(); if (i >= d.Length) break;
                if (char.IsLetter(d[i])) cmd = d[i++];
                bool rel = char.IsLower(cmd); Vector2 o = rel ? p : Vector2.zero;
                Vector2 V() { float x = N(); return o + new Vector2(x, N()); }
                char now = char.ToUpperInvariant(cmd);
                switch (now)
                {
                    case 'M': p = start = V(); s.steps.Add(new Step { kind = 'M', a = p }); cmd = rel ? 'l' : 'L'; break;
                    case 'L': LineTo(V()); break;
                    case 'H': LineTo(new Vector2(o.x + N(), p.y)); break;
                    case 'V': LineTo(new Vector2(p.x, o.y + N())); break;
                    case 'C': { var a = V(); var b = V(); Cubic(a, b, V()); break; }
                    case 'S': { var a = last == 'C' || last == 'S' ? 2 * p - ctrl : p; var b = V(); Cubic(a, b, V()); break; }
                    case 'A': { float rx = N(), ry = N(); N(); bool large = Flag(), sweep = Flag(); Arc(p, rx, ry, large, sweep, V(), Cubic); break; }
                    case 'Z': s.steps.Add(new Step { kind = 'Z' }); p = start; break;
                    default: throw new FormatException("Tracé inconnu : " + cmd);
                }
                last = now;
            }
        }
        // Arc SVG sans rotation, découpé en quarts de tour.
        static void Arc(Vector2 p, float rx, float ry, bool large, bool sweep, Vector2 q, Action<Vector2, Vector2, Vector2> cubic)
        {
            double x = (p.x - q.x) / 2 / rx, y = (p.y - q.y) / 2 / ry, l = x * x + y * y;
            if (l > 1) { double k = Math.Sqrt(l); rx *= (float)k; ry *= (float)k; x /= k; y /= k; l = 1; }
            if (l == 0) return;
            double m = Math.Sqrt(Math.Max(0, (1 - l) / l)) * (large == sweep ? -1 : 1), cx = m * y, cy = -m * x;
            double ox = cx * rx + (p.x + q.x) / 2, oy = cy * ry + (p.y + q.y) / 2, a = Math.Atan2(y - cy, x - cx), b = Math.Atan2(-y - cy, -x - cx) - a;
            if (sweep && b < 0) b += 2 * Math.PI; else if (!sweep && b > 0) b -= 2 * Math.PI;
            int n = Math.Max(1, (int)Math.Ceiling(Math.Abs(b) / (Math.PI / 2) - 1e-6)); double s = b / n, h = 4 / 3.0 * Math.Tan(s / 4);
            Vector2 At(double t, double k) => new Vector2((float)(ox + rx * (Math.Cos(t) - k * Math.Sin(t))), (float)(oy + ry * (Math.Sin(t) + k * Math.Cos(t))));
            for (int i = 0; i < n; i++, a += s) cubic(At(a, h), At(a + s, -h), i == n - 1 ? q : At(a + s, 0));
        }

        // plain : tout le tracé d'une seule couleur, celle donnée.
        public void Draw(Painter2D g, Vector2 at, float k, Color current, bool plain = false)
        {
            Vector2 T(Vector2 v) => at + v * k;
            foreach (var s in strokes)
            {
                g.BeginPath();
                foreach (var e in s.steps)
                    if (e.kind == 'M') g.MoveTo(T(e.a)); else if (e.kind == 'L') g.LineTo(T(e.a)); else if (e.kind == 'C') g.BezierCurveTo(T(e.a), T(e.b), T(e.c)); else g.ClosePath();
                if (s.fillCurrent || s.fill != null) { var c = plain ? current : s.fill ?? current; c.a *= s.alpha; g.fillColor = c; g.Fill(s.evenOdd ? FillRule.OddEven : FillRule.NonZero); }
                if (s.lineCurrent || s.line != null) { g.strokeColor = s.line ?? current; g.lineWidth = s.width * k; g.lineCap = s.round ? LineCap.Round : LineCap.Butt; g.lineJoin = s.joinRound ? LineJoin.Round : LineJoin.Miter; g.Stroke(); }
            }
        }
    }

    public static partial class Icons
    {
        static readonly Dictionary<string, Glyph> glyphs = new Dictionary<string, Glyph>();
        public static Glyph Get(string name) { if (!glyphs.TryGetValue(name, out var g)) glyphs[name] = g = new Glyph(paths.TryGetValue(name, out var p) ? p : ""); return g; }
    }

    // Le pictogramme dans l'interface : prend la couleur du texte autour de lui.
    public sealed class Icon : VisualElement
    {
        string shown;
        public Icon(string name) { shown = name; AddToClassList("ic"); pickingMode = PickingMode.Ignore; generateVisualContent += Paint; }
        public string Name { get => shown; set { if (shown == value) return; shown = value; MarkDirtyRepaint(); } }
        void Paint(MeshGenerationContext c)
        {
            var r = contentRect; if (!(r.width > 0)) return;
            Icons.Get(shown).Draw(c.painter2D, r.position, Mathf.Min(r.width, r.height) / 24, resolvedStyle.color);
        }
    }

    public static class Fmt
    {
        const string Thin = "\u202f";
        static string Group(double v)
        {
            string s = v.ToString("F0", CultureInfo.InvariantCulture); var b = new StringBuilder(); int from = s[0] == '-' ? 1 : 0;
            for (int i = 0; i < s.Length; i++) { if (i > from && (s.Length - i) % 3 == 0) b.Append(Thin); b.Append(s[i]); }
            return b.ToString();
        }
        static readonly (double, string)[] Units = { (1e12, "Bn"), (1e9, "Md"), (1e6, "M"), (1e3, "k") };
        // Même format pour un prix et un solde : on peut les comparer d'un coup d'œil.
        public static string Money(double v)
        {
            v = Math.Floor(v);
            if (v < 100000) return Group(v);
            foreach (var (k, s) in Units) if (v >= k) { double q = Math.Floor(v / k * 10) / 10; return (q >= 1000 || q % 1 == 0 ? Group(Math.Floor(q)) : q.ToString("R", CultureInfo.InvariantCulture).Replace('.', ',')) + Thin + s; }
            return Group(v);
        }
        public static string Decimal(double v) => (Js.Round(v * 10) / 10).ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',');
        public static string Duration(double s) { long t = (long)Math.Max(0, Math.Ceiling(s)), m = t / 60; return m >= 60 ? $"{m / 60} h {m % 60:00}" : $"{m}:{t % 60:00}"; }
        public static string Escape(string t) => t.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&#39;");
        public static string Icon(string name, string cls = "") => $"<icon name='{name}' class='{cls}'/>";
    }
}
