// Pictogrammes dessinés pour le jeu : les mêmes tracés que js/ui/icons.js, remplis ici pixel par pixel.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Orbitri
{
    public static class Icons
    {
        const int SIZE = 160, SUB = 4;
        static readonly Dictionary<string, string> source = new Dictionary<string, string>
        {
            ["coin"] = "<circle cx='16' cy='17.5' r='13' fill='#C97A06'/><circle cx='16' cy='15.5' r='13' fill='#FFC93C'/><circle cx='16' cy='15.5' r='9' fill='none' stroke='#E79A12' stroke-width='2.4'/><path d='M12 9.5c-2.5 1.4-3.8 3.6-3.6 6' fill='none' stroke='#FFF0B0' stroke-width='2.4' stroke-linecap='round'/><circle cx='16' cy='15.5' r='3.4' fill='#E79A12'/>",
            ["gem"] = "<path d='M8 5h16l6 8-14 15L2 13z' fill='#1AA79B'/><path d='M8 5h16l6 8H2z' fill='#6FE9DC'/><path d='M11 13l5 15 5-15-5-8z' fill='#37CBBD'/><path d='M8 5l3 8 5-8z' fill='#B5F8F0'/>",
            ["ticket"] = "<path d='M4 9a3 3 0 013-3h18a3 3 0 013 3v4a3 3 0 000 6v4a3 3 0 01-3 3H7a3 3 0 01-3-3v-4a3 3 0 000-6z' fill='#7A3E06'/>",
            ["book"] = "<rect x='5' y='3' width='22' height='26' rx='4' fill='#E0573A'/><rect x='9' y='3' width='18' height='26' rx='3' fill='#FF7A2F'/><rect x='13' y='8' width='10' height='7' rx='2' fill='#FFF3DC'/><path d='M13 20h10M13 24h6' stroke='#FFD9B8' stroke-width='2.2' stroke-linecap='round'/>",
            ["plant"] = "<path d='M3 28V14l7-5v5l7-5v5h12v14z' fill='#fff'/><path d='M23 14V4h4v10z' fill='#CFF7F2'/><rect x='7' y='18' width='4' height='5' rx='1' fill='#0E8C82'/><rect x='14' y='18' width='4' height='5' rx='1' fill='#0E8C82'/><rect x='21' y='18' width='4' height='5' rx='1' fill='#0E8C82'/>",
            ["gear"] = "<path d='M13.5 2h5l.8 4 2.8 1.2L25.600 5l3.400 3.500-2.300 3.400 1.100 2.800 4.200.8v5l-4.200.7-1.100 2.800 2.300 3.500-3.500 3.400-3.400-2.300-2.800 1.200-.8 4h-5l-.8-4-2.800-1.200-3.400 2.300L3 27.500l2.300-3.500-1.200-2.800-4-.7v-5l4-.8 1.200-2.800L3 8.500 6.500 5l3.400 2.200L12.700 6z' fill='#54617A' transform='translate(1.500 .5) scale(.91)'/><circle cx='16' cy='16.300' r='5' fill='#FFF8E9'/>",
            ["close"] = "<path d='M9 9l14 14M23 9L9 23' stroke='#fff' stroke-width='4.600' stroke-linecap='round'/>",
            ["center"] = "<circle cx='16' cy='16' r='6' fill='#1FB5A8'/><path d='M16 2v7M16 23v7M2 16h7M23 16h7' stroke='#54617A' stroke-width='3.400' stroke-linecap='round'/>",
            ["speed"] = "<path d='M4 22a12 12 0 1124 0' fill='none' stroke='#1FB5A8' stroke-width='4.500' stroke-linecap='round'/><path d='M16 22l6-8' stroke='#E0573A' stroke-width='3.600' stroke-linecap='round'/><circle cx='16' cy='22' r='3.400' fill='#1B2A52'/>",
            ["fare"] = "<path d='M3 13L14 3h11a4 4 0 014 4v11L18 29a3 3 0 01-4 0L3 17a3 3 0 010-4z' fill='#FFC93C'/><circle cx='23' cy='9' r='2.800' fill='#fff'/><path d='M11 16l5 5M15 12l5 5' stroke='#B66A00' stroke-width='2.600' stroke-linecap='round'/>",
            ["level"] = "<path d='M16 2l12 11h-7v8H11v-8H4z' fill='#6BCB3C'/><rect x='11' y='24' width='10' height='5' rx='1.500' fill='#4BA625'/>",
            ["clock"] = "<circle cx='16' cy='16' r='13' fill='#1B2A52'/><circle cx='16' cy='16' r='9.500' fill='#FFF8E9'/><path d='M16 10v6l4 3' fill='none' stroke='#1B2A52' stroke-width='2.800' stroke-linecap='round'/>",
            ["stack"] = "<rect x='4' y='18' width='11' height='10' rx='2' fill='#4A66E8'/><rect x='17' y='18' width='11' height='10' rx='2' fill='#1FB5A8'/><rect x='10' y='5' width='12' height='11' rx='2' fill='#FF7A2F'/>",
            ["rocket"] = "<path d='M16 2c6 5 7 12 5 19H11C9 14 10 7 16 2z' fill='#E8EDF5'/><path d='M16 2c3 2.500 4.600 5.400 5.300 8.500H10.700C11.400 7.400 13 4.500 16 2z' fill='#FF7A2F'/><path d='M11 15l-5 7 5 1zM21 15l5 7-5 1z' fill='#E0573A'/><circle cx='16' cy='14.500' r='2.800' fill='#2FC4E0'/><path d='M13 23h6l-3 7z' fill='#FFC93C'/>",
            ["hand"] = "<path d='M12 28l-7-9c-1.500-2 1-4 3-2l3 3V6a2.500 2.500 0 015 0v8l8 2c2 .500 3 2 2.500 4l-2 8z' fill='#FFE0BD' stroke='#1B2A52' stroke-width='2' stroke-linejoin='round'/>",
            ["check"] = "<path d='M6 17l7 7L27 8' fill='none' stroke='#fff' stroke-width='5.500' stroke-linecap='round' stroke-linejoin='round'/>",
            ["gift"] = "<rect x='4' y='13' width='24' height='16' rx='3' fill='#E0573A'/><rect x='2.500' y='9' width='27' height='7' rx='2' fill='#FF7A2F'/><path d='M13.500 9h5v20h-5z' fill='#FFD84F'/><path d='M16 9C9 9 8 2 12 3s4 6 4 6zm0 0c7 0 8-7 4-6s-4 6-4 6z' fill='#FFD84F'/>",
            ["barge"] = "<path d='M2 17h28l-4 9H7z' fill='#E0573A'/><rect x='7' y='9' width='8' height='8' rx='1.500' fill='#FFC93C'/><rect x='16' y='6' width='9' height='11' rx='1.500' fill='#1FB5A8'/><path d='M2 17h28l-1 3H3z' fill='#FF7A2F'/>",
            ["belt"] = "<rect x='8' y='5' width='12' height='11' rx='2' fill='#FF7A2F'/><rect x='2' y='17' width='28' height='10' rx='5' fill='#54617A'/><circle cx='8' cy='22' r='2.600' fill='#fff'/><circle cx='16' cy='22' r='2.600' fill='#fff'/><circle cx='24' cy='22' r='2.600' fill='#fff'/>",
            ["machine"] = "<rect x='4' y='11' width='24' height='17' rx='3' fill='#4A66E8'/><rect x='9' y='4' width='6' height='8' rx='1.500' fill='#8391AC'/><circle cx='12' cy='19.500' r='4.500' fill='#FFC93C'/><rect x='19' y='16' width='6' height='7' rx='1.500' fill='#FFF8E9'/>",
            ["fire"] = "<path d='M17 2c1 6 9 9 9 17a10 10 0 01-20 0c0-5 3-7 4-11 2 1 3 3 3 5 3-2 5-6 4-11z' fill='#FF7A2F'/><path d='M16 15c1 3 5 4 5 8a5 5 0 01-10 0c0-3 4-4 5-8z' fill='#FFC93C'/>",
            ["map"] = "<path d='M3 8l9-4 8 4 9-4v20l-9 4-8-4-9 4z' fill='#8ADBD2'/><path d='M12 4v20M20 8v20' stroke='#fff' stroke-width='2'/><circle cx='16' cy='15' r='3.400' fill='#E0573A'/>",
            ["planet"] = "<circle cx='16' cy='16' r='10' fill='#2F8FD8'/><path d='M9 12c4-4 7 0 5 3s-5 1-6 3M19 20c3-3 5-1 6-3' stroke='#6BCB3C' stroke-width='4' fill='none' stroke-linecap='round'/><ellipse cx='16' cy='17' rx='15' ry='4.500' fill='none' stroke='#FFC93C' stroke-width='2.600' transform='rotate(-18 16 16)'/>",
            ["lock"] = "<rect x='6' y='14' width='20' height='14' rx='4' fill='#8391AC'/><path d='M10 14v-3a6 6 0 0112 0v3' fill='none' stroke='#8391AC' stroke-width='4'/>",
            ["star"] = "<path d='M16 2l4.300 8.800 9.700 1.400-7 6.800 1.700 9.600L16 24l-8.700 4.600L9 19l-7-6.800 9.700-1.400z' fill='currentColor'/>",
            ["mat0"] = "<path d='M7 9h18v14H7z'/><circle cx='16' cy='16' r='4' fill='#fff'/>",
            ["mat1"] = "<path d='M13 4h6v4l3 4v15H10V12l3-4z'/>",
            ["mat2"] = "<path d='M16 3l9 10-9 16-9-16z'/>",
            ["mat3"] = "<path d='M8 8h16v16H8z'/><path d='M12 4v4M20 4v4M12 24v4M20 24v4M4 12h4M4 20h4M24 12h4M24 20h4' stroke='currentColor' stroke-width='2.600'/>",
            ["mat4"] = "<path d='M18 3L7 18h7l-2 11 12-16h-7z'/>",
            ["mat5"] = "<path d='M4 8h24v16H4z'/><path d='M12 8v16M20 8v16M4 16h24' stroke='#fff' stroke-width='2'/>",
            ["mat6"] = "<circle cx='16' cy='16' r='6'/><ellipse cx='16' cy='16' rx='13' ry='5' fill='none' stroke='currentColor' stroke-width='2.600'/>",
            // pièce des gains qui montent, et main d'aide des premiers gestes (js/view/overlay.js)
            ["piece"] = "<circle cx='16' cy='17.7' r='14' fill='#C97A06'/><circle cx='16' cy='16' r='14' fill='#FFC93C'/><circle cx='16' cy='16' r='9.5' fill='none' stroke='#FFE89A' stroke-width='2.24'/>",
            ["main"] = "<path transform='translate(12.8 5.5) scale(.62)' d='M-5 22L-5 2A5 5 0 0 1 5 2L5 14L14 16Q19 18 18 24L15 37L-3 37L-13 25Q-12 19 -5 23Z' fill='#fff' stroke='#1B2A52' stroke-width='2.4' stroke-linejoin='round'/>",
        };
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        static readonly Regex tag = new Regex(@"<(\w+)([^>]*?)/?>"), attribute = new Regex(@"([\w-]+)='([^']*)'"), call = new Regex(@"(\w+)\(([^)]*)\)");

        // couleur : celle que le web note « currentColor »
        public static Texture2D Get(string name, string color = null)
        {
            string key = name + color;
            if (cache.TryGetValue(key, out var t)) return t;
            string svg = source[name];
            if (name == "check" && color != null) svg = svg.Replace("#fff", color);
            t = Draw(svg, color ?? "#000", name.StartsWith("mat"));
            return cache[key] = t;
        }

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        static Color Paint(string s, string current)
        {
            if (s == "currentColor") s = current;
            if (s.Length == 4) s = "#" + s[1] + s[1] + s[2] + s[2] + s[3] + s[3];
            ColorUtility.TryParseHtmlString(s, out Color c);
            return c;
        }

        static Texture2D Draw(string svg, string current, bool colored)
        {
            var t = new Texture2D(SIZE, SIZE, TextureFormat.RGBA32, true, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, name = "Pictogramme" };
            t.SetPixels(Pixels(svg, current, colored)); t.Apply(true, true);
            return t;
        }
        // curseur en main : une petite image que le système sait lire, le bout du doigt en (point)
        public static Texture2D Pointer(out Vector2 point)
        {
            const int N = 32, K = SIZE / N; var big = Pixels(source["main"], "#000", false); var p = new Color[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                Color c = default; float a = 0; for (int j = 0; j < K; j++) for (int i = 0; i < K; i++) { var q = big[(y * K + j) * SIZE + x * K + i]; c += new Color(q.r * q.a, q.g * q.a, q.b * q.a, 0); a += q.a; }
                p[y * N + x] = a > 0 ? new Color(c.r / a, c.g / a, c.b / a, a / (K * K)) : new Color(1, 1, 1, 0);
            }
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false, false) { name = "Curseur" }; t.SetPixels(p); t.Apply(false, false);
            point = new Vector2(12.8f, 3.5f); return t;
        }
        static Color[] Pixels(string svg, string current, bool colored)
        {
            var image = new Color[SIZE * SIZE];                    // valeurs d'écran, prémultipliées
            foreach (Match m in tag.Matches(svg))
            {
                var a = new Dictionary<string, string>();
                foreach (Match q in attribute.Matches(m.Groups[2].Value)) a[q.Groups[1].Value] = q.Groups[2].Value;
                float V(string k, float d = 0) => a.TryGetValue(k, out string s) ? F(s) : d;
                var lines = new List<List<Vector2>>(); var closed = new List<bool>();
                switch (m.Groups[1].Value)
                {
                    case "circle": Ellipse(lines, V("cx"), V("cy"), V("r"), V("r")); closed.Add(true); break;
                    case "ellipse": Ellipse(lines, V("cx"), V("cy"), V("rx"), V("ry")); closed.Add(true); break;
                    case "rect": Rounded(lines, V("x"), V("y"), V("width"), V("height"), V("rx")); closed.Add(true); break;
                    case "path": Path(a["d"], lines, closed); break;
                    default: continue;
                }
                float grow = 1;
                if (a.TryGetValue("transform", out string turn)) grow = Transform(turn, lines);
                string fill = a.TryGetValue("fill", out string f) ? f : colored ? "currentColor" : "#000";
                if (fill != "none") Fill(image, lines, Paint(fill, current));
                if (a.TryGetValue("stroke", out string stroke)) Fill(image, Outline(lines, closed, V("stroke-width", 1) * grow, a.TryGetValue("stroke-linecap", out string cap) && cap == "round", a.TryGetValue("stroke-linejoin", out string join) && join == "round"), Paint(stroke, current), true);
            }
            var o = new Color[image.Length];
            for (int y = 0; y < SIZE; y++) for (int x = 0; x < SIZE; x++)
            {
                Color c = image[y * SIZE + x];
                if (c.a > 0) c = new Color(c.r / c.a, c.g / c.a, c.b / c.a, c.a); else c = Near(image, x, y);
                o[(SIZE - 1 - y) * SIZE + x] = c;
            }
            return o;
        }
        static Color Near(Color[] p, int x, int y)
        {
            Color s = default;
            for (int r = 1; r < 4 && s.a == 0; r++) for (int j = -r; j <= r; j++) for (int i = -r; i <= r; i++) if (x + i >= 0 && y + j >= 0 && x + i < SIZE && y + j < SIZE) s += p[(y + j) * SIZE + x + i];
            return s.a > 0 ? new Color(s.r / s.a, s.g / s.a, s.b / s.a, 0) : default;
        }

        // ------------------------------------------------------------- contours
        static void Ellipse(List<List<Vector2>> to, float x, float y, float rx, float ry)
        {
            var l = new List<Vector2>();
            for (int i = 0; i < 64; i++) { float a = i / 64f * Mathf.PI * 2; l.Add(new Vector2(x + Mathf.Cos(a) * rx, y + Mathf.Sin(a) * ry)); }
            to.Add(l);
        }
        static void Rounded(List<List<Vector2>> to, float x, float y, float w, float h, float r)
        {
            var l = new List<Vector2>(); r = Mathf.Min(r, Mathf.Min(w, h) / 2);
            for (int k = 0; k < 4; k++)
            {
                var c = new Vector2(k == 0 || k == 3 ? x + w - r : x + r, k < 2 ? y + h - r : y + r);
                for (int i = 0; i <= 10; i++) { float a = (k + i / 10f) * Mathf.PI / 2; l.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); }
            }
            to.Add(l);
        }
        static float Transform(string s, List<List<Vector2>> lines)
        {
            var ops = call.Matches(s); float grow = 1;
            for (int i = ops.Count - 1; i >= 0; i--)
            {
                var n = Array.ConvertAll(ops[i].Groups[2].Value.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries), F); string op = ops[i].Groups[1].Value;
                if (op == "scale") grow *= n[0];
                foreach (var l in lines) for (int k = 0; k < l.Count; k++)
                {
                    Vector2 p = l[k];
                    if (op == "scale") p *= n[0];
                    else if (op == "translate") p += new Vector2(n[0], n.Length > 1 ? n[1] : 0);
                    else { float a = n[0] * Mathf.Deg2Rad, c = Mathf.Cos(a), d = Mathf.Sin(a); var o = new Vector2(n[1], n[2]); p -= o; p = o + new Vector2(p.x * c - p.y * d, p.x * d + p.y * c); }
                    l[k] = p;
                }
            }
            return grow;
        }
        static void Path(string d, List<List<Vector2>> to, List<bool> closed)
        {
            int i = 0; Vector2 p = default, start = default, ctrl = default; char op = ' ', last = ' '; List<Vector2> l = null;
            void Skip() { while (i < d.Length && (d[i] == ' ' || d[i] == ',')) i++; }
            bool More() { Skip(); return i < d.Length && !char.IsLetter(d[i]); }
            float N()
            {
                Skip(); int b = i; if (d[i] == '-' || d[i] == '+') i++; bool dot = false;
                while (i < d.Length && (char.IsDigit(d[i]) || d[i] == '.' && !dot)) { if (d[i] == '.') dot = true; i++; }
                return F(d.Substring(b, i - b));
            }
            bool Flag() { Skip(); return d[i++] == '1'; }
            Vector2 Pt(bool rel) { float x = N(), y = N(); return rel ? p + new Vector2(x, y) : new Vector2(x, y); }
            void Cubic(Vector2 a, Vector2 b, Vector2 c) { for (int k = 1; k <= 14; k++) { float t = k / 14f, u = 1 - t; l.Add(u * u * u * p + 3 * u * u * t * a + 3 * u * t * t * b + t * t * t * c); } p = c; }
            void Begin() { if (l == null) { l = new List<Vector2> { p }; to.Add(l); closed.Add(false); start = p; } }
            while (true)
            {
                Skip(); if (i >= d.Length) break;
                if (char.IsLetter(d[i])) op = d[i++];
                bool rel = char.IsLower(op); char k = char.ToUpperInvariant(op);
                if (k == 'Z') { if (l != null) closed[closed.Count - 1] = true; p = start; l = null; last = k; continue; }
                if (k == 'M') { p = Pt(rel); l = null; Begin(); op = rel ? 'l' : 'L'; last = k; continue; }
                Begin();
                if (k == 'L') l.Add(p = Pt(rel));
                else if (k == 'H') { float x = N(); l.Add(p = new Vector2(rel ? p.x + x : x, p.y)); }
                else if (k == 'V') { float y = N(); l.Add(p = new Vector2(p.x, rel ? p.y + y : y)); }
                else if (k == 'C') { Vector2 a = Pt(rel), b = Pt(rel), c = Pt(rel); ctrl = b; Cubic(a, b, c); }
                else if (k == 'S') { Vector2 a = last == 'C' || last == 'S' ? 2 * p - ctrl : p, b = Pt(rel), c = Pt(rel); ctrl = b; Cubic(a, b, c); }
                else if (k == 'Q') { Vector2 q = Pt(rel), c = Pt(rel); Cubic(p + (q - p) * 2 / 3, c + (q - c) * 2 / 3, c); }
                else if (k == 'A') { float rx = N(), ry = N(); N(); bool large = Flag(), sweep = Flag(); Arc(l, p, p = Pt(rel), rx, ry, large, sweep); }
                else throw new FormatException("Tracé inconnu : " + op);
                last = k;
                if (!More() && i >= d.Length) break;
            }
        }
        static void Arc(List<Vector2> l, Vector2 a, Vector2 b, float rx, float ry, bool large, bool sweep)
        {
            Vector2 h = (a - b) / 2; float k = h.x * h.x / (rx * rx) + h.y * h.y / (ry * ry);
            if (k > 1) { rx *= Mathf.Sqrt(k); ry *= Mathf.Sqrt(k); k = 1; }
            float s = (large == sweep ? -1 : 1) * Mathf.Sqrt(Mathf.Max(0, (1 - k) / k));
            var c0 = new Vector2(s * rx * h.y / ry, -s * ry * h.x / rx); Vector2 c = c0 + (a + b) / 2;
            float t0 = Mathf.Atan2((h.y - c0.y) / ry, (h.x - c0.x) / rx), t1 = Mathf.Atan2((-h.y - c0.y) / ry, (-h.x - c0.x) / rx), dt = t1 - t0;
            if (sweep && dt < 0) dt += Mathf.PI * 2; if (!sweep && dt > 0) dt -= Mathf.PI * 2;
            int n = Mathf.Max(6, Mathf.CeilToInt(Mathf.Abs(dt) * 10));
            for (int i = 1; i <= n; i++) { float t = t0 + dt * i / n; l.Add(c + new Vector2(Mathf.Cos(t) * rx, Mathf.Sin(t) * ry)); }
        }
        // un trait devient la réunion de ses segments et de ses jointures
        static List<List<Vector2>> Outline(List<List<Vector2>> lines, List<bool> closed, float width, bool cap, bool join)
        {
            var o = new List<List<Vector2>>(); float r = width / 2;
            for (int q = 0; q < lines.Count; q++)
            {
                var l = lines[q]; int n = l.Count, segments = closed[q] ? n : n - 1;
                for (int i = 0; i < segments; i++)
                {
                    Vector2 a = l[i], b = l[(i + 1) % n], d = (b - a).normalized * r, s = new Vector2(-d.y, d.x);
                    if (d == Vector2.zero) continue;
                    o.Add(new List<Vector2> { a - s, b - s, b + s, a + s });
                }
                for (int i = 0; i < n; i++) if (closed[q] || i > 0 && i < n - 1 || cap) Ellipse(o, l[i].x, l[i].y, r, r);
            }
            return o;
        }
        // remplissage à règle non nulle, chaque ligne découpée en quatre
        static void Fill(Color[] image, List<List<Vector2>> shapes, Color color, bool oriented = false)
        {
            const float k = SIZE / 32f;
            var cover = new float[SIZE]; var hits = new List<(float x, int w)>();
            var turns = new int[shapes.Count];
            for (int s = 0; s < shapes.Count; s++)
            {
                float area = 0; var l = shapes[s];
                for (int i = 0; i < l.Count; i++) { Vector2 a = l[i], b = l[(i + 1) % l.Count]; area += a.x * b.y - b.x * a.y; }
                turns[s] = oriented && area < 0 ? -1 : 1;
            }
            for (int y = 0; y < SIZE; y++)
            {
                Array.Clear(cover, 0, SIZE); bool any = false;
                for (int q = 0; q < SUB; q++)
                {
                    float at = (y + (q + .5f) / SUB) / k; hits.Clear();
                    for (int s = 0; s < shapes.Count; s++)
                    {
                        var l = shapes[s];
                        for (int i = 0; i < l.Count; i++) { Vector2 a = l[i], b = l[i + 1 < l.Count ? i + 1 : 0]; if (a.y <= at != b.y <= at) hits.Add(((a.x + (at - a.y) / (b.y - a.y) * (b.x - a.x)) * k, (b.y > a.y ? 1 : -1) * turns[s])); }
                    }
                    if (hits.Count == 0) continue;
                    any = true; hits.Sort((u, v) => u.x.CompareTo(v.x)); int w = 0; float from = 0;
                    foreach (var h in hits) { if (w == 0) from = h.x; w += h.w; if (w == 0) Span(cover, from, h.x); }
                }
                if (any) for (int x = 0; x < SIZE; x++) if (cover[x] > 0) { float a = Mathf.Min(1, cover[x] / SUB) * color.a; ref Color c = ref image[y * SIZE + x]; c = new Color(color.r * a, color.g * a, color.b * a, a) + c * (1 - a); }
            }
        }
        static void Span(float[] cover, float a, float b)
        {
            a = Mathf.Clamp(a, 0, SIZE); b = Mathf.Clamp(b, 0, SIZE);
            for (int x = (int)a; x < b && x < SIZE; x++) cover[x] += Mathf.Min(b, x + 1) - Mathf.Max(a, x);
        }
    }
}
