// Lit le peu de SVG que contient UI/Icons.cs et le dessine avec Painter2D. Aucune image dans le projet.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;

namespace Trone
{
    public sealed class Svg
    {
        struct Pas { public char op; public Vector2 a, b, c; }      // M, L, C ou Z, en coordonnées absolues
        sealed class Trace
        {
            public List<Pas> pas = new List<Pas>(); public string fill = "#000000", stroke; public float width = 1; public bool rond, coudeRond, evenOdd;
            public string texte; public Vector2 ou; public float corps;
        }
        readonly List<Trace> traces = new List<Trace>();
        static readonly Dictionary<string, Svg> connus = new Dictionary<string, Svg>();
        public static Svg De(string source) { if (!connus.TryGetValue(source, out var s)) connus[source] = s = new Svg(source); return s; }

        Trace Ecrit => traces.Find(t => t.texte != null); public string Mot => Ecrit?.texte; public float MotY => Ecrit.ou.y; public float MotCorps => Ecrit.corps; public Color MotTeinte => Toile.Hex(Ecrit.fill);
        static float F(string s) => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
        Svg(string source)
        {
            foreach (Match m in Regex.Matches(source, @"<(\w+)\s([^>]*?)/?>([^<]*)"))
            {
                var a = new Dictionary<string, string>();
                foreach (Match q in Regex.Matches(m.Groups[2].Value, "([\\w-]+)=\"([^\"]*)\"")) if (!a.ContainsKey(q.Groups[1].Value)) a[q.Groups[1].Value] = q.Groups[2].Value;      // attribut répété : le premier compte, comme en HTML
                float N(string k, float d = 0) => a.TryGetValue(k, out var v) ? F(v) : d;
                var t = new Trace();
                if (a.TryGetValue("fill", out var f)) t.fill = f; if (a.TryGetValue("stroke", out var st)) t.stroke = st; t.width = N("stroke-width", 1);
                t.rond = a.TryGetValue("stroke-linecap", out var cap) && cap == "round"; t.coudeRond = a.TryGetValue("stroke-linejoin", out var j) && j == "round"; t.evenOdd = a.ContainsKey("fill-rule");
                switch (m.Groups[1].Value)
                {
                    case "path": Chemin(t.pas, a["d"]); break;
                    case "circle": Ovale(t.pas, N("cx"), N("cy"), N("r"), N("r")); break;
                    case "ellipse": Ovale(t.pas, N("cx"), N("cy"), N("rx"), N("ry")); break;
                    case "rect": Rect(t.pas, N("x"), N("y"), N("width"), N("height"), N("rx")); break;
                    case "text": t.texte = m.Groups[3].Value; t.ou = new Vector2(N("x"), N("y")); t.corps = N("font-size"); break;
                }
                if (a.TryGetValue("transform", out var tr))
                {
                    var q = Regex.Match(tr, @"translate\(([\d.]+) ([\d.]+)\) scale\(([\d.]+)\)"); var d = new Vector2(F(q.Groups[1].Value), F(q.Groups[2].Value)); float k = F(q.Groups[3].Value);
                    for (int i = 0; i < t.pas.Count; i++) { var p = t.pas[i]; p.a = p.a * k + d; p.b = p.b * k + d; p.c = p.c * k + d; t.pas[i] = p; }
                }
                traces.Add(t);
            }
        }

        const float K = 0.5522848f;
        static void Ovale(List<Pas> o, float x, float y, float rx, float ry)
        {
            Vector2 P(float a, float b) => new Vector2(x + a * rx, y + b * ry);
            o.Add(new Pas { op = 'M', a = P(1, 0) });
            o.Add(new Pas { op = 'C', a = P(1, K), b = P(K, 1), c = P(0, 1) }); o.Add(new Pas { op = 'C', a = P(-K, 1), b = P(-1, K), c = P(-1, 0) });
            o.Add(new Pas { op = 'C', a = P(-1, -K), b = P(-K, -1), c = P(0, -1) }); o.Add(new Pas { op = 'C', a = P(K, -1), b = P(1, -K), c = P(1, 0) }); o.Add(new Pas { op = 'Z' });
        }
        static void Rect(List<Pas> o, float x, float y, float w, float h, float r)
        {
            float q = r * (1 - K), X = x + w, Y = y + h; Vector2 P(float a, float b) => new Vector2(a, b);
            o.Add(new Pas { op = 'M', a = P(x + r, y) }); o.Add(new Pas { op = 'L', a = P(X - r, y) }); if (r > 0) o.Add(new Pas { op = 'C', a = P(X - q, y), b = P(X, y + q), c = P(X, y + r) });
            o.Add(new Pas { op = 'L', a = P(X, Y - r) }); if (r > 0) o.Add(new Pas { op = 'C', a = P(X, Y - q), b = P(X - q, Y), c = P(X - r, Y) });
            o.Add(new Pas { op = 'L', a = P(x + r, Y) }); if (r > 0) o.Add(new Pas { op = 'C', a = P(x + q, Y), b = P(x, Y - q), c = P(x, Y - r) });
            o.Add(new Pas { op = 'L', a = P(x, y + r) }); if (r > 0) o.Add(new Pas { op = 'C', a = P(x, y + q), b = P(x + q, y), c = P(x + r, y) }); o.Add(new Pas { op = 'Z' });
        }
        static void Chemin(List<Pas> o, string d)
        {
            Vector2 p = default, debut = default, poignee = default; int i = 0; char op = 'M';
            void Blancs() { while (i < d.Length && (d[i] == ' ' || d[i] == ',')) i++; }
            float N()
            {
                Blancs(); int j = i; bool point = false; if (d[i] == '-' || d[i] == '+') i++;
                while (i < d.Length && (char.IsDigit(d[i]) || d[i] == '.' && !point)) { if (d[i] == '.') point = true; i++; }
                return F(d.Substring(j, i - j));
            }
            Vector2 P(bool rel) { float x = N(), y = N(); return rel ? p + new Vector2(x, y) : new Vector2(x, y); }
            for (Blancs(); i < d.Length; Blancs())
            {
                if (char.IsLetter(d[i])) op = d[i++]; bool rel = char.IsLower(op); bool courbe = false;
                switch (char.ToUpperInvariant(op))
                {
                    case 'M': p = debut = P(rel); o.Add(new Pas { op = 'M', a = p }); op = rel ? 'l' : 'L'; break;
                    case 'L': p = P(rel); o.Add(new Pas { op = 'L', a = p }); break;
                    case 'H': { float x = N(); p.x = rel ? p.x + x : x; o.Add(new Pas { op = 'L', a = p }); break; }
                    case 'V': { float y = N(); p.y = rel ? p.y + y : y; o.Add(new Pas { op = 'L', a = p }); break; }
                    case 'C': { Vector2 a = P(rel), b = P(rel), c = P(rel); o.Add(new Pas { op = 'C', a = a, b = b, c = c }); poignee = b; p = c; courbe = true; break; }
                    case 'S': { Vector2 a = 2 * p - poignee, b = P(rel), c = P(rel); o.Add(new Pas { op = 'C', a = a, b = b, c = c }); poignee = b; p = c; courbe = true; break; }
                    case 'A': { float rx = N(), ry = N(); N(); bool grand = N() != 0, sens = N() != 0; var c = P(rel); Arc(o, p, c, rx, ry, grand, sens); p = c; break; }
                    case 'Z': o.Add(new Pas { op = 'Z' }); p = debut; break;
                    default: throw new FormatException("SVG inconnu : " + op);
                }
                if (!courbe) poignee = p;
            }
        }
        static void Arc(List<Pas> o, Vector2 p, Vector2 q, double rx, double ry, bool grand, bool sens)      // arc sans inclinaison, en courbes de Bézier
        {
            double dx = (p.x - q.x) / 2.0, dy = (p.y - q.y) / 2.0, l = dx * dx / (rx * rx) + dy * dy / (ry * ry); if (l > 1) { l = Math.Sqrt(l); rx *= l; ry *= l; }
            double n = rx * rx * ry * ry - rx * rx * dy * dy - ry * ry * dx * dx, k = Math.Sqrt(Math.Max(0, n / (rx * rx * dy * dy + ry * ry * dx * dx))) * (grand == sens ? -1 : 1);
            double cx = k * rx * dy / ry + (p.x + q.x) / 2.0, cy = -k * ry * dx / rx + (p.y + q.y) / 2.0, a = Math.Atan2((p.y - cy) / ry, (p.x - cx) / rx), b = Math.Atan2((q.y - cy) / ry, (q.x - cx) / rx) - a;
            if (sens && b < 0) b += Math.PI * 2; if (!sens && b > 0) b -= Math.PI * 2;
            int m = (int)Math.Ceiling(Math.Abs(b) / (Math.PI / 2) - 1e-6); double pas = b / m, t = 4 / 3.0 * Math.Tan(pas / 4);
            Vector2 V(double u, double v) => new Vector2((float)(cx + u * rx), (float)(cy + v * ry));
            for (int i = 0; i < m; i++, a += pas)
            {
                double c0 = Math.Cos(a), s0 = Math.Sin(a), c1 = Math.Cos(a + pas), s1 = Math.Sin(a + pas);
                o.Add(new Pas { op = 'C', a = V(c0 - t * s0, s0 + t * c0), b = V(c1 + t * s1, s1 - t * c1), c = i == m - 1 ? q : V(c1, s1) });
            }
        }

        public void Dessiner(MeshGenerationContext g, Rect r, float vue, Color courant)
        {
            float k = Mathf.Min(r.width, r.height) / vue; if (!(k > 0)) return;
            var d = r.position + (r.size - new Vector2(vue, vue) * k) / 2; Vector2 P(Vector2 a) => a * k + d;
            Color C(string c) => c == "currentColor" ? courant : Toile.Hex(c);
            var p = g.painter2D;
            foreach (var t in traces)
            {
                if (t.texte != null) continue;      // posé par Icone
                p.BeginPath();
                Vector2 ici = default;
                foreach (var q in t.pas)
                {
                    var s = q; if (s.op == 'C') { if (s.a == ici) s.a = Vector2.Lerp(ici, s.b, 0.03f); if (s.b == s.c) s.b = Vector2.Lerp(s.c, s.a, 0.03f); } if (s.op != 'Z') ici = s.op == 'C' ? s.c : s.a;      // une poignée posée sur sa pointe n'a pas de direction : le coude partirait de travers
                    if (s.op == 'M') p.MoveTo(P(s.a)); else if (s.op == 'L') p.LineTo(P(s.a)); else if (s.op == 'C') p.BezierCurveTo(P(s.a), P(s.b), P(s.c)); else p.ClosePath(); }
                if (t.fill != "none") { p.fillColor = C(t.fill); p.Fill(t.evenOdd ? FillRule.OddEven : FillRule.NonZero); }
                if (t.stroke != null) { p.strokeColor = C(t.stroke); p.lineWidth = t.width * k; p.lineCap = t.rond ? LineCap.Round : LineCap.Butt; p.lineJoin = t.coudeRond ? LineJoin.Round : LineJoin.Miter; p.Stroke(); }
            }
        }
    }
}
