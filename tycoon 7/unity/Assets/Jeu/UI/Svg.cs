// Trace les pictogrammes SVG d'Icons.cs avec Painter2D : chemins, cercles, ellipses, rectangles, groupes.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace ClesEnMain
{
    // Un petit lecteur de balises, suffisant pour ce que Pages.cs et Icons.cs écrivent.
    public sealed class Noeud
    {
        public string tag, texte, brut; public readonly Dictionary<string, string> attributs = new Dictionary<string, string>(); public readonly List<Noeud> enfants = new List<Noeud>();
        public string this[string k] => attributs.TryGetValue(k, out var v) ? v : null;
        static string Clair(string s) => s.IndexOf('&') < 0 ? s : s.Replace("&lt;", "<").Replace("&gt;", ">").Replace("&quot;", "\"").Replace("&amp;", "&");
        // `svg` : descend aussi dans les images, laissées d'un bloc sinon.
        public static Noeud Lire(string s, bool svg = false)
        {
            var racine = new Noeud { tag = "" }; var pile = new Stack<Noeud>(); pile.Push(racine); int i = 0;
            while (i < s.Length)
            {
                if (s[i] != '<') { int f = s.IndexOf('<', i); if (f < 0) f = s.Length; string t = s.Substring(i, f - i); if (t.Trim().Length > 0 || t.Length > 0 && t.IndexOf('\n') < 0 && pile.Peek().enfants.Count > 0) pile.Peek().enfants.Add(new Noeud { texte = Clair(t) }); i = f; continue; }
                if (s[i + 1] == '/') { i = s.IndexOf('>', i) + 1; pile.Pop(); continue; }
                int d = ++i; while (char.IsLetterOrDigit(s[i])) i++; var n = new Noeud { tag = s.Substring(d, i - d) }; pile.Peek().enfants.Add(n); bool seul = n.tag == "br" || n.tag == "input";
                while (s[i] != '>')
                {
                    if (s[i] == '/') { seul = true; i++; continue; } if (s[i] == ' ') { i++; continue; }
                    int k = i; while (s[i] != '=' && s[i] != ' ' && s[i] != '>' && s[i] != '/') i++; string nom = s.Substring(k, i - k), v = "";
                    if (s[i] == '=') { int f = s.IndexOf('"', i + 2); v = s.Substring(i + 2, f - i - 2); i = f + 1; }
                    n.attributs[nom] = Clair(v);
                }
                i++;
                if (n.tag == "svg" && !svg) { int f = s.IndexOf("</svg>", i, StringComparison.Ordinal) + 6; n.brut = s.Substring(d - 1, f - d + 1); i = f; continue; }
                if (!seul) pile.Push(n);
            }
            return racine;
        }
    }

    public sealed class Svg : VisualElement
    {
        sealed class Trait { public readonly List<(char, Vector2, Vector2, Vector2)> pas = new List<(char, Vector2, Vector2, Vector2)>(); public Color? fond, bord; public bool fondCourant, bordCourant; public float largeur = 1; public LineCap bout; public LineJoin angle; public string texte; public float corps; }
        sealed class Dessin { public float boite; public readonly List<Trait> traits = new List<Trait>(); }
        static readonly Dictionary<string, Dessin> cache = new Dictionary<string, Dessin>();
        readonly Dessin dessin; readonly bool gris; readonly float opacite = 1; public Color? fond; public float saturation = 1;   // fond : couleur unie derrière, pour une transparence de groupe exacte

        public Svg(string source, bool gris = false, float opacite = 1)
        {
            if (!cache.TryGetValue(source, out dessin)) cache[source] = dessin = Lire(source); this.gris = gris; this.opacite = opacite; pickingMode = PickingMode.Ignore; AddToClassList("svg"); generateVisualContent += Tracer;
            foreach (var t in dessin.traits) if (t.texte != null) { var l = new Label(t.texte) { pickingMode = PickingMode.Ignore }; l.AddToClassList("svg-texte"); l.style.color = t.fond ?? Color.black; Add(l); RegisterCallback<GeometryChangedEvent>(e => l.style.fontSize = Echelle * t.corps); }
        }
        float Echelle => Mathf.Min(contentRect.width, contentRect.height) / dessin.boite;

        static float F(string s, float defaut = 0) => s == null ? defaut : float.Parse(s, CultureInfo.InvariantCulture);
        public static Color C(string hex) { Rvb c = hex; return new Color((float)c.r / 255, (float)c.v / 255, (float)c.b / 255, 1); }
        static Dessin Lire(string source)
        {
            var svg = Noeud.Lire(source, true).enfants[0]; var d = new Dessin { boite = F(svg["viewBox"].Split(' ')[2]) };
            Descendre(svg, d, new Dictionary<string, string>(), Vector2.zero, 1, 1); return d;
        }
        static void Descendre(Noeud n, Dessin d, Dictionary<string, string> herite, Vector2 dec, float ech, float alpha)
        {
            foreach (var e in n.enfants)
            {
                if (e.tag == null || e.tag == "clipPath") continue;      // le portrait est coupé par le rond de son cadre (Hud.uss)
                var a = new Dictionary<string, string>(herite); foreach (var k in e.attributs) if (k.Key != "opacity") a[k.Key] = k.Value; float al = alpha * F(e["opacity"], 1); Vector2 o = dec; float s = ech;
                if (e["transform"] != null) foreach (var m in e["transform"].Split(')')) { int p = m.IndexOf('('); if (p < 0) continue; var v = m.Substring(p + 1).Trim().Split(' '); if (m.Contains("translate")) o += s * new Vector2(F(v[0]), F(v[1])); else if (m.Contains("scale")) s *= F(v[0]); }
                if (e.tag == "g") { Descendre(e, d, a, o, s, al); continue; }
                var t = new Trait(); string G(string k) => a.TryGetValue(k, out var v) ? v : null; Color A(string h) { var c = C(h); c.a = al; return c; }
                string f = G("fill") ?? "#000", b = G("stroke"); if (f == "currentColor") t.fondCourant = true; else if (f != "none") t.fond = A(f); if (b == "currentColor") t.bordCourant = true; else if (b != null && b != "none") t.bord = A(b);
                t.largeur = F(G("stroke-width"), 1) * s; t.bout = G("stroke-linecap") == "round" ? LineCap.Round : LineCap.Butt; t.angle = G("stroke-linejoin") == "round" ? LineJoin.Round : LineJoin.Miter;
                Vector2 P(float x, float y) => o + s * new Vector2(x, y); void Pas(char c, Vector2 p, Vector2 q = default, Vector2 r = default) => t.pas.Add((c, p, q, r));
                void Ellipse(float x, float y, float rx, float ry) { const float K = .5522848f; Pas('M', P(x + rx, y)); Pas('C', P(x + rx, y + ry * K), P(x + rx * K, y + ry), P(x, y + ry)); Pas('C', P(x - rx * K, y + ry), P(x - rx, y + ry * K), P(x - rx, y)); Pas('C', P(x - rx, y - ry * K), P(x - rx * K, y - ry), P(x, y - ry)); Pas('C', P(x + rx * K, y - ry), P(x + rx, y - ry * K), P(x + rx, y)); Pas('Z', default); }
                switch (e.tag)
                {
                    case "circle": Ellipse(F(e["cx"]), F(e["cy"]), F(e["r"]), F(e["r"])); break;
                    case "ellipse": Ellipse(F(e["cx"]), F(e["cy"]), F(e["rx"]), F(e["ry"])); break;
                    case "rect":
                    {
                        float x = F(e["x"]), y = F(e["y"]), w = F(e["width"]), h = F(e["height"]), r = F(e["rx"]), k = r * (1 - .5522848f);
                        Pas('M', P(x + r, y)); Pas('L', P(x + w - r, y)); if (r > 0) Pas('C', P(x + w - k, y), P(x + w, y + k), P(x + w, y + r)); Pas('L', P(x + w, y + h - r)); if (r > 0) Pas('C', P(x + w, y + h - k), P(x + w - k, y + h), P(x + w - r, y + h));
                        Pas('L', P(x + r, y + h)); if (r > 0) Pas('C', P(x + k, y + h), P(x, y + h - k), P(x, y + h - r)); Pas('L', P(x, y + r)); if (r > 0) Pas('C', P(x, y + k), P(x + k, y), P(x + r, y)); Pas('Z', default); break;
                    }
                    case "path": Chemin(e["d"], (c, p, q, r) => Pas(c, P(p.x, p.y), P(q.x, q.y), P(r.x, r.y))); break;
                    case "text": t.texte = e.enfants[0].texte; t.corps = F(e["font-size"]); break;
                }
                d.traits.Add(t);
            }
        }
        // Commandes de chemin, ramenées à des segments et des courbes en coordonnées absolues.
        static void Chemin(string s, Action<char, Vector2, Vector2, Vector2> pas)
        {
            int i = 0; char cmd = ' '; Vector2 p = default, debut = default, dernier = default;
            void Blanc() { while (i < s.Length && (s[i] == ' ' || s[i] == ',')) i++; }
            float N() { Blanc(); int d = i; if (s[i] == '-' || s[i] == '+') i++; bool point = false; while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.' && !point)) { if (s[i] == '.') point = true; i++; } return float.Parse(s.Substring(d, i - d), CultureInfo.InvariantCulture); }
            float Drapeau() { Blanc(); return s[i++] == '1' ? 1 : 0; }
            while (true)
            {
                Blanc(); if (i >= s.Length) return; if (char.IsLetter(s[i])) cmd = s[i++]; bool rel = char.IsLower(cmd); Vector2 b = rel ? p : default; char C = char.ToUpper(cmd);
                switch (C)
                {
                    case 'M': p = b + new Vector2(N(), N()); debut = p; pas('M', p, default, default); cmd = rel ? 'l' : 'L'; break;
                    case 'L': p = b + new Vector2(N(), N()); pas('L', p, default, default); break;
                    case 'H': p = new Vector2((rel ? p.x : 0) + N(), p.y); pas('L', p, default, default); break;
                    case 'V': p = new Vector2(p.x, (rel ? p.y : 0) + N()); pas('L', p, default, default); break;
                    case 'C': { var q = b + new Vector2(N(), N()); var r = b + new Vector2(N(), N()); p = b + new Vector2(N(), N()); dernier = r; pas('C', q, r, p); continue; }
                    case 'S': { var q = 2 * p - dernier; var r = b + new Vector2(N(), N()); p = b + new Vector2(N(), N()); dernier = r; pas('C', q, r, p); continue; }
                    case 'A': { float rx = N(), ry = N(), tour = N(), grand = Drapeau(), sens = Drapeau(); var f = b + new Vector2(N(), N()); Arc(p, f, rx, ry, grand > 0, sens > 0, pas); _ = tour; p = f; break; }
                    case 'Z': p = debut; pas('Z', default, default, default); break;
                    default: throw new FormatException("chemin SVG : " + cmd);
                }
                dernier = p;
            }
        }
        static void Arc(Vector2 a, Vector2 b, float rx, float ry, bool grand, bool sens, Action<char, Vector2, Vector2, Vector2> pas)
        {
            double x = (a.x - b.x) / 2, y = (a.y - b.y) / 2, l = x * x / (rx * rx) + y * y / (ry * ry), X = rx, Y = ry; if (l > 1) { X *= Math.Sqrt(l); Y *= Math.Sqrt(l); }
            double k = Math.Sqrt(Math.Max(0, (X * X * Y * Y - X * X * y * y - Y * Y * x * x) / (X * X * y * y + Y * Y * x * x))) * (grand == sens ? -1 : 1), cx = k * X * y / Y, cy = -k * Y * x / X, mx = cx + (a.x + b.x) / 2, my = cy + (a.y + b.y) / 2;
            double t0 = Math.Atan2((y - cy) / Y, (x - cx) / X), t1 = Math.Atan2((-y - cy) / Y, (-x - cx) / X), d = t1 - t0; if (sens && d < 0) d += 2 * Math.PI; if (!sens && d > 0) d -= 2 * Math.PI;
            int n = (int)Math.Ceiling(Math.Abs(d) / (Math.PI / 2) - 1e-6); double e = d / n, h = 4 / 3.0 * Math.Tan(e / 4);
            for (int i = 0; i < n; i++)
            {
                double u = t0 + i * e, v = u + e; Vector2 Q(double c, double s) => new Vector2((float)(mx + X * c), (float)(my + Y * s));
                pas('C', Q(Math.Cos(u) - h * Math.Sin(u), Math.Sin(u) + h * Math.Cos(u)), Q(Math.Cos(v) + h * Math.Sin(v), Math.Sin(v) - h * Math.Cos(v)), Q(Math.Cos(v), Math.Sin(v)));
            }
        }

        Color Teinte(Color c) { if (gris) { float g = c.r * .2126f + c.g * .7152f + c.b * .0722f; c = new Color(g, g, g, c.a); } if (saturation < 1) c = Desaturer(c, saturation); if (fond is Color f) { float a = c.a; c = Color.Lerp(f, c, opacite); c.a = a; } else c.a *= opacite; return c; }
        public static Color Desaturer(Color c, float k) { float l = c.r * .213f + c.g * .715f + c.b * .072f; return new Color(l + (c.r - l) * k, l + (c.g - l) * k, l + (c.b - l) * k, c.a); }
        void Tracer(MeshGenerationContext m)
        {
            var g = m.painter2D; var r = contentRect; float s = Echelle; if (s <= 0 || float.IsNaN(s)) return; var o = r.position + (r.size - Vector2.one * (dessin.boite * s)) / 2;
            foreach (var t in dessin.traits)
            {
                if (t.texte != null) continue; g.BeginPath();
                foreach (var (c, p, q, f) in t.pas) if (c == 'M') g.MoveTo(o + p * s); else if (c == 'L') g.LineTo(o + p * s); else if (c == 'C') g.BezierCurveTo(o + p * s, o + q * s, o + f * s); else g.ClosePath();
                if (t.fond != null || t.fondCourant) { g.fillColor = Teinte(t.fondCourant ? resolvedStyle.color : t.fond.Value); g.Fill(); }
                if (t.bord != null || t.bordCourant) { g.strokeColor = Teinte(t.bordCourant ? resolvedStyle.color : t.bord.Value); g.lineWidth = t.largeur * s; g.lineCap = t.bout; g.lineJoin = t.angle; g.Stroke(); }
            }
        }
    }
}
