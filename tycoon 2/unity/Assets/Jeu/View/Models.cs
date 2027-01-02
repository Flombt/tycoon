using System;
using System.Collections.Generic;

namespace Vallee
{
    // Tous les modèles sont calculés ici, en facettes. Repère : x à droite, y en haut, z vers le fond ; façade en z = 0.
    // Traduit de js/view/models.js, sans UnityEngine : Tests/ compare chaque sommet au web.
    public static class Tones
    {
        public const string snow = "#f6f9fe", wood = "#a8734a", dark = "#6d4a35", plank = "#c79664", red = "#cf4334", green = "#2f8a5f", pine = "#2c6b52", cream = "#fff0d4",
            gold = "#ffc23d", light = "#ffd98a", stone = "#9aa5b4", slate = "#4d5d73", navy = "#24415c", ice = "#bfe6f5", white = "#ffffff", brick = "#a85a44", teal = "#2fa59a";
        public static readonly string[] BULBS = { "#ff6a56", "#ffd05a", "#63d58c", "#66b8ff", "#ff9ed2" };
        // La même couleur, plus sombre ou plus claire.
        public static string Shade(string c, double k)
        {
            string r = "#";
            for (int i = 1; i < 7; i += 2) r += ((int)Math.Max(0, Math.Min(255, Js.Round(Convert.ToInt32(c.Substring(i, 2), 16) * k)))).ToString("x2");
            return r;
        }
        static readonly Dictionary<string, double[]> cache = new Dictionary<string, double[]>();
        public static double[] Hex(string c)
        {
            if (cache.TryGetValue(c, out var v)) return v;
            return cache[c] = new[] { Convert.ToInt32(c.Substring(1, 2), 16) / 255.0, Convert.ToInt32(c.Substring(3, 2), 16) / 255.0, Convert.ToInt32(c.Substring(5, 2), 16) / 255.0 };
        }
    }

    public sealed class Model
    {
        public const int PLAIN = 0, TINT = 1, GLOW = 2, GLOWTINT = 3, SNOW = 4;
        const double PI = Math.PI;
        // Dix nombres par sommet : position, normale, couleur, genre.
        public readonly List<double> v = new List<double>();
        double ox, oy, oz, oa, ok = 1;

        static P V(double x, double y, double z) => new P(x, y, z);
        static double Cos(double a) => Math.Cos(a);
        static double Sin(double a) => Math.Sin(a);

        // Déplace, tourne (cap) et met à l'échelle tout ce que `f` ajoute.
        public Model At(double x, double y, double z, double yaw, double k, Action<Model> f)
        {
            double a = ox, b = oy, c = oz, d = oa, e = ok, cs = Cos(oa), sn = Sin(oa), q = ok;
            ox += (x * cs + z * sn) * q; oy += y * q; oz += (z * cs - x * sn) * q;
            oa += yaw; ok = q * k;
            f(this);
            ox = a; oy = b; oz = c; oa = d; ok = e;
            return this;
        }
        // Un polygone convexe ; `inside` sert à tourner la normale vers l'extérieur.
        public Model Face(P[] pts, string color, int kind = 0, P? inside = null)
        {
            P a = pts[0], b = pts[1], c = pts[2];
            double nx = (b.y - a.y) * (c.z - a.z) - (b.z - a.z) * (c.y - a.y), ny = (b.z - a.z) * (c.x - a.x) - (b.x - a.x) * (c.z - a.z), nz = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            double l = Js.Hypot(nx, ny, nz);
            if (l == 0) l = 1;
            nx /= l; ny /= l; nz /= l;
            if (inside is P i && (a.x - i.x) * nx + (a.y - i.y) * ny + (a.z - i.z) * nz < 0) { nx = -nx; ny = -ny; nz = -nz; }
            double k = ok, cs = Cos(oa), sn = Sin(oa);
            var rgb = Tones.Hex(color);
            void Put(P p)
            {
                v.Add((p.x * cs + p.z * sn) * k + ox); v.Add(p.y * k + oy); v.Add((p.z * cs - p.x * sn) * k + oz);
                v.Add(nx * cs + nz * sn); v.Add(ny); v.Add(nz * cs - nx * sn);
                v.Add(rgb[0]); v.Add(rgb[1]); v.Add(rgb[2]); v.Add(kind);
            }
            for (int j = 2; j < pts.Length; j++) { Put(pts[0]); Put(pts[j - 1]); Put(pts[j]); }
            return this;
        }
        public Model Box(double x, double y, double z, double w, double h, double d, string color, int kind = 0)
        {
            double a = x - w / 2, b = x + w / 2, e = y + h, c = z - d / 2, f = z + d / 2;
            P o = V(x, y + h / 2, z);
            Face(new[] { V(a, e, c), V(b, e, c), V(b, e, f), V(a, e, f) }, color, kind, o);
            Face(new[] { V(a, y, c), V(b, y, c), V(b, e, c), V(a, e, c) }, color, kind, o);
            Face(new[] { V(a, y, f), V(b, y, f), V(b, e, f), V(a, e, f) }, color, kind, o);
            Face(new[] { V(a, y, c), V(a, y, f), V(a, e, f), V(a, e, c) }, color, kind, o);
            return Face(new[] { V(b, y, c), V(b, y, f), V(b, e, f), V(b, e, c) }, color, kind, o);
        }
        public Model Cyl(double x, double y, double z, double r0, double r1, double h, int n, string color, int kind = 0, double turn = 0)
        {
            P Q(double r, double yy, int i) { double a = (i + turn) / n * 2 * PI; return V(x + Cos(a) * r, yy, z + Sin(a) * r); }
            P o = V(x, y + h * .4, z);
            for (int i = 0; i < n; i++)
                Face(r1 > 0 ? new[] { Q(r0, y, i), Q(r0, y, i + 1), Q(r1, y + h, i + 1), Q(r1, y + h, i) } : new[] { Q(r0, y, i), Q(r0, y, i + 1), V(x, y + h, z) }, color, kind, o);
            if (r1 > 0)
            {
                var top = new P[n];
                for (int i = 0; i < n; i++) top[i] = Q(r1, y + h, i);
                Face(top, color, kind, o);
            }
            return this;
        }
        public Model Ball(double x, double y, double z, double r, string color, int kind = 0, double ry = 0, int n = 0)
        {
            const int rows = 4;
            int m = n == 0 ? 7 : n;
            double q = ry == 0 ? r : ry;
            P o = V(x, y, z);
            P Q(int j, int i) { double t = (double)j / rows * PI, a = (double)i / m * 2 * PI; return V(x + Sin(t) * Cos(a) * r, y + Cos(t) * q, z + Sin(t) * Sin(a) * r); }
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < m; i++)
                    Face(j == 0 ? new[] { Q(0, 0), Q(1, i), Q(1, i + 1) } : j == rows - 1 ? new[] { Q(j, i), Q(j, i + 1), Q(rows, 0) } : new[] { Q(j, i), Q(j, i + 1), Q(j + 1, i + 1), Q(j + 1, i) }, color, kind, o);
            return this;
        }
        public Model Bar(P a, P b, double r, string color, int kind = 0)
        {
            double dx = b.x - a.x, dy = b.y - a.y, dz = b.z - a.z, l = Js.Hypot(dx, dy, dz);
            if (l == 0) l = 1;
            double ux = dx / l, uy = dy / l, uz = dz / l;
            P t = Math.Abs(uy) > .9 ? V(1, 0, 0) : V(0, 1, 0);
            double sx = uy * t.z - uz * t.y, sy = uz * t.x - ux * t.z, sz = ux * t.y - uy * t.x, n = Js.Hypot(sx, sy, sz);
            double ex = sx / n * r, ey = sy / n * r, ez = sz / n * r;
            double gx = uy * ez - uz * ey, gy = uz * ex - ux * ez, gz = ux * ey - uy * ex;
            P Q(P p, int k) { int c0 = k < 2 ? 1 : -1, c1 = k == 0 || k == 3 ? 1 : -1; return V(p.x + ex * c0 + gx * c1, p.y + ey * c0 + gy * c1, p.z + ez * c0 + gz * c1); }
            P o = V((a.x + b.x) / 2, (a.y + b.y) / 2, (a.z + b.z) / 2);
            for (int k = 0; k < 4; k++) Face(new[] { Q(a, k), Q(a, (k + 1) % 4), Q(b, (k + 1) % 4), Q(b, k) }, color, kind, o);
            Face(new[] { Q(a, 0), Q(a, 1), Q(a, 2), Q(a, 3) }, color, kind, o);
            return Face(new[] { Q(b, 0), Q(b, 1), Q(b, 2), Q(b, 3) }, color, kind, o);
        }
        // Toit à deux pans, faîtage selon x ou z, avec son épaisseur de neige.
        public Model Roof(double x, double y, double z, double w, double h, double d, string color, char axis = 'x', double snow = .2)
        {
            P o = V(x, y + h * .3, z);
            double X = w / 2, Z = d / 2;
            P q(double a, double b, double c) => axis == 'z' ? V(x + c * X, b, z + a * Z) : V(x + a * X, b, z + c * Z);
            Face(new[] { q(-1, y, -1), q(1, y, -1), q(1, y + h, 0), q(-1, y + h, 0) }, color, 0, o);
            Face(new[] { q(-1, y, 1), q(1, y, 1), q(1, y + h, 0), q(-1, y + h, 0) }, color, 0, o);
            Face(new[] { q(-1, y, -1), q(-1, y, 1), q(-1, y + h, 0) }, color, 0, o);
            Face(new[] { q(1, y, -1), q(1, y, 1), q(1, y + h, 0) }, color, 0, o);
            // Un rang de tuiles sur deux est plus sombre ; la neige s'arrête plus ou moins haut, et laisse voir la couleur du toit.
            string dim = Tones.Shade(color, .78);
            double Up(double k) => y + h * (1 - k);
            const double lift = .024;
            for (int s = -1; s <= 1; s += 2)
                foreach (double k in new[] { .99, .83 }) Face(new[] { q(-.995, Up(k) + lift, s * k), q(.995, Up(k) + lift, s * k), q(.995, Up(k - .075) + lift, s * (k - .075)), q(-.995, Up(k - .075) + lift, s * (k - .075)) }, dim, 0, o);
            if (snow == 0) return this;
            double t = snow, e = .97;
            P m = V(x, y - 3, z);
            int n = Math.Max(3, (int)Js.Round(w / .95)), turn = (int)Js.Round(w * 7);
            double Edge(int k) => EDGES[(k * 3 + turn) % 7];
            double Part(int k) => -e + 2 * e * k / n;
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < n; k++)
                {
                    int more = s > 0 ? 2 : 0;
                    double a = Part(k), b = Part(k + 1), i = Edge(k + more);
                    Face(new[] { q(a, Up(i) + t, s * i), q(b, Up(i) + t, s * i), q(b, y + h + t, 0), q(a, y + h + t, 0) }, Tones.snow, SNOW, m);
                    Face(new[] { q(a, Up(i), s * i), q(b, Up(i), s * i), q(b, Up(i) + t, s * i), q(a, Up(i) + t, s * i) }, Tones.snow, SNOW, m);
                    // Les marches entre deux largeurs de neige, et les bouts du toit.
                    foreach (var (at, side) in new[] { (a, k > 0 ? Edge(k - 1 + more) : 0), (b, k < n - 1 ? Edge(k + 1 + more) : 0) })
                        if (side < i) Face(new[] { q(at, Up(i), s * i), q(at, Up(i) + t, s * i), q(at, Up(side) + t, s * side), q(at, Up(side), s * side) }, Tones.snow, SNOW, q((a + b) / 2, y, s * i));
                }
            return this;
        }
        static readonly double[] EDGES = { .93, .79, .87, .74, .9, .82, .71 };
        // Guirlande lumineuse qui pend entre deux points.
        public Model Garland(P a, P b, double sag, int n, double r = .085)
        {
            for (int i = 0; i <= n; i++)
            {
                double t = (double)i / n, y = a.y + (b.y - a.y) * t - sag * 4 * t * (1 - t);
                Box(a.x + (b.x - a.x) * t, y - r, a.z + (b.z - a.z) * t, r * 2, r * 2, r * 2, Tones.BULBS[i % 5], GLOW);
            }
            return this;
        }
        public Model Window(double x, double y, double z, double w, double h)
        {
            Box(x, y, z, w + .2, h + .2, .1, Tones.cream);
            return Box(x, y + .1, z - .05, w, h, .06, Tones.light, GLOW).Box(x, y + .1, z - .09, .07, h, .04, Tones.cream).Box(x, y + .1 + h / 2, z - .09, w, .07, .04, Tones.cream);
        }
        public Model Door(double x, double y, double z, double w, double h, string color) =>
            Box(x, y, z, w + .24, h + .14, .12, Tones.cream).Box(x, y, z - .06, w, h, .08, color ?? Tones.red).Ball(x + w * .32, y + h * .48, z - .13, .06, Tones.gold).Wreath(x, y + h * .68, z - .14, .22);
        public Model Wreath(double x, double y, double z, double r)
        {
            for (int i = 0; i < 9; i++)
            {
                double a = i / 9.0 * 2 * PI;
                Box(x + Cos(a) * r, y + Sin(a) * r - r * .28, z, r * .62, r * .62, r * .5, i % 3 != 0 ? Tones.pine : Tones.green);
                if (i % 3 == 0) Box(x + Cos(a) * r, y + Sin(a) * r - r * .1, z - r * .3, r * .24, r * .24, r * .2, Tones.red);
            }
            return Box(x, y - r * 1.25, z - r * .25, r * .7, r * .42, r * .3, Tones.red);
        }
        public Model Fir(double x, double y, double z, double h, double r, string[] tones, bool snow, int n = 7)
        {
            Cyl(x, y, z, r * .16, r * .13, h * .2, 5, Tones.dark);
            for (int i = 0; i < 3; i++)
            {
                double y0 = y + h * (.13 + i * .235), hh = h * (.42 - i * .015), rr = r * (1 - i * .27);
                Cyl(x, y0, z, rr, 0, hh, n, tones[i % tones.Length], 0, i * .5);
                if (snow) { const double a = .5; Cyl(x, y0 + hh * a + .012 * h, z, rr * (1 - a) * 1.06, 0, hh * (1 - a), n, Tones.snow, SNOW, i * .5); }
            }
            return this;
        }
        public Model Gift(double x, double y, double z, double s, string a, string b) =>
            Box(x, y, z, s, s * .8, s, a).Box(x, y, z, s * 1.05, s * .82, s * .2, b).Box(x, y, z, s * .2, s * .82, s * 1.05, b).Box(x, y + s * .82, z, s * .34, s * .16, s * .2, b);
        public Model Lamp(double x, double z, double h) =>
            Cyl(x, 0, z, .09, .06, h, 5, Tones.navy).Box(x, h, z, .34, .4, .34, Tones.light, GLOW).Cyl(x, h + .4, z, .3, 0, .24, 4, Tones.navy, 0, .5).Cyl(x, h + .5, z, .2, 0, .18, 4, Tones.snow, SNOW, .5);
        public Model GarlandTree(double x, double z, double h, double r, int n, double y0 = 0)
        {
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / n, a = i * 2.4, q = r * (1 - t) * .86 + .03;
                Box(x + Cos(a) * q, y0 + h * (.2 + t * .72), z + Sin(a) * q, .1, .1, .1, Tones.BULBS[i % 5], GLOW);
            }
            return Box(x, y0 + h * .98, z, .2, .2, .08, Tones.gold, GLOW);
        }

        // Lettres en volume, sur une grille de cinq points par sept. Un accent se pose au-dessus.
        static readonly Dictionary<char, string> FONT = new Dictionary<char, string> {
            { 'A', "0e11111f111111" }, { 'B', "1e11111e11111e" }, { 'C', "0e11101010110e" }, { 'D', "1e11111111111e" }, { 'E', "1f10101e10101f" }, { 'F', "1f10101e101010" }, { 'G', "0e11101711110f" }, { 'H', "1111111f111111" },
            { 'I', "0e04040404040e" }, { 'J', "0702020202120c" }, { 'K', "11121418141211" }, { 'L', "1010101010101f" }, { 'M', "111b1515111111" }, { 'N', "11111915131111" }, { 'O', "0e11111111110e" }, { 'P', "1e11111e101010" },
            { 'Q', "0e11111115120d" }, { 'R', "1e11111e141211" }, { 'S', "0f10100e01011e" }, { 'T', "1f040404040404" }, { 'U', "1111111111110e" }, { 'V', "11111111110a04" }, { 'W', "1111111515150a" }, { 'X', "11110a040a1111" },
            { 'Y', "1111110a040404" }, { 'Z', "1f01020408101f" }, { '0', "0e11131519110e" }, { '1', "040c040404040e" }, { '2', "0e11010204081f" }, { '3', "1f02040201110e" }, { '4', "02060a121f0202" }, { '5', "1f101e0101110e" },
            { '6', "0608101e11110e" }, { '7', "1f010204080808" }, { '8', "0e11110e11110e" }, { '9', "0e11110f01020c" }, { '\'', "04040800000000" }, { '-', "0000001f000000" }, { '&', "0c12140815120d" }, { '!', "04040404040004" },
            { '.', "00000000000c0c" }
        };
        public struct Letter { public char c, mark; public bool tail; }
        // Lettre accentuée : la lettre nue, puis son accent. Écrit ici, car la décomposition de .NET dépend du système.
        static readonly string[,] ACCENTS = { { "ÀÈÌÒÙ", "AEIOU", "\u0300" },
            { "ÁÉÍÓÚÝĆĹŃŔŚŹ", "AEIOUYCLNRSZ", "\u0301" },
            { "ÂÊÎÔÛĈĜĤĴŜŴŶ", "AEIOUCGHJSWY", "\u0302" },
            { "ÃÅÑÕĀĂĄĊČĎĒĔĖĘĚĞĠĨĪĬĮİĽŇŌŎŐŘŠŤŨŪŬŮŰŲŻŽ", "AANOAAACCDEEEEEGGIIIIILNOOORSTUUUUUUZZ", "" },
            { "ÄËÏÖÜŸ", "AEIOUY", "\u0308" },
            { "ÇĢĶĻŅŖŞŢ", "CGKLNRST", "\u0327" } };
        static string Split(char c)
        {
            if (c < 128) return c.ToString();
            for (int k = 0; k < ACCENTS.GetLength(0); k++) { int i = ACCENTS[k, 0].IndexOf(c); if (i >= 0) return ACCENTS[k, 1][i] + ACCENTS[k, 2]; }
            return c.ToString();
        }
        public static List<Letter> Letters(string text)
        {
            var r = new List<Letter>();
            string plain = text.Replace('’', '\'').Replace('`', '\'').Replace("œ", "OE").Replace("Œ", "OE").Replace("æ", "AE").Replace("Æ", "AE").Replace("ß", "SS").ToUpperInvariant();
            foreach (char letter in plain) foreach (char c in Split(letter))
            {
                if (c == ' ') r.Add(new Letter { c = ' ' });
                else if (FONT.ContainsKey(c)) r.Add(new Letter { c = c });
                else if (r.Count > 0 && (c == '\u0300' || c == '\u0301' || c == '\u0302' || c == '\u0308')) { var l = r[r.Count - 1]; l.mark = c; r[r.Count - 1] = l; }   // grave, aigu, circonflexe, tréma
                else if (r.Count > 0 && c == '\u0327') { var l = r[r.Count - 1]; l.tail = true; r[r.Count - 1] = l; }
            }
            return r;
        }
        public static int Wide(List<Letter> list) { int n = -1; foreach (var l in list) n += l.c == ' ' ? 3 : 6; return n; }
        public Model Text(string text, double x, double y, double z, double height, string color) => Text(Letters(text), x, y, z, height, color);
        public Model Text(List<Letter> list, double x, double y, double z, double height, string color)
        {
            double u = height / 7, at = -Wide(list) / 2.0;
            void Dot(double a, double b, double n) => Box(x + (a + n / 2) * u, y + b * u, z, n * u * 1.02, u * 1.02, .07, color);
            foreach (var l in list)
            {
                if (l.c == ' ') { at += 3; continue; }
                for (int r = 0; r < 7; r++)
                {
                    int bits = Convert.ToInt32(FONT[l.c].Substring(r * 2, 2), 16);
                    for (int k = 0; k < 5; k++) if ((bits >> 4 - k & 1) != 0) { int n = 1; while (k + n < 5 && (bits >> 4 - k - n & 1) != 0) n++; Dot(at + k, 6 - r, n); k += n; }
                }
                if (l.mark != 0)
                {
                    bool roof = l.mark == '\u0302', slant = l.mark < '\u0302';
                    double low = slant ? 2 : 1, high = l.mark == '\u0300' ? 1 : 3;
                    Dot(at + low, 7.5, 1); Dot(at + high, slant ? 8.3 : 7.5, 1);
                    if (roof) Dot(at + 2, 8.3, 1);
                    if (slant) Dot(at + (low + high) / 2, 7.9, 1);
                }
                if (l.tail) Dot(at + 2, -1.3, 1);
                at += 6;
            }
            return this;
        }

        // Sommet du web : position 3 flottants, normale 3 octets signés + 1, couleur 4 octets.
        public const int STRIDE = 20;
        public byte[] Pack()
        {
            int n = v.Count / 10;
            var r = new byte[n * STRIDE];
            for (int i = 0; i < n; i++)
            {
                int o = i * 10, q = i * STRIDE;
                for (int k = 0; k < 3; k++)
                {
                    BitConverter.GetBytes((float)v[o + k]).CopyTo(r, q + k * 4);
                    r[q + 12 + k] = unchecked((byte)(sbyte)Js.Round(v[o + 3 + k] * 127));
                    r[q + 16 + k] = (byte)Js.Round(Math.Max(0, Math.Min(1, v[o + 6 + k])) * 255);
                }
                r[q + 19] = (byte)Js.Round(v[o + 9] / 4 * 255);
            }
            return r;
        }
    }

    public static class Models
    {
        const int GLOW = Model.GLOW, SNOW = Model.SNOW, TINT = Model.TINT;
        const string wood = Tones.wood, dark = Tones.dark, plank = Tones.plank, red = Tones.red, green = Tones.green, pine = Tones.pine, cream = Tones.cream, gold = Tones.gold, light = Tones.light,
            stone = Tones.stone, slate = Tones.slate, navy = Tones.navy, ice = Tones.ice, white = Tones.white, brick = Tones.brick, teal = Tones.teal, snow = Tones.snow;
        static readonly string[] BULBS = Tones.BULBS, TWO = { pine, green };
        static P V(double x, double y, double z) => new P(x, y, z);
        static double Cos(double a) => Math.Cos(a);
        static double Sin(double a) => Math.Sin(a);
        static int Round(double v) => (int)Js.Round(v);

        // Un chalet : rondins, fenêtres éclairées, toit enneigé. z est sa façade.
        static void Chalet(Model m, double z, double w, double d, double h, double x = 0, string wall = wood, string roof = brick, double rise = 1.7, char axis = 'x', int windows = 2, double? door = null, string doorColor = null, double chimney = 0)
        {
            double zc = z + d / 2;
            m.Box(x, 0, zc, w + .3, .22, d + .3, stone);
            m.Box(x, .2, zc, w, h - .2, d, wall);
            string pale = Tones.Shade(wall, 1.13);
            int log = 0;
            for (double y = .75; y < h - .2; y += .55, log++) { m.Box(x, y, zc, w + .06, .07, d + .06, dark); if (log % 2 == 0 && y + .55 < h - .1) m.Box(x, y + .07, zc, w + .03, .48, d + .03, pale); }
            for (int sx = -1; sx <= 1; sx += 2) m.Box(x + sx * (w / 2 - .04), .2, z + .02, .3, h - .2, .3, dark);
            if (axis == 'z') { m.Face(new[] { V(x - w / 2, h, z), V(x + w / 2, h, z), V(x, h + rise, z) }, wall, 0, V(x, h, zc)); m.Box(x, h + rise * .25, z - .03, .55, .55, .1, light, GLOW); }
            m.Roof(x, h - .05, zc, axis == 'x' ? w + .9 : w + 1.1, rise, axis == 'x' ? d + 1.1 : d + 1, roof, axis, .22);
            if (door is double at) m.Door(x + at, .2, z - .04, 1.05, 1.95, doorColor);
            for (int i = 0; i < windows; i++)
            {
                double px = x + (windows == 1 ? 0 : ((double)i / (windows - 1) - .5) * (w - 2));
                if (door == null || Math.Abs(px - x - door.Value) > 1.15) m.Window(px, 1.05, z - .02, .95, .95);
            }
            if (chimney != 0) m.Box(x + chimney, h + .2, zc + d * .1, .75, rise + .7, .75, stone).Box(x + chimney, h + rise + .85, zc + d * .1, .95, .2, .95, snow, SNOW);
            double e = axis == 'x' ? h - .12 : h - .1;
            m.Garland(V(x - w / 2 - .3, e, z - .55), V(x + w / 2 + .3, e, z - .55), .12, Round(w * 1.7));
        }

        // Comptoir : autant de guichets que de places, auvent rayé, et l'enseigne en volume.
        // L'enseigne d'un comptoir, sur deux poteaux plantés dans le toit ; `into` : de combien ils entrent dans l'enseigne.
        static void Sign(Model m, int level, double y, double z, double k, Action<Model> logo, double into)
        {
            for (int s = -1; s <= 1; s += 2) m.Box(s * .32, 2.9 + level * .16, z, .1, y + into - 2.9 - level * .16, .1, dark);
            m.At(0, y, z, 0, k, logo);
        }
        static (int n, double step, double w, double roof) Counter(Facility f, int level)
        {
            int n = f.levels[level - 1].slots;
            double step = Math.Min(1.7, (f.w - 1.6) / n), w = Math.Max(2.4, n * step + .5);
            return (n, step, w, Math.Max(w + .6, f.w * (.5 + .075 * level)));
        }
        static void Booth(Model m, int n, double step, double w, string tone, int level)
        {
            m.Box(0, 0, .1, w, .92, .7, cream).Box(0, .92, .06, w + .16, .1, .86, plank);
            for (int i = 0; i < n; i++) m.Box((i - (n - 1) / 2.0) * step, .18, -.27, step * .62, .52, .06, tone).Box((i - (n - 1) / 2.0) * step, .36, -.31, step * .2, .18, .04, gold);
            int strips = Math.Max(4, Round(w / .6));
            double sw = (w + .5) / strips;
            for (int i = 0; i < strips; i++)
            {
                double x = -(w + .5) / 2 + (i + .5) * sw, a = x - sw / 2, b = x + sw / 2;
                string c = i % 2 != 0 ? cream : tone;
                m.Face(new[] { V(a, 2.3, .5), V(b, 2.3, .5), V(b, 2.85, 1.95), V(a, 2.85, 1.95) }, c, 0, V(x, 0, 1));
                m.Face(new[] { V(a, 2.08, .5), V(b, 2.08, .5), V(b, 2.3, .5), V(a, 2.3, .5) }, c, 0, V(x, 2.2, 3));
            }
            for (int s = -1; s <= 1; s += 2) m.Box(s * (w / 2 + .05), 0, .55, .13, 2.32, .13, dark);
            if (level > 1) m.Garland(V(-(w + .5) / 2, 2.05, .46), V((w + .5) / 2, 2.05, .46), .1, Round(w * 2.4), .07);
        }
        static void Stand(Model m, Facility f, int level, string roof, string tone, string wall = wood, double chimney = 0)
        {
            var (n, step, w, wide) = Counter(f, level);
            double depth = f.d - 1.9;
            m.Box(0, 0, (f.d - .8) / 2 + .1, Math.Max(w, f.w * .72) + .5, .06, f.d + .2, plank);
            Chalet(m, z: 1.9, w: wide, d: depth, h: 2.7 + level * .16, wall: wall, roof: roof, rise: 1.3 + level * .09, windows: 0, chimney: chimney);
            Booth(m, n, step, w, tone, level);
            for (int i = 1; i < level; i++)
            {
                int s = i % 2 != 0 ? -1 : 1;
                double x = s * (f.w / 2 - .55 - (i > 2 ? .9 : 0));
                m.Fir(x, 0, 1 + (i > 2 ? .5 : 0), 1.7, .55, TWO, true, 6).GarlandTree(x, 1 + (i > 2 ? .5 : 0), 1.7, .55, 6);
            }
        }
        // Terrasse ouverte : plancher, muret, poteaux et guirlandes au-dessus des tables.
        static double Deck(Model m, Facility f, int level, string floor = plank)
        {
            double w = f.w, d = f.d, back = d - 1.5, hx = w * .1;
            // Chaque plan se décale d'au moins 1 cm de son voisin : deux faces confondues scintillent quand la carte bouge.
            m.Box(0, 0, d / 2, w + .04, .12, d, floor);
            for (double x = -w / 2 + .5; x < w / 2; x += .9) m.Box(x, .12, d / 2, .04, .008, d - .1, wood);
            for (int s = -1; s <= 1; s += 2) { m.Box(s * (w / 2 - .1), .1, d / 2, .16, .62, d - .1, dark); m.Box(s * (w / 2 - .1), .72, d / 2, .24, .1, d, snow, SNOW); }
            m.Box((-w / 2 + hx - .7) / 2, .1, .066, hx - .7 + w / 2, .62, .16, dark).Box((w / 2 + hx + .7) / 2, .1, .066, w / 2 - hx - .7, .62, .16, dark);
            int posts = 1 + Math.Min(3, level);
            for (int i = 0; i <= posts; i++) for (int s = -1; s <= 1; s += 2) m.Box(s * (w / 2 - .12), .1, .2 + (double)i / posts * (back - .3), .16, 2.9, .16, dark);
            for (int i = 0; i <= posts; i++) { double z = .2 + (double)i / posts * (back - .3); m.Garland(V(-w / 2 + .12, 2.95, z - .03), V(w / 2 - .12, 2.95, z - .03), .5, Round(w * 1.5), .075); }
            return back;
        }
        static Model Table(Model m, double x, double z, string tone) =>
            m.Box(x, .12, z - .1, .16, .62, .16, dark).Box(x, .74, z - .1, 1.05, .09, .72, wood).Box(x, .831, z - .1, .5, .01, .72, tone).Box(x, .12, z + .62, .5, .42, .3, dark);

        // ---------------------------------------------------------------- les enseignes
        static void LogoTicket(Model m) => m.Box(0, 0, 0, 1.5, .8, .16, gold).Box(-.3, .18, -.09, .5, .44, .04, red).Box(.45, .1, -.09, .08, .6, .04, cream);
        static void LogoCup(Model m) => m.Cyl(0, 0, 0, .5, .62, .95, 8, red).Cyl(0, .9, 0, .52, .5, .08, 8, "#6b3f2a").Box(.72, .25, 0, .12, .5, .16, red).Box(.62, .22, 0, .2, .12, .16, red).Box(.62, .66, 0, .2, .12, .16, red).Ball(-.12, 1.02, -.05, .24, snow, SNOW).Ball(.2, 1.02, .08, .2, snow, SNOW);
        static void LogoWaffle(Model m)
        {
            m.Box(0, 0, 0, 1.3, 1.3, .24, "#e0a24c");
            for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) m.Box(-.45 + i * .3, .1 + j * .3, -.13, .19, .19, .03, "#a96a2b");
            m.Ball(0, 1.32, 0, .3, snow, SNOW).Ball(.05, 1.6, 0, .12, red);
        }
        static void LogoBall(Model m) => m.Ball(0, .62, 0, .62, red, 0, 0, 9).Cyl(0, 1.2, 0, .16, .16, .18, 6, gold).Box(0, .52, -.56, .7, .12, .16, gold);
        static void LogoNet(Model m)
        {
            m.At(0, .35, 0, 0, 1, q => q.Box(0, 0, 0, 1.7, .5, .5, pine));
            for (int i = 0; i < 6; i++) m.Box(-.75 + i * .3, .33, 0, .05, .54, .54, snow);
            m.Box(1, .5, 0, .3, .2, .2, dark);
        }

        // ---------------------------------------------------------------- un modèle par bâtiment et par niveau
        public static Model Building(Facility f, int l)
        {
            var m = new Model();
            switch (f.id)
            {
                case "accueil": Hall(m, f, l); break;
                case "epicea": Field(m, f, l, red); break;
                case "nordmann": Field(m, f, l, green); break;
                case "argente": Field(m, f, l, "#3f7fb5"); break;
                case "filet": Filet(m, f, l); break;
                case "chocolat": Stand(m, f, l, brick, "#8a4a32", "#8d5f41", 1.6); Sign(m, l, 4.35 + l * .24, 1.8, 1.05, LogoCup, .1); break;
                case "gaufres": Stand(m, f, l, "#3b6fa0", "#e39a3b", plank, -2); Sign(m, l, 4.35 + l * .24, 1.8, 1, LogoWaffle, .1); break;
                case "boules":
                    Stand(m, f, l, red, "#3d8f6b", "#b9825a");
                    double wide = Counter(f, l).roof + .4; // pendues sous le bord du toit, d'un bout à l'autre
                    for (int i = 0; i < 4 + l * 2; i++) m.Ball((i / (3.0 + l * 2) - .5) * wide, 2.68 + l * .16, 1.7, .17, BULBS[i % 5], GLOW, 0, 6);
                    Sign(m, l, 4.4 + l * .24, 1.8, 1, LogoBall, .2);
                    break;
                case "toilettes": Toilettes(m, f, l); break;
                case "couronnes": Couronnes(m, f, l); break;
                case "auberge": Auberge(m, f, l); break;
                case "verrerie": Verrerie(m, f, l); break;
                case "pere-noel": PereNoel(m, f, l); break;
                case "patinoire": Patinoire(m, f, l); break;
                case "manege":
                    m.Cyl(0, 0, f.d / 2, 4.6, 4.5, .3, 24, red).Cyl(0, .3, f.d / 2, 4.3, 4.3, .06, 24, plank);
                    for (int i = 0; i < 24; i++) { double a = i / 24.0 * 2 * Math.PI; m.Box(Cos(a) * 4.52, .14, f.d / 2 + Sin(a) * 4.52, .13, .13, .13, BULBS[i % 5], GLOW); }
                    break;
                case "train": Train(m, f, l); break;
                case "grand-sapin": GrandSapin(m, f, l); break;
                default: throw new ArgumentException("bâtiment sans modèle : " + f.id);
            }
            return m;
        }
        public static double HallHeight(int level) => 3.25 + level * .13;     // les murs de l'accueil
        static void Hall(Model m, Facility f, int l)
        {
            // Une maison : murs de rondins, porte à gauche, fenêtre à droite, et les guichets sous leur auvent au milieu.
            int n = f.levels[l - 1].slots;
            double step = Math.Min(1.7, (f.w - 1.6) / n), w = Math.Max(2.4, (n - 1) * step + 1.3), W = Math.Min(9, 6.4 + .52 * l), h = HallHeight(l), side = w / 2 + .25, room = W / 2 - side, d = Math.Min(.95, room - .4);
            const string wall = "#b07a4e";
            m.Box(0, 0, (f.d - .8) / 2 + .1, Math.Max(W, w) + .5, .06, f.d + .2, plank);
            Chalet(m, z: 1.9, w: W, d: 3.1, h: h, wall: wall, roof: green, rise: 1.75 + l * .05, windows: 0, chimney: -W / 2 + 1.3);
            Booth(m, n, step, w, red, l);
            m.Door(-side - room / 2, .2, 1.86, d, 2.05, green).Box(-side - room / 2, .06, 1.6, d + .3, .14, .5, stone);
            m.Window(side + room / 2, 1.05, 1.86, d * .92, 1.05).Box(side + room / 2, .84, 1.72, d + .2, .18, .26, green);
            for (int i = 0; i < 4; i++) m.Box(side + room / 2 + (i - 1.5) * d * .28, 1.02, 1.7, .16, .14, .16, i % 2 != 0 ? red : cream);
            // Le nom du guichet, en lettres, sur l'avant du toit.
            m.Box(0, h + .02, 1.28, 4.9, 1.04, .14, gold).Box(0, h + .09, 1.2, 4.72, .9, .06, "#8f2f27");
            m.At(-1.94, h + .25, 1.15, 0, .46, LogoTicket).Text("ACCUEIL", .42, h + .25, 1.15, .58, cream);
            // Chaque niveau ajoute quelque chose : sapins, lucarnes, drapeaux, clocheton.
            for (int s = -1; s <= 1 && l > 1; s += 2) m.Fir(s * (W / 2 + .1), 0, .75, 1.9, .55, TWO, true, 6).GarlandTree(s * (W / 2 + .1), .75, 1.9, .55, 7);
            for (int s = -1; s <= 1 && l > 2; s += 2) m.At(s * (W / 2 - 1.25), h + .55, 2.1, 0, 1, q => q.Box(0, 0, .6, 1, .95, 1.3, wall).Window(0, .14, -.06, .5, .5).Roof(0, .9, .5, 1.3, .5, 1.6, green, 'z', .1));
            for (int s = -1; s <= 1 && l > 3; s += 2) m.Box(s * (W / 2 - .25), h + .3, 1.5, .08, 2.3, .08, dark).Face(new[] { V(s * (W / 2 - .25), h + 2.55, 1.5), V(s * (W / 2 - .25), h + 1.95, 1.5), V(s * (W / 2 - .25) + .95, h + 2.25, 1.5) }, s < 0 ? red : gold, 0, V(0, h + 2.2, 4));
            if (l > 4) m.At(0, h + 1.75, 3.45, 0, 1, q => q.Box(0, 0, 0, 1.3, 1.3, 1.3, cream).Box(0, .36, -.67, .74, .74, .06, navy).Box(0, .7, -.72, .07, .3, .04, gold).Box(.1, .7, -.72, .24, .07, .04, gold).Cyl(0, 1.3, 0, 1.1, 0, 1.25, 4, green, 0, .5).Ball(0, 2.62, 0, .16, gold, GLOW, 0, 6));
        }
        static void Filet(Model m, Facility f, int l)
        {
            Stand(m, f, l, slate, green, "#94694a");
            // L'emballeuse : un entonnoir rouge et un sapin qui en sort saucissonné.
            m.At(f.w / 2 - 1.1, 0, 1.1, 0, 1, q => q.Cyl(0, .55, 0, .3, .62, .8, 8, red).Cyl(0, 1.35, 0, .52, 0, .02, 8, dark).Box(0, 0, 0, .9, .55, .9, slate).Box(0, 1.35, 0, .16, .7, .16, pine));
            for (int i = 0; i < l; i++) m.At(-f.w / 2 + .5 + i * .34, 0, 1.2, 0, 1, q => q.Cyl(0, 0, 0, .15, .08, 1.7, 6, pine).Cyl(0, .5, 0, .17, .15, .06, 6, snow).Cyl(0, 1, 0, .15, .13, .06, 6, snow));
            Sign(m, l, 4.4 + l * .24, 1.75, 1, LogoNet, .45);
        }
        static void Toilettes(Model m, Facility f, int l)
        {
            int n = f.levels[l - 1].slots;
            double step = Math.Min(1.12, (f.w - 1.6) / n), w = n * step + .4;   // l'écart des places
            Chalet(m, z: .45, w: w, d: 3.2, h: 2.6, wall: "#7fa3a8", roof: navy, rise: 1.2, windows: 0);
            for (int i = 0; i < n; i++) { double x = (i - (n - 1) / 2.0) * step; m.Box(x, .2, .4, .86, 1.95, .1, cream).Box(x, .23, .33, .72, 1.81, .06, "#2c3a44").Box(x, 2.17, .3, .2, .12, .12, light, GLOW); }
            m.Box(0, 3.6, .3, 1.5, .8, .14, cream).Cyl(-.35, 3.98, .18, .13, .1, .2, 6, navy).Box(-.35, 3.68, .2, .22, .32, .06, navy).Cyl(.35, 3.98, .18, .13, .1, .2, 6, red).Box(.35, 3.68, .2, .3, .32, .06, red);
        }
        static void Couronnes(Model m, Facility f, int l)
        {
            double back = Deck(m, f, l);
            Chalet(m, z: back, w: f.w - .4, d: 1.5, h: 3, wall: wood, roof: green, rise: 1.2, windows: 0);
            for (int i = 0; i < 2 + l; i++) m.Wreath((i - (1 + l) / 2.0) * (f.w - 1.6) / (2 + l), 1.75, back - .12, .42);
            m.At(0, 4.2, back + .17, 0, 1, q => q.Wreath(0, .8, 0, .62));
            foreach (var p in f.levels[l - 1].places)
            {
                Table(m, p.table[0], p.table[1], green);
                m.At(p.table[0], .86, p.table[1] - .1, 0, 1, q => { for (int k = 0; k < 6; k++) q.Box(Cos(k) * .19, 0, Sin(k) * .19, .15, .09, .15, k % 3 != 0 ? pine : red); });
            }
        }
        static void Auberge(Model m, Facility f, int l)
        {
            double back = Deck(m, f, l, "#b5835a");
            Chalet(m, z: back - .4, w: f.w - .3, d: 1.9, h: 4.4, wall: "#8d5f41", roof: brick, rise: 1.9, windows: 4, chimney: 3.6);
            for (int i = 0; i < 4; i++) m.Window((i / 3.0 - .5) * (f.w - 2.6), 2.9, back - .42, .8, .8);
            m.Box(0, 4.75, back - .7, 3.4, .9, .16, dark).At(0, 4.85, back - .85, 0, 1, q => q.Box(-1, .1, 0, .1, .55, .05, cream).Box(-.8, .1, 0, .06, .55, .05, cream).Cyl(.1, .05, .02, .34, .3, .1, 10, gold, GLOW).Box(1, .1, 0, .16, .55, .05, cream));
            var places = f.levels[l - 1].places;
            for (int i = 0; i < places.Length; i++)
            {
                var t = places[i].table;
                string dish = i % 2 != 0 ? "#d98a3c" : "#b5533a";
                Table(m, t[0], t[1], red);
                m.At(t[0], .84, t[1] - .15, 0, 1, q => q.Cyl(0, 0, 0, .19, .21, .04, 8, white).Ball(0, .08, 0, .12, dish).Cyl(.33, 0, .05, .06, .07, .16, 6, gold));
            }
        }
        static void Verrerie(Model m, Facility f, int l)
        {
            double back = Deck(m, f, l, "#8792a3");
            Chalet(m, z: back - .3, w: f.w - .3, d: 1.8, h: 3.6, wall: brick, roof: slate, rise: 1.4, windows: 0, chimney: -3.4);
            int ovens = Math.Min(3, 1 + (l >> 1));
            for (int i = 0; i < ovens; i++) { double x = (i - (ovens - 1) / 2.0) * 3; m.Box(x, .2, back - .6, 1.7, 1.7, .8, stone).Box(x, .55, back - 1.02, .95, .85, .1, "#ff8a30", GLOW).Box(x, 1.9, back - .55, 1, .5, .6, stone); }
            m.At(0, 4.6, back, 0, 1, q => q.Ball(0, .65, 0, .62, "#66b8ff", GLOW, 0, 9).Cyl(0, 1.24, 0, .16, .16, .18, 6, gold));
            var places = f.levels[l - 1].places;
            for (int i = 0; i < places.Length; i++) { var t = places[i].table; Table(m, t[0], t[1], slate); m.Ball(t[0] + .28, 1, t[1] - .2, .15, BULBS[i % 5], GLOW, 0, 6).Ball(t[0] - .3, .97, t[1] - .2, .12, BULBS[(i + 2) % 5], GLOW, 0, 6); }
        }
        static void PereNoel(Model m, Facility f, int l)
        {
            double back = Deck(m, f, l, "#b1453a");
            Chalet(m, z: back - .4, w: f.w - .2, d: 1.9, h: 4, wall: wood, roof: red, rise: 2.4, axis: 'z', windows: 2, door: 0, doorColor: green, chimney: 3.2);
            var places = f.levels[l - 1].places;
            for (int i = 0; i < places.Length; i++) { var t = places[i].table; m.Gift(t[0] - .62, .12, t[1] + .3, .55, BULBS[i % 5], cream).Gift(t[0] + .6, .12, t[1] + .5, .42, BULBS[(i + 2) % 5], gold); }
            for (int s = -1; s <= 1; s += 2) m.Fir(s * (f.w / 2 - .9), .12, back - 1.1, 2.4, .8, TWO, true).GarlandTree(s * (f.w / 2 - .9), back - 1.1, 2.4, .8, 10, .12);
            m.At(0, 6, back - 1, 0, 1, q => q.Cyl(0, 0, 0, .6, .66, .24, 9, snow, SNOW).Cyl(0, .22, 0, .52, .1, .95, 9, red).Ball(.05, 1.22, 0, .2, snow, SNOW));
        }
        static void Patinoire(Model m, Facility f, int l)
        {
            const int n = 28;
            double w = f.w - .8, d = f.d - 1, cz = f.d / 2 + .2;
            (double x, double z) K(double r, double i) => (Cos(i / n * 2 * Math.PI) * (w / 2 + r), Sin(i / n * 2 * Math.PI) * (d / 2 + r) + cz);
            var pts = new P[n];
            for (int i = 0; i < n; i++) { var p = K(-.1, i); pts[i] = V(p.x, .06, p.z); }
            m.Face(pts, ice, 0, V(0, -5, cz));
            for (int i = 0; i < 9; i++) { double a = i * 2.4, r = 1 + i * .42; m.At(Cos(a) * r, .066, cz + Sin(a) * r * .6, a, 1, q => q.Box(0, 0, 0, 1.4, .004, .05, white)); }
            for (int i = 0; i < n; i++)
            {
                var a = K(0, i); var b = K(0, i + 1);
                double mx = (a.x + b.x) / 2, mz = (a.z + b.z) / 2;
                if (Math.Abs(mx - f.w * .06) < 1.5 && mz < cz) continue;
                m.Bar(V(a.x, .42, a.z), V(b.x, .42, b.z), .1, i % 2 != 0 ? red : cream).Bar(V(a.x, .62, a.z), V(b.x, .62, b.z), .07, snow, SNOW).Box(a.x, 0, a.z, .14, .6, .14, dark);
            }
            for (int i = 0; i < 4 + l; i++)
            {
                var p = K(.35, (i + .5) / (4 + l) * n); var q = K(.35, (i + 1.5) / (4 + l) * n);
                m.Lamp(p.x, p.z, 2.6);
                if (l > 1) m.Garland(V(p.x, 2.6, p.z), V(q.x, 2.6, q.z), .5, 9, .07);
            }
            m.Fir(0, .05, cz, 2.2 + l * .35, .8 + l * .1, TWO, true).GarlandTree(0, cz, 2.2 + l * .35, .8 + l * .1, 12 + l * 4);
        }
        static void Train(Model m, Facility f, int l)
        {
            var loop = SiteMap.TrainLoop(f);
            int n = (int)Math.Floor(loop.length / .55);
            for (int i = 0; i < n; i++) { P p = loop.At(i * .55), h = loop.Heading(i * .55); m.At(p.x, .02, p.z, Math.Atan2(h.x, h.z), 1, q => q.Box(0, 0, 0, 1, .07, .2, dark)); }
            foreach (double s in new[] { -.32, .32 })
                for (int i = 0; i < n; i++)
                {
                    P a = loop.At(i * loop.length / n), ha = loop.Heading(i * loop.length / n), b = loop.At((i + 1) * loop.length / n), hb = loop.Heading((i + 1) * loop.length / n);
                    m.Bar(V(a.x + ha.z * s, .13, a.z - ha.x * s), V(b.x + hb.z * s, .13, b.z - hb.x * s), .035, stone);
                }
            m.Box(.2, 0, -.25, 9.6, .3, .8, plank);
            m.At(4.4, 0, 3.4, 0, .82, q => Chalet(q, z: 0, w: 3.6, d: 2.6, h: 2.5, wall: "#b9825a", roof: green, rise: 1.4, windows: 2, chimney: 1));
            m.At(-2.6, 0, 5.6, 0, 1, q => { q.Ball(0, 0, 0, 2.6, snow, SNOW, 1.7, 10); q.Fir(.2, 1.3, 0, 2.4 + l * .25, .9, TWO, true).GarlandTree(.2, 0, 2.4 + l * .25, .9, 10 + l * 3, 1.3); });
            for (int i = 0; i < l; i++) m.Gift(1.2 + i % 3 * .8, 0, 6.6 + (i > 2 ? .9 : 0), .55, BULBS[i], cream);
            m.Lamp(-5.2, -.3, 2.5).Lamp(5.4, -.3, 2.5);
        }
        static void GrandSapin(Model m, Facility f, int l)
        {
            const double H = 15.5;
            const int rows = 8;
            double cz = f.d / 2 + .3;
            string[] tones = { "#2a6a50", "#347a5a", "#2f7155" };
            m.Cyl(0, 0, cz, 1.1, .9, 2.2, 8, dark).Cyl(0, 0, cz, 7.6, 7.4, .12, 28, snow, SNOW);
            for (int i = 0; i < rows; i++)
            {
                double y = .7 + i * 1.72, r = SiteMap.TrunkRadius(y) * .98, h = i == rows - 1 ? 3.1 : 2.7;
                m.Cyl(0, y, cz, r, r * .28 * (1 - (double)i / rows), h, 16, tones[i % 3], 0, i * .5);
                m.Cyl(0, y + h * .52, cz, r * .54, r * .2 * (1 - (double)i / rows), h * .4, 16, snow, SNOW, i * .5);
            }
            int bulbs = 60 + l * 34;
            for (int i = 0; i < bulbs; i++)
            {
                double t = (double)i / bulbs, y = 1 + t * 13, a = i * 2.39996, r = SiteMap.TrunkRadius(y) * (.86 - .1 * (i % 3)) + .12, s = i % 7 == 0 ? .3 : .14;
                m.Ball(Cos(a) * r, y + .2, cz + Sin(a) * r, s, BULBS[i % 5], GLOW, 0, 5);
            }
            m.At(0, H - .5, cz, 0, 1 + l * .06, q =>
            {
                for (int i = 0; i < 5; i++)
                {
                    double a = i / 5.0 * 2 * Math.PI + Math.PI / 2, b = a + Math.PI / 5, c = a - Math.PI / 5;
                    P o = V(0, 1, 0);
                    P p(double r, double t, double z) => V(Cos(t) * r, 1 + Sin(t) * r, z);
                    foreach (double z in new[] { -.28, .28 }) { q.Face(new[] { p(1.35, a, 0), p(.55, b, 0), V(0, 1, z) }, gold, GLOW, o); q.Face(new[] { p(1.35, a, 0), p(.55, c, 0), V(0, 1, z) }, gold, GLOW, o); }
                }
            });
            // Le rail, exactement sur la courbe des nacelles.
            var loop = SiteMap.SpiralLoop(f);
            int n = (int)Math.Floor(loop.length / .8);
            foreach (double s in new[] { -.3, .3 })
                for (int i = 0; i < n; i++)
                {
                    P a = loop.At(i * loop.length / n), ha = loop.Heading(i * loop.length / n), b = loop.At((i + 1) * loop.length / n), hb = loop.Heading((i + 1) * loop.length / n);
                    P q(P p, P h) { double g = Js.Hypot(h.x, h.z), k = 1 / (g == 0 ? 1 : g); return V(p.x + h.z * k * s, p.y - .04, p.z - h.x * k * s); }
                    m.Bar(q(a, ha), q(b, hb), .05, red);
                }
            for (int i = 0; i < n; i += 3)
            {
                P p = loop.At(i * loop.length / n);
                double r = Js.Hypot(p.x, p.z - cz), t = Math.Max(.2, SiteMap.TrunkRadius(p.y) * .6) / r;
                if (p.y > 1) m.Bar(V(p.x, p.y - .1, p.z), V(p.x * t, p.y - .5, cz + (p.z - cz) * t), .05, dark);
                else if (p.y > .25) m.Box(p.x, 0, p.z, .12, p.y, .12, dark);
            }
            for (int i = 0; i < 4 + l * 2; i++) { double a = -Math.PI / 2 + (i % 2 != 0 ? 1 : -1) * (1.15 + (i >> 1) * .22); m.Gift(Cos(a) * 6.9, .1, cz + Sin(a) * 6.9, .8 + i % 3 * .2, BULBS[i % 5], cream); }
            for (int s = -1; s <= 1; s += 2) m.Lamp(s * 5.5, .1, 2.8);
        }
        static void Field(Model m, Facility f, int l, string tone)
        {
            double w = f.w, d = f.d, hx = w * .1, gap = .95;
            m.Box(0, 0, d / 2 + .1, w - .3, .05, d - .2, "#e6ddd0");
            m.Box(0, .02, .55, w - .4, .05, 1.1, "#d8c5a4");
            foreach (var (ax, az, bx, bz) in new[] { (-w / 2, 0.0, hx - gap, 0.0), (hx + gap, 0.0, w / 2 - 1.5, 0.0), (-w / 2, 0.0, -w / 2, d), (-w / 2, d, w / 2, d), (w / 2, .9, w / 2, d) })
            {
                int n = Math.Max(1, Round(Js.Hypot(bx - ax, bz - az) / 1.9));
                for (int i = 0; i <= n; i++) { double x = ax + (bx - ax) * i / n, z = az + (bz - az) * i / n; m.Box(x, 0, z, .14, .8, .14, dark).Box(x, .8, z, .2, .08, .2, snow, SNOW); }
                foreach (double y in new[] { .35, .62 }) m.Bar(V(ax, y, az), V(bx, y, bz), .045, wood);
            }
            // Le portail et sa pancarte ; la cabane à outils grandit avec le champ.
            for (int s = -1; s <= 1; s += 2) m.Box(hx + s * gap, 0, 0, .22, 2.7, .22, dark);
            m.Box(hx, 2.55, 0, 2.7, .72, .16, tone).At(hx, 2.62, -.1, 0, .5, q => q.Fir(0, 0, 0, 1.2, .55, new[] { cream }, false, 5)).Garland(V(hx - 1.3, 2.45, -.12), V(hx + 1.3, 2.45, -.12), .12, 9, .06);
            m.At(-w / 2 + 1.15, 0, .2, 0, .5 + l * .04, q => Chalet(q, z: 0, w: 3, d: 1.7, h: 2.3, wall: wood, roof: tone, rise: 1.2, windows: 0, door: 0));
            for (int i = 0; i < l; i++) { int j = i; m.At(w / 2 - 1.1, .02 + (i > 2 ? .34 : 0), d - 1.1 + i % 3 * .0, 0, 1, q => q.Box(-(j % 3) * .5 + (j > 2 ? -.2 : 0), 0, 0, .42, .34, 1.1, j % 2 != 0 ? wood : plank)); }
        }
        static void Bundled(Model m, string tone)
        {
            m.Cyl(0, 0, 0, .05, .05, .1, 5, dark).Cyl(0, .08, 0, .13, .11, .5, 7, tone).Cyl(0, .58, 0, .11, .03, .42, 7, tone);
            for (int i = 0; i < 7; i++) m.Cyl(0, .14 + i * .115, 0, .137 - Math.Max(0, i - 3) * .022, .133 - Math.Max(0, i - 3) * .022, .02, 7, snow);
        }

        // ---------------------------------------------------------------- objets, personnes, véhicules
        static readonly string[][] TREES = { new[] { "#2d6b4f", "#377a58", "#2f7253" }, new[] { "#24705d", "#2f8069", "#287660" }, new[] { "#5f93a5", "#74a8b6", "#689dad" } };
        static readonly (string name, Action<Model> make)[] SIMPLE = {
            ("disque", m => m.Cyl(0, -.02, 0, .5, .5, .02, 28, white, TINT)), ("dalle", m => m.Box(0, -.02, 0, 1, .02, 1, white, TINT)),
            ("sol", m => m.Box(0, -.02, 0, 1, .02, 1, "#eef4fa", SNOW)),
            ("neige", m => m.Cyl(0, -.02, 0, .5, .5, .02, 24, "#eef4fa", SNOW)), ("tapis", m => m.Box(0, -.02, 0, 1, .02, 1, "#eef4fa", SNOW)),
            ("foret-a", m => m.Fir(0, 0, 0, 1, .36, new[] { "#2f6a55", "#38775e", "#33705a" }, true, 6)), ("foret-b", m => m.Fir(0, 0, 0, 1, .31, new[] { "#28604f", "#316c57", "#2c6653" }, true, 6)),
            ("foret-c", m => m.Fir(0, 0, 0, 1, .4, new[] { "#3d7a63", "#46866c", "#417f67" }, false, 6)),
            ("sapin0", m => m.Fir(0, 0, 0, 1, .33, TREES[0], true, 7)), ("sapin1", m => m.Fir(0, 0, 0, 1, .42, TREES[1], true, 8)), ("sapin2", m => m.Fir(0, 0, 0, 1, .39, TREES[2], true, 8)),
            ("emballe0", m => Bundled(m, TREES[0][1])), ("emballe1", m => Bundled(m, TREES[1][1])), ("emballe2", m => Bundled(m, TREES[2][1])),
            ("souche", m => m.Cyl(0, 0, 0, .15, .13, .16, 7, dark).Cyl(0, .16, 0, .12, .12, .015, 7, "#d9b083")),
            ("lampe", m => m.Lamp(0, 0, 2.3)),
            // Rochers à facettes, hauteur 1 : un grand repère, un bloc, et les sommets du nord.
            ("massif", m => Crag(m, 5, "#8f9bab", "#a7b2c1", .46)), ("bloc", m => Crag(m, 11, "#98a4b3", "#aeb8c6", .62)),
            ("sommet-a", m => Crag(m, 3, "#8f9cb0", "#a3b0c2", .5, 16)), ("sommet-b", m => Crag(m, 19, "#8896ab", "#9dabbe", .5, 16)),
            ("rocher", m => m.Ball(0, .1, 0, .5, stone, 0, .4, 6).Ball(0, .28, 0, .36, snow, SNOW, .26, 6)),
            ("bonhomme", m => m.Ball(0, .42, 0, .5, snow, SNOW).Ball(0, 1.05, 0, .36, snow, SNOW).Ball(0, 1.5, 0, .25, snow, SNOW).Box(0, 1.48, -.3, .07, .07, .26, "#ff8a30").Cyl(0, 1.68, 0, .3, .3, .05, 8, navy).Cyl(0, 1.7, 0, .2, .18, .32, 8, navy).Box(0, 1.24, 0, .54, .12, .5, red).Box(-.09, 1.56, -.23, .05, .05, .04, navy).Box(.09, 1.56, -.23, .05, .05, .04, navy)),
            ("banc", m => m.Box(0, .32, 0, 1.3, .08, .4, wood).Box(0, .4, .18, 1.3, .45, .06, wood).Box(-.5, 0, 0, .1, .34, .36, dark).Box(.5, 0, 0, .1, .34, .36, dark)),
            ("kiosque", m => m.Box(-.5, 0, 0, .12, 1.9, .12, dark).Box(.5, 0, 0, .12, 1.9, .12, dark).Box(0, .75, 0, 1.3, .95, .1, cream).Box(-.25, .9, -.06, .5, .6, .03, "#9bd3b4").Box(.32, .9, -.06, .4, .28, .03, gold).Box(.32, 1.24, -.06, .4, .26, .03, "#8fc3ee").Roof(0, 1.85, 0, 1.8, .5, .8, green, 'x', .12)),
            ("porte", m => {   // l'arche d'entrée, au-dessus de l'avenue
                for (int s = -1; s <= 1; s += 2) m.Box(s * 2.5, 0, 0, .46, 4, .46, dark).Box(s * 2.5, 0, 0, .8, .5, .8, stone).Box(s * 2.5, .5, 0, .86, .1, .86, snow, SNOW);
                m.Box(0, 3.5, 0, 6, .36, .5, dark).Garland(V(-2.4, 3.4, -.28), V(2.4, 3.4, -.28), .3, 15, .1);
                // Le panneau attend le nom de la vallée : « enseigne », posée à part, car ce nom peut changer.
                m.Box(0, 3.86, 0, 6, 2.32, .26, gold).Box(0, 3.95, -.1, 5.84, 2.14, .14, "#1f5a46").Box(0, 6.18, 0, 6.2, .16, .5, snow, SNOW).Wreath(-2.5, 2.5, -.3, .34).Wreath(2.5, 2.5, -.3, .34);
                for (int s = -1; s <= 1; s += 2) m.At(s * 2.6, 6.3, 0, 0, 1, q => q.Fir(0, 0, 0, 1.15, .42, TREES[0], true, 6).GarlandTree(0, 0, 1.15, .42, 6));
            }),
            // La porte d'une cabine : charnière à l'origine, elle s'ouvre vers la rue.
            ("battant", m => m.Box(.36, 0, 0, .72, 1.84, .06, white, TINT).Box(.36, .22, -.035, .5, .6, .03, cream).Box(.36, 1.02, -.035, .5, .6, .03, cream).Ball(.62, .92, -.06, .05, gold, 0, 0, 5)),
            ("chantier", m => {
                foreach (double x in new[] { -.5, .5 }) foreach (double z in new[] { -.5, .5 }) m.Box(x, 0, z, .02, 1, .02, wood);
                foreach (double y in new[] { .33, .66, 1 }) m.Box(0, y - .02, -.5, 1, .02, .02, plank).Box(0, y - .02, .5, 1, .02, .02, plank).Box(-.5, y - .02, 0, .02, .02, 1, plank).Box(.5, y - .02, 0, .02, .02, 1, plank);
            }),
            ("fumee", m => m.Ball(0, 0, 0, .5, "#eef3f9", SNOW, 0, 6)),
            // --- personnes : le pivot de chaque membre est à l'origine
            ("buste", m => m.Box(0, 0, 0, .34, .46, .24, white, TINT).Box(0, .4, 0, .3, .1, .26, "#fff4e2").Box(0, .02, 0, .36, .07, .26, "#5a4a48")),
            ("jambe", m => m.Box(0, -.42, 0, .13, .42, .15, white, TINT).Box(0, -.44, -.02, .14, .1, .22, "#4b3a36")),
            ("bras", m => m.Box(0, -.36, 0, .1, .38, .12, white, TINT).Box(0, -.42, 0, .1, .09, .11, "#7a4c3c")),
            ("tete", m => m.Box(0, 0, 0, .27, .27, .26, white, TINT).Box(-.065, .13, .135, .04, .055, .015, "#2b2320").Box(.065, .13, .135, .04, .055, .015, "#2b2320")),
            ("bonnet", m => m.Box(0, 0, 0, .31, .1, .3, "#fff8ea").Box(0, .09, -.01, .28, .13, .27, white, TINT).Ball(0, .27, 0, .075, "#fff8ea", 0, 0, 5)),
            ("cheveux", m => m.Box(0, 0, -.1, .3, .22, .12, white, TINT)),
            ("toque", m => m.Cyl(0, 0, 0, .15, .19, .28, 7, white)),
            ("casquette", m => m.Box(0, 0, 0, .29, .1, .28, white, TINT).Box(0, 0, .2, .24, .035, .16, white, TINT)),
            ("tablier", m => m.Box(0, 0, .13, .28, .42, .02, cream)),
            ("barbe", m => m.Box(0, -.1, .1, .27, .2, .14, snow).Box(0, .07, .15, .08, .06, .05, "#f0b79a")),
            ("patins", m => m.Box(0, 0, 0, .04, .05, .3, "#dfe8f2")),
            ("scie", m => m.Box(0, 0, .3, .02, .1, .55, "#dfe8f2").Box(0, .02, 0, .05, .14, .16, red)),
            ("renne", m => {
                m.Box(0, .62, 0, .36, .38, .82, "#a9764c").Box(0, .92, .42, .22, .42, .22, "#a9764c").Box(0, 1.24, .56, .245, .24, .38, "#b98658").Box(0, 1.28, .77, .09, .09, .06, red, GLOW).Box(0, .8, -.44, .12, .14, .1, cream);
                foreach (double x in new[] { -.12, .12 }) foreach (double z in new[] { -.3, .3 }) m.Box(x, 0, z, .09, .65, .1, "#8a5d3b");
                for (int s = -1; s <= 1; s += 2) m.Bar(V(s * .07, 1.46, .48), V(s * .3, 1.86, .4), .025, cream).Bar(V(s * .19, 1.67, .44), V(s * .3, 1.62, .62), .02, cream);
                m.Box(0, .98, -.02, .4, .08, .44, red);
            }),
            ("barre-renne", m => m.Cyl(0, .3, 0, .03, .03, 2.9, 5, gold)),
            ("manege-toit", m => {
                m.Cyl(0, .3, 0, .75, .6, 3.4, 10, cream);
                for (int i = 0; i < 10; i++) { double a = i / 10.0 * 2 * Math.PI; m.Box(Cos(a) * .7, 1, Sin(a) * .7, .18, 1.4, .18, i % 2 != 0 ? gold : red).Bar(V(0, 3.9, 0), V(Cos(a) * 3.9, 3.3, Sin(a) * 3.9), .035, gold).Box(Cos(a) * 3.9, 3.12, Sin(a) * 3.9, .2, .2, .2, BULBS[i % 5], GLOW); }
                for (int i = 0; i < 12; i++) { double a = i / 12.0 * 2 * Math.PI, b = (i + 1) / 12.0 * 2 * Math.PI, r = 2.1; m.Face(new[] { V(Cos(a) * r, 3.7, Sin(a) * r), V(Cos(b) * r, 3.7, Sin(b) * r), V(0, 5.2, 0) }, i % 2 != 0 ? cream : red, 0, V(0, 3.8, 0)); }
                m.Box(0, 5.1, 0, .3, .5, .3, gold, GLOW);
            }),
            ("loco", m => m.Box(0, .3, 0, .8, .24, 1.5, navy).Cyl(0, .5, .25, .34, .34, .7, 8, red).Box(0, .54, .3, .62, .56, .85, red).Box(0, .54, -.45, .8, 1, .58, green).Box(0, 1.54, -.45, .94, .1, .74, snow, SNOW).Cyl(0, 1.05, .52, .11, .16, .42, 7, navy).Box(0, .72, .76, .26, .26, .06, light, GLOW).Box(0, 1.1, -.15, .5, .3, .04, light, GLOW).Box(-.36, .14, .3, .1, .34, .5, dark).Box(.36, .14, .3, .1, .34, .5, dark)),
            ("wagon", m => m.Box(0, .3, 0, 1.1, .16, 1.3, navy).Box(-.53, .46, 0, .08, .4, 1.3, white, TINT).Box(.53, .46, 0, .08, .4, 1.3, white, TINT).Box(0, .46, -.62, 1.1, .5, .08, white, TINT).Box(0, .46, .62, 1.1, .3, .08, white, TINT).Box(0, .46, -.2, .95, .14, .36, plank).Box(-.4, .14, 0, .1, .26, .8, dark).Box(.4, .14, 0, .1, .26, .8, dark)),
            ("nacelle", m => m.Box(0, -.1, 0, .84, .14, 1.42, white, TINT).Box(-.4, 0, 0, .1, .42, 1.42, white, TINT).Box(.4, 0, 0, .1, .42, 1.42, white, TINT).Box(0, 0, -.7, .84, .5, .1, white, TINT).Box(0, 0, .7, .84, .34, .1, gold).Box(0, .3, .76, .24, .2, .08, light, GLOW)),
            ("voiture", m => {
                m.Box(0, .3, 0, 1.46, .46, 2.94, white, TINT).Box(0, .76, -.18, 1.28, .5, 1.66, "#33475c").Box(0, 1.22, -.18, 1.24, .1, 1.5, white, TINT);
                foreach (double x in new[] { -.62, .62 })
                {
                    foreach (double z in new[] { .62, -.96 }) m.Box(x * .98, .76, z - .06, .1, .5, .1, white, TINT);
                    m.Box(x, .76, -.18, .06, .5, .1, white, TINT);
                    foreach (double z in new[] { -.95, .95 }) m.Box(x * 1.1, 0, z, .18, .56, .58, "#262d38").Box(x * 1.26, .16, z, .03, .24, .24, "#d5dce6");
                }
                m.Box(-.48, .48, 1.46, .3, .16, .05, "#fff3c8", GLOW).Box(.48, .48, 1.46, .3, .16, .05, "#fff3c8", GLOW).Box(-.5, .5, -1.48, .26, .14, .05, "#ff5a48", GLOW).Box(.5, .5, -1.48, .26, .14, .05, "#ff5a48", GLOW).Box(0, .3, 1.47, 1.3, .14, .08, "#39424f").Box(0, .3, -1.47, 1.3, .14, .08, "#39424f");
                foreach (double z in new[] { -.65, .3 }) m.Box(0, 1.32, z, 1.2, .05, .07, "#39424f");
            }),
            // La portière du côté où l'on descend ; sa charnière est à l'origine, vers l'avant.
            ("portiere", m => m.Box(0, 0, -.5, .07, .44, 1, white, TINT).Box(0, .44, -.5, .05, .4, .94, "#33475c").Box(0, .84, -.5, .06, .05, .98, white, TINT).Box(0, .3, -.84, .12, .05, .16, "#39424f")),
            ("navette", m => {
                m.Box(0, .42, 0, 1.96, 1.15, 6.2, red).Box(0, 1.5, 0, 1.9, .82, 6.1, "#2f4357").Box(0, 2.3, 0, 1.96, .28, 6.2, cream).Box(0, 2.58, 0, 1.7, .14, 5.9, snow, SNOW);
                for (double z = -2.9; z <= 2.95; z += 1.16) foreach (double x in new[] { -.95, .95 }) m.Box(x, 1.5, z, .08, .84, .14, cream);
                foreach (double x in new[] { -.95, .95 }) foreach (double z in new[] { -2.0, 2.0 }) m.Box(x, 0, z, .24, .8, .84, "#262d38").Box(x * 1.13, .24, z, .03, .34, .34, "#d5dce6");
                m.Box(-.6, .7, 3.12, .36, .22, .05, "#fff3c8", GLOW).Box(.6, .7, 3.12, .36, .22, .05, "#fff3c8", GLOW).Box(0, 2.34, 3.12, 1.2, .2, .04, gold, GLOW).Wreath(0, 1.05, 3.2, .3);
            }),
            ("traineau", m => {
                m.Box(0, .7, 0, 2, .3, 4.4, red).Box(0, 1, -2, 2, 1.5, .24, red).Box(0, 2.4, -2, 2.1, .2, .34, gold);
                for (int s = -1; s <= 1; s += 2) m.Box(s * .95, 1, -.4, .16, .8, 3.4, red).Box(s * .95, 1.8, -.4, .22, .1, 3.4, gold).Bar(V(s * .85, .1, -2.4), V(s * .85, .1, 2.6), .08, gold).Bar(V(s * .85, .1, 2.6), V(s * .85, .9, 3.1), .08, gold).Bar(V(s * .85, .1, -1.4), V(s * .85, .75, -1.4), .07, gold).Bar(V(s * .85, .1, 1.4), V(s * .85, .75, 1.4), .07, gold);
                m.Box(0, 1, 1.1, 1.8, .2, .6, dark).Box(0, 1, 2.15, 1.9, .7, .16, red);
                m.Ball(0, 1.75, -1.1, .85, "#8a5a3a", 0, 1).Gift(-.5, 1.3, .1, .6, "#66b8ff", cream).Gift(.45, 1.3, 0, .7, "#63d58c", red).Gift(0, 2.5, -1.1, .5, gold, red);
                for (int s = -1; s <= 1; s += 2) m.Bar(V(s * .5, 1.1, 2.2), V(s * .5, 1.1, 8.6), .03, dark);
            }),
            ("piece", m => m.At(0, 0, 0, 0, 1, q => q.Cyl(0, -.05, 0, .22, .22, .1, 10, gold, GLOW)))
        };
        // Un relief à trois étages, jamais régulier : versants de deux gris, creux et sommet enneigés. `r` est son rayon.
        static Model Crag(Model m, int seed, string low, string high, double r, int n = 9)
        {
            double Rnd(int i, int k) { double v = Math.Sin((i + seed) * 127.1 + k * 311.7) * 43758.5453; return v - Math.Floor(v); }
            P Ring(int i, double q, double y, int k) { i %= n; double a = (i + (Rnd(i, k) - .5) * .5) / n * 2 * Math.PI, d = q * (.8 + Rnd(i, k + 1) * .4); return V(Cos(a) * d, y * (.84 + Rnd(i, k + 2) * .32), Sin(a) * d); }
            P top = V((Rnd(0, 50) - .5) * .12, 1, (Rnd(0, 51) - .5) * .12), o = V(0, .1, 0);
            for (int i = 0; i < n; i++)
            {
                P a = Ring(i, r, 0, 31), b = Ring(i + 1, r, 0, 31), c = Ring(i, r * .68, .38, 34), d = Ring(i + 1, r * .68, .38, 34), e = Ring(i, r * .36, .7, 37), f = Ring(i + 1, r * .36, .7, 37);
                string tone = i % 2 != 0 ? high : low;
                bool snowy = Rnd(i, 40) < .4;
                m.Face(new[] { a, b, d }, snowy ? snow : tone, snowy ? SNOW : 0, o).Face(new[] { a, d, c }, tone, 0, o);
                m.Face(new[] { c, d, f }, snow, SNOW, o).Face(new[] { c, f, e }, i % 3 != 0 ? snow : high, i % 3 != 0 ? SNOW : 0, o).Face(new[] { e, f, top }, snow, SNOW, o);
            }
            return m;
        }
        // Le nom sur une ligne ou deux, aussi grand que le panneau le permet.
        public static Model Name(string name)
        {
            var m = new Model();
            var words = Model.Letters(name);
            var lines = new List<List<Model.Letter>> { words };
            int best = Model.Wide(words);
            for (int i = 0; i < words.Count; i++)
            {
                if (words[i].c != ' ') continue;
                var a = words.GetRange(0, i); var b = words.GetRange(i + 1, words.Count - i - 1);
                int w = Math.Max(Model.Wide(a), Model.Wide(b));
                if (a.Count > 0 && b.Count > 0 && w < best) { best = w; lines = new List<List<Model.Letter>> { a, b }; }
            }
            bool two = lines.Count > 1;
            double u = Math.Min(5.7 / Math.Max(1, best), (two ? 1.92 : 1.3) / (two ? 19 : 9)), high = two ? 19 * u : 9 * u;
            for (int i = 0; i < lines.Count; i++) m.Text(lines[i], 0, 5.02 + high / 2 - 9 * u - i * 10 * u, -.19, 7 * u, cream);
            return m;
        }
        public static IEnumerable<string> Names { get { foreach (var s in SIMPLE) yield return s.name; } }
        public static Model Simple(string name)
        {
            foreach (var s in SIMPLE) if (s.name == name) { var m = new Model(); s.make(m); return m; }
            throw new ArgumentException("modèle inconnu : " + name);
        }
    }
}
