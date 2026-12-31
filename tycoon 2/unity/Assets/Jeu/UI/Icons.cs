using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Vallee
{
    // Icônes vectorielles dessinées pour le jeu, sur une grille de 32 : js/ui/icons.js, tracés compris.
    public sealed class Art
    {
        public Color? fill, line;
        public double width, turn, size, y;
        public List<double[]> path = new List<double[]>();   // M x y · L x y · C x1 y1 x2 y2 x y · Z
        public string text;
        public List<Art> parts;
        public static Art operator +(Art a, Art b)
        {
            var r = new Art { parts = new List<Art>() };
            foreach (var x in new[] { a, b }) if (x.parts != null) r.parts.AddRange(x.parts); else r.parts.Add(x);
            return r;
        }
    }

    public static class Icons
    {
        const string N = "#17354a", R = "#d8493c", G = "#2f8a5f", O = "#ffbf3e", W = "#ffffff", B = "#2092f4", D = "#6d4a35";
        const double KAPPA = .5522847498;
        static Color Hex(string c, double alpha = 1) { var v = Tones.Hex(c == "#fff" ? W : c); return new Color((float)v[0], (float)v[1], (float)v[2], (float)alpha); }
        static Art p(string d, string f, double alpha = 1) => new Art { fill = Hex(f, alpha), path = Trace(d) };
        static Art l(string d, string c, double w = 2.6) => new Art { line = Hex(c), width = w, path = Trace(d) };
        static List<double[]> Oval(double x, double y, double a, double b)
        {
            double u = a * KAPPA, v = b * KAPPA;
            return new List<double[]> { new[] { 'M', x + a, y }, new[] { 'C', x + a, y + v, x + u, y + b, x, y + b }, new[] { 'C', x - u, y + b, x - a, y + v, x - a, y }, new[] { 'C', x - a, y - v, x - u, y - b, x, y - b }, new[] { 'C', x + u, y - b, x + a, y - v, x + a, y }, new double[] { 'Z' } };
        }
        static Art c(double x, double y, double r, string f) => new Art { fill = Hex(f), path = Oval(x, y, r, r) };
        static Art ell(double x, double y, double a, double b, string f) => new Art { fill = Hex(f), path = Oval(x, y, a, b) };
        static Art ring(double x, double y, double r, string c, double w) => new Art { line = Hex(c), width = w, path = Oval(x, y, r, r) };
        static Art r(double x, double y, double w, double h, double q, string f)
        {
            q = Math.Min(q, Math.Min(w, h) / 2);
            double k = q * (1 - KAPPA), X = x + w, Y = y + h;
            return new Art { fill = Hex(f), path = new List<double[]> { new[] { 'M', x + q, y }, new[] { 'L', X - q, y }, new[] { 'C', X - k, y, X, y + k, X, y + q }, new[] { 'L', X, Y - q }, new[] { 'C', X, Y - k, X - k, Y, X - q, Y }, new[] { 'L', x + q, Y }, new[] { 'C', x + k, Y, x, Y - k, x, Y - q }, new[] { 'L', x, y + q }, new[] { 'C', x, y + k, x + k, y, x + q, y }, new double[] { 'Z' } } };
        }
        static Art text(double y, double size, string color, string what) => new Art { text = what, y = y, size = size, fill = Hex(color) };
        static Art TURN(double angle, Art a)
        {
            double t = angle * Math.PI / 180, cs = Math.Cos(t), sn = Math.Sin(t);
            foreach (var x in a.parts ?? new List<Art> { a })
                foreach (var s in x.path)
                    for (int i = 1; i < s.Length; i += 2) { double u = s[i] - 16, v = s[i + 1] - 16; s[i] = 16 + u * cs - v * sn; s[i + 1] = 16 + u * sn + v * cs; }
            return a;
        }
        static Art Each(int n, Func<int, Art> make) { var a = make(0); for (int i = 1; i < n; i++) a += make(i); return a; }
        static Art flake(string col) => Each(3, a => TURN(a * 60, l("M16 4v24M12.5 6.5L16 10l3.5-3.5M12.5 25.5L16 22l3.5 3.5", col, 2.5)));
        static Art star(string f) => p("M16 3.2l3.9 8 8.8 1.2-6.4 6.1 1.6 8.7-7.9-4.2-7.9 4.2 1.6-8.7-6.4-6.1 8.8-1.2z", f);
        static Art s(Art a) => a;

        // Un tracé SVG : M L H V C S A Z, en absolu ou en relatif.
        static List<double[]> Trace(string d)
        {
            var r = new List<double[]>();
            int i = 0;
            double x = 0, y = 0, sx = 0, sy = 0, cx = 0, cy = 0;
            char op = 'M';
            bool More() { while (i < d.Length && (d[i] == ' ' || d[i] == ',')) i++; return i < d.Length && (char.IsDigit(d[i]) || d[i] == '-' || d[i] == '.'); }
            double Num()
            {
                More();
                int from = i;
                bool dot = false;
                if (d[i] == '-') i++;
                while (i < d.Length && (char.IsDigit(d[i]) || d[i] == '.' && !dot)) { if (d[i] == '.') dot = true; i++; }
                return double.Parse(d.Substring(from, i - from), NumberStyles.Float, CultureInfo.InvariantCulture);
            }
            while (true)
            {
                if (!More()) { if (i >= d.Length) return r; op = d[i++]; }
                bool rel = char.IsLower(op);
                double ox = rel ? x : 0, oy = rel ? y : 0;
                switch (char.ToUpperInvariant(op))
                {
                    case 'M': x = ox + Num(); y = oy + Num(); sx = x; sy = y; r.Add(new[] { 'M', x, y }); op = rel ? 'l' : 'L'; cx = x; cy = y; break;
                    case 'L': x = ox + Num(); y = oy + Num(); r.Add(new[] { 'L', x, y }); cx = x; cy = y; break;
                    case 'H': x = ox + Num(); r.Add(new[] { 'L', x, y }); cx = x; cy = y; break;
                    case 'V': y = oy + Num(); r.Add(new[] { 'L', x, y }); cx = x; cy = y; break;
                    case 'C': { double a = ox + Num(), b = oy + Num(); cx = ox + Num(); cy = oy + Num(); x = ox + Num(); y = oy + Num(); r.Add(new[] { 'C', a, b, cx, cy, x, y }); break; }
                    case 'S': { double a = 2 * x - cx, b = 2 * y - cy; cx = ox + Num(); cy = oy + Num(); x = ox + Num(); y = oy + Num(); r.Add(new[] { 'C', a, b, cx, cy, x, y }); break; }
                    case 'A':
                    {
                        double q = Num(), q2 = Num(); Num();
                        bool big = Num() != 0, sweep = Num() != 0;
                        double nx = ox + Num(), ny = oy + Num();
                        Arc(r, x, y, nx, ny, q, q2, big, sweep);
                        x = cx = nx; y = cy = ny;
                        break;
                    }
                    case 'Z': r.Add(new double[] { 'Z' }); x = cx = sx; y = cy = sy; break;
                    default: throw new FormatException("tracé inconnu « " + op + " » dans " + d);
                }
            }
        }
        static void Arc(List<double[]> r, double x, double y, double X, double Y, double a, double b, bool big, bool sweep)
        {
            double ux = (x - X) / 2, uy = (y - Y) / 2, l = ux * ux / (a * a) + uy * uy / (b * b);
            if (l > 1) { a *= Math.Sqrt(l); b *= Math.Sqrt(l); }
            double num = a * a * b * b - a * a * uy * uy - b * b * ux * ux, den = a * a * uy * uy + b * b * ux * ux, k = den == 0 ? 0 : Math.Sqrt(Math.Max(0, num / den)) * (big == sweep ? -1 : 1);
            double px = k * a * uy / b, py = -k * b * ux / a, mx = px + (x + X) / 2, my = py + (y + Y) / 2;
            double t = Math.Atan2((uy - py) / b, (ux - px) / a), e = Math.Atan2((-uy - py) / b, (-ux - px) / a), turn = e - t;
            if (sweep && turn < 0) turn += 2 * Math.PI;
            if (!sweep && turn > 0) turn -= 2 * Math.PI;
            int n = Math.Max(1, (int)Math.Ceiling(Math.Abs(turn) / (Math.PI / 2) - 1e-6));
            double step = turn / n, h = 4 / 3.0 * Math.Tan(step / 4);
            for (int i = 0; i < n; i++)
            {
                double p0 = t + step * i, p1 = p0 + step;
                r.Add(new[] { 'C', mx + a * (Math.Cos(p0) - h * Math.Sin(p0)), my + b * (Math.Sin(p0) + h * Math.Cos(p0)), mx + a * (Math.Cos(p1) + h * Math.Sin(p1)), my + b * (Math.Sin(p1) - h * Math.Cos(p1)), mx + a * Math.Cos(p1), my + b * Math.Sin(p1) });
            }
        }

        public static void Draw(Painter2D pen, string name, Rect at)
        {
            float k = Mathf.Min(at.width, at.height) / 32;
            Vector2 o = at.center - new Vector2(16, 16) * k;
            Vector2 V(double[] s, int i) => o + new Vector2((float)s[i], (float)s[i + 1]) * k;
            var art = All[name];
            foreach (var a in art.parts ?? new List<Art> { art })
            {
                if (a.text != null) continue;
                pen.BeginPath();
                foreach (var s in a.path)
                    switch ((char)s[0])
                    {
                        case 'M': pen.MoveTo(V(s, 1)); break;
                        case 'L': pen.LineTo(V(s, 1)); break;
                        case 'C': pen.BezierCurveTo(V(s, 1), V(s, 3), V(s, 5)); break;
                        default: pen.ClosePath(); break;
                    }
                if (a.fill is Color f) { pen.fillColor = f; pen.Fill(FillRule.NonZero); }
                if (a.line is Color c) { pen.strokeColor = c; pen.lineWidth = (float)a.width * k; pen.lineCap = LineCap.Round; pen.lineJoin = LineJoin.Round; pen.Stroke(); }
            }
        }
        // Le seul mot de l'icône, s'il y en a un : l'interface l'écrit avec sa police.
        public static Art Word(string name) { var a = All[name]; if (a.text != null) return a; return a.parts?.Find(x => x.text != null); }

        public static readonly Dictionary<string, Art> All = new Dictionary<string, Art> {
            { "piece", s(c(16, 16, 13, "#e79a17") + c(16, 15, 12, O) + c(16, 15, 8.4, "#ffd978") + p("M16 8.8l3.6 5h-1.5l2.4 3.6h-9l2.4-3.6h-1.5z", "#c97f10") + r(15, 17.4, 2, 3, .5, "#c97f10")) },
            { "flocon", s(flake(W)) }, { "flocon-bleu", s(flake("#178b8b")) },
            { "ticket", s(p("M4 9h24v5a3 3 0 0 0 0 5v5H4v-5a3 3 0 0 0 0-5z", O) + p("M9 13h9v2.4H9zM9 17.6h6V20H9z", "#b3740b") + l("M22 11v11", "#b3740b", 1.6)) },
            { "sapin", s(r(14, 24, 4, 5, 1, D) + p("M16 3l7 9h-3.4l5 6.4H21l5 6H6l5-6H7.4l5-6.4H9z", G) + p("M16 3l3.2 4.2-1.8 1.4L16 7.4l-1.6 1.2-1.6-1.4z", W) + c(12.6, 17, 1.6, R) + c(19, 14, 1.5, O) + c(18, 21, 1.6, "#66b8ff")) },
            { "filet", s(TURN(38, p("M13 28h6l2-14-5-12-5 12z", G) + l("M11.6 14.5l8.6 4M12.4 20l7.4 3.4M20.4 14.5l-8.6 4M19.8 20l-7 3.4M13.6 9l5 2.4M18.4 9l-5 2.4", W, 1.5) + r(14.4, 27, 3.2, 3.6, 1, D))) },
            { "tasse", s(p("M6 12h17v10a5 5 0 0 1-5 5h-7a5 5 0 0 1-5-5z", R) + l("M23.4 14.6h1.4a3.6 3.6 0 0 1 0 7.2h-1.6", R, 2.5) + ell(14.5, 12, 8.5, 2.9, "#6b3f2a") + c(12, 11, 2.5, W) + c(16.8, 11.4, 2.2, W) + l("M11 6c-1.6-1.6 1.4-2.2 0-4M17 6c-1.6-1.6 1.4-2.2 0-4", "#9fb3c1", 1.8)) },
            { "couronne", s(ring(16, 15, 8.6, G, 6) + Each(5, i => c(16 + 8.6 * Math.Cos(i * 1.257 - 1.1), 15 + 8.6 * Math.Sin(i * 1.257 - 1.1), 1.7, i % 2 != 0 ? O : R)) + p("M16 23l-6 -2.6v7.4zM16 23l6-2.6v7.4z", R) + c(16, 24, 2, "#a8302a")) },
            { "gaufre", s(r(4, 8, 24, 20, 4, "#e0a24c") + Each(4, i => Each(3, j => r(7 + i * 5, 11.6 + j * 5, 3.4, 3.4, .8, "#a96a2b"))) + p("M9 9c0-5 4-3 5-6 2 3 7-1 8 6 1 4-13 4-13 0z", W) + c(16.5, 4.4, 2, R)) },
            { "boule", s(r(13.4, 3, 5.2, 4.4, 1, O) + c(16, 17.6, 10.6, R) + p("M5.7 15.4c6 3.2 14.6 3.2 20.6 0v4.4c-6 3.2-14.6 3.2-20.6 0z", O) + c(12.4, 11.8, 2, "#ffb0a6")) },
            { "toilettes", s(c(10, 7.4, 3.4, B) + p("M5.6 12.4h8.8v8.2h-2v7H7.6v-7h-2z", B) + c(22, 7.4, 3.4, R) + p("M22 11.8l5.4 10.2h-3.2v5.6h-4.4V22h-3.2z", R)) },
            { "renne", s(l("M10 12C7 10 6 7 6.6 3.6M7 8L3.8 6.6M22 12c3-2 4-5 3.4-8.4M25 8l3.2-1.4", D, 2.4) + p("M9 14c0-5 14-5 14 0 0 7-3 14-7 14s-7-7-7-14z", "#b98658") + p("M9 14l-5-1.6 2.4 4zM23 14l5-1.6-2.4 4z", "#a9764c") + c(12.8, 16, 1.4, N) + c(19.2, 16, 1.4, N) + c(16, 23, 3.2, R)) },
            { "patin", s(p("M9 4h9v9l6 3c2.4 1.2 3 3 3 6H7c1.6-6 2-12 2-18z", "#eef3f8") + p("M9 4h9v3.2H9z", R) + l("M12 11h6M12 14.6h7", "#8fa3b2", 1.7) + l("M5 27.4h22c1.4 0 2-.800 2-2M11 22v5M22 22v5", "#4d5d73", 2.2)) },
            { "couverts", s(c(16, 17, 10, "#eef3f8") + c(16, 17, 6.4, "#d98a3c") + p("M4 4v7a2.6 2.6 0 0 0 1.6 2.3V28h2.2V13.3A2.6 2.6 0 0 0 9.4 11V4H8v6H7.3V4H6v6h-.700V4zM25 4c-2 2-2.4 6-2.2 11h1.8v13h2.4V4z", N)) },
            { "verre", s(c(19, 12, 8.4, "#66b8ff") + c(16, 9, 2.2, "#d9f0ff") + l("M4 28L13.4 17.6", "#4d5d73", 2.8) + p("M11.6 15.8l4 4-3 1.6-2.6-2.6z", "#ff8a30")) },
            { "train", s(r(4, 14, 15, 9, 3, R) + r(17, 6, 10, 17, 2, G) + r(19.6, 9, 5, 5, 1, "#d9eeff") + r(7, 7, 4, 8, 1, N) + c(9, 25, 3.6, N) + c(17, 25, 3.6, N) + c(24.6, 25, 3.6, N) + c(9, 25, 1.4, O) + c(17, 25, 1.4, O) + c(24.6, 25, 1.4, O) + c(8, 4, 2, "#cfdbe4")) },
            { "bonnet", s(p("M6 21C7 11 13 5 20 5c4 0 7 3 8 8l-3.6 1c-.700-1.7-1.5-2.5-2.4-2.7C24 14 25 18 25 21z", R) + c(27, 15.4, 3, "#f0f4f8") + r(4, 20, 23, 7, 3.5, "#f6f9fc")) },
            { "etoile", s(star(O)) }, { "vide", s(star("#dbe5ec")) },
            { "parking", s(r(4, 4, 24, 24, 6, B) + p("M12 9h5.6a5 5 0 0 1 0 10.2h-2.4V24H12zm3.2 3v4.3h2.2a2.15 2.15 0 0 0 0-4.3z", W)) },
            { "navette", s(r(3, 8, 26, 15, 3, R) + r(5.6, 10.6, 5.4, 5.4, 1, "#d9eeff") + r(12.6, 10.6, 5.4, 5.4, 1, "#d9eeff") + r(19.6, 10.6, 6.8, 5.4, 1, "#d9eeff") + c(9.6, 23.6, 3.2, N) + c(22.4, 23.6, 3.2, N)) },
            { "terrain", s(p("M3 24L16 30l13-6-13-6z", "#cfe3ee") + p("M3 24v-2l13-6 13 6v2l-13 6z", "#eef5fa") + p("M10 6l4.6 7h-2.4l3.4 5H4.4l3.4-5H5.4z", G) + p("M21 9l4 6h-2l3 4.6H16l3-4.6h-2z", "#377a58")) },
            { "equipe", s(c(11, 10, 4.6, "#f0bd97") + p("M6 9.4a5 5 0 0 1 10 0z", R) + p("M3 27c0-7 3-10 8-10s8 3 8 10z", B) + c(22.6, 13, 3.7, "#c98f66") + p("M18.6 12.4a4 4 0 0 1 8 0z", G) + p("M20.6 27c0-4-.600-6-1.8-8 5-2 10.2 0 10.2 8z", "#ff8a30")) },
            { "agrandir", s(p("M5 28V15l11-9 11 9v13z", "#c79664") + p("M3 15.6L16 4.4l13 11.2-2 2.4L16 8.4 5 18z", R) + p("M16 13l6 6h-3.4v6h-5.2v-6H10z", W)) },
            { "livre", s(p("M4 6c5-1.6 9-1 12 1.4V27c-3-2.2-7-2.8-12-1.4z", "#ff8a30") + p("M28 6c-5-1.6-9-1-12 1.4V27c3-2.2 7-2.8 12-1.4z", "#ffb072") + l("M7.4 11c2-.300 4 0 5.6.800M7.4 15.6c2-.300 4 0 5.6.800M24.6 11c-2-.300-4 0-5.6.800", W, 1.7)) },
            { "liste", s(p("M8 4l5 7h-2.6l3.6 5H2l3.6-5H3z", W) + r(17, 8, 12, 3.6, 1.8, W) + p("M8 17l5 7h-2.6l2.4 4H3.2l2.4-4H3z", W, .75) + r(17, 21, 12, 3.6, 1.8, W)) },
            { "reglages", s(Each(4, a => TURN(a * 45, r(13.2, 3, 5.6, 26, 2, N))) + c(16, 16, 9, N) + c(16, 16, 4.2, "#fff9ec")) },
            { "fermer", s(l("M6 6l20 20M26 6L6 26", N, 5)) }, { "centrer", s(ring(16, 16, 8, N, 2.8) + c(16, 16, 3, R) + l("M16 3v5M16 24v5M3 16h5M24 16h5", N, 2.8)) },
            { "double", s(c(16, 16, 13, "#fff3cf") + text(21.6, 14.5, N, "×2")) },
            { "cible", s(c(16, 16, 12.5, R) + c(16, 16, 8.6, W) + c(16, 16, 4.8, R) + l("M16 16L27 5", N, 2.4)) },
            { "personne", s(c(16, 10, 5.4, "#f0bd97") + p("M10.4 9a5.6 5.6 0 0 1 11.2 0z", G) + c(16, 3.6, 1.8, W) + p("M6 28c0-8 4-11 10-11s10 3 10 11z", R) + r(11, 16, 10, 3, 1.5, O)) },
            { "cadeau", s(r(4, 13, 24, 15, 2.5, R) + r(3, 9, 26, 6, 2, "#ef6a5d") + r(13.6, 9, 4.8, 19, 0, O) + l("M16 9c-7 0-7-7-3-6 2 .600 3 6 3 6s1-5.4 3-6c4-1 4 6-3 6z", O, 2.6)) },
            { "traineau", s(p("M5 10c6 0 6 5 11 5h9l2-6h3l-3 13H9c-4 0-5-5-5-12z", R) + l("M4 27h20c4 0 6-2 5-5M10 22v5M21 22v5", "#cd8c17", 2.2) + r(10, 6, 7, 7, 1, G) + r(12.8, 6, 1.5, 7, 0, O)) },
            { "note", s(l("M12 24V7l14-3v17", N, 2.6) + c(8.8, 24, 4, B) + c(22.8, 21, 4, B)) },
            { "son", s(p("M4 12h6l8-7v22l-8-7H4z", N) + l("M22 11.5c2.6 2.6 2.6 6.4 0 9M25.6 7.6c5 5 5 11.8 0 16.8", B, 2.5)) },
            { "calme", s(l("M4 12c5-6 8 5 13 0 4-4 7-2 11 0M4 21c5-6 8 5 13 0 4-4 7-2 11 0", B, 3)) },
            { "texte", s(text(24, 23, N, "Aa")) },
            { "neige", s(flake(B)) }, { "infini", s(l("M10.5 21a5 5 0 1 1 0-10c5 0 6 10 11 10a5 5 0 1 0 0-10c-5 0-6 10-11 10z", "#18ad74", 3.2)) },
            { "disque", s(r(4, 4, 24, 24, 4, B) + r(10, 4, 12, 9, 1, W) + r(8, 17, 16, 11, 2, "#d9eeff")) }, { "poubelle", s(p("M7 10h18l-1.6 17a2 2 0 0 1-2 1.8H10.6a2 2 0 0 1-2-1.8z", R) + r(5, 6, 22, 3.4, 1.7, N) + r(12, 3, 8, 4, 1.5, N)) },
            { "aide", s(c(16, 16, 13, B) + text(23, 20, W, "?")) },
            { "crayon", s(p("M5 27l1.6-7L21 5.6a3 3 0 0 1 4.4 0l1 1a3 3 0 0 1 0 4.4L12 25.4z", O) + p("M5 27l1.6-7 5.4 5.4z", N)) },
            { "pointe", p("M0 0h32L16 16z", N) }, { "pointe-verte", p("M0 0h32L16 16z", "#0f7d53") },
            { "calendrier", s(r(4, 6, 24, 22, 4, W) + r(4, 6, 24, 7, 3, R) + r(9, 3, 3, 6, 1.5, N) + r(20, 3, 3, 6, 1.5, N) + p("M16 14.5l4 5.5h-2l3 4.5H11l3-4.5h-2z", G)) }
        };
    }
}
