// Socle générique (portage de js/core/base.js) : pas fixe, tracé, sauvegarde à deux révisions, nombres à la française.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Text;

namespace Thock
{
    // 30 Hz, rattrapage limité à huit pas par image.
    public sealed class FixedStepper
    {
        double acc;
        public double Alpha => acc / Site.STEP;
        public void Advance(double delta, bool paused, Action run)
        {
            if (paused) { acc = 0; return; }
            acc = Math.Min(acc + delta, 8 * Site.STEP);
            while (acc >= Site.STEP) { run(); acc -= Site.STEP; }
        }
    }

    public struct Spot { public double x, z; public Spot(double x, double z) { this.x = x; this.z = z; } }

    // Même tracé pour la simulation et pour le décor.
    public sealed class RoadPath
    {
        readonly List<Spot> points = new List<Spot>();
        readonly double[] dist;
        public readonly double length;

        public RoadPath(double[][] pts, double radius)
        {
            points.Add(P(pts[0]));
            for (int i = 1; i < pts.Length - 1; i++)
            {
                Spot c = P(pts[i]), inc = new Spot(pts[i - 1][0] - c.x, pts[i - 1][1] - c.z), o = new Spot(pts[i + 1][0] - c.x, pts[i + 1][1] - c.z);
                double li = Num.Hypot(inc.x, inc.z), lo = Num.Hypot(o.x, o.z), inset = Math.Min(radius, 0.499 * Math.Min(li, lo));
                Spot a = new Spot(c.x + inc.x / li * inset, c.z + inc.z / li * inset), b = new Spot(c.x + o.x / lo * inset, c.z + o.z / lo * inset);
                for (int k = 0; k <= 12; k++) { double t = k / 12.0; Add(Mix(Mix(a, c, t), Mix(c, b, t), t)); }
            }
            Add(P(pts[pts.Length - 1]));
            dist = new double[points.Count];
            for (int i = 1; i < points.Count; i++) dist[i] = dist[i - 1] + Num.Hypot(points[i].x - points[i - 1].x, points[i].z - points[i - 1].z);
            length = dist[dist.Length - 1];
        }
        static Spot P(double[] p) => new Spot(p[0], p[1]);
        static Spot Mix(Spot a, Spot b, double t) => new Spot(a.x + (b.x - a.x) * t, a.z + (b.z - a.z) * t);
        void Add(Spot p) { var q = points[points.Count - 1]; double dx = q.x - p.x, dz = q.z - p.z; if (dx * dx + dz * dz > 1e-5) points.Add(p); }

        public Spot At(double d)
        {
            if (d <= 0) return new Spot(points[0].x + d, points[0].z);
            if (d >= length) return points[points.Count - 1];
            int lo = 0, hi = dist.Length - 1;
            while (hi - lo > 1) { int m = (lo + hi) >> 1; if (dist[m] <= d) lo = m; else hi = m; }
            double t = (d - dist[lo]) / (dist[hi] - dist[lo]);
            return Mix(points[lo], points[hi], t);
        }
        // angle de lacet : 0 quand le tapis avance vers +x
        public double Yaw(double d) { Spot a = At(d - 0.3), b = At(d + 0.3); return Math.Atan2(-(b.z - a.z), b.x - a.x); }
        // distance du point le plus proche sur le tracé
        public double Locate(double x, double z)
        {
            double best = 0, gap = double.PositiveInfinity;
            for (double d = 0; d <= length; d += 0.05) { var p = At(d); double g = (p.x - x) * (p.x - x) + (p.z - z) * (p.z - z); if (g < gap) { gap = g; best = d; } }
            return best;
        }
    }

    // Là où le jeu garde ses fiches : la mémoire pour les contrôles, le disque pour le jeu.
    public interface IBox { string Get(string key); void Set(string key, string value); void Remove(string key); }

    public sealed class MemoryBox : IBox
    {
        public readonly Dictionary<string, string> m = new Dictionary<string, string>();
        public string Get(string key) => m.TryGetValue(key, out var v) ? v : null;
        public void Set(string key, string value) => m[key] = value;
        public void Remove(string key) => m.Remove(key);
    }

    // Une fiche par fichier, écrite à côté puis mise en place : une coupure laisse toujours l'ancienne version.
    public sealed class FileBox : IBox
    {
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        readonly string folder;
        public FileBox(string folder) { this.folder = folder; Directory.CreateDirectory(folder); }
        string Where(string key) => Path.Combine(folder, key + ".sav");
        public string Get(string key)
        {
            string p = Where(key);
            if (!File.Exists(p)) return null;
            try { return Utf8.GetString(File.ReadAllBytes(p)); } catch (ArgumentException) { return ""; }      // octets abîmés : la copie sera refusée
        }
        public void Set(string key, string value)
        {
            string target = Where(key), staging = target + ".tmp";
            byte[] data = Utf8.GetBytes(value);
            using (var s = new FileStream(staging, FileMode.Create, FileAccess.Write, FileShare.None)) { s.Write(data, 0, data.Length); s.Flush(true); }
            if (File.Exists(target)) File.Replace(staging, target, null); else File.Move(staging, target);
        }
        public void Remove(string key) { string p = Where(key); if (File.Exists(p)) File.Delete(p); }
    }

    // Deux emplacements alternés, numéro de révision et somme de contrôle. Même format que la version web.
    public sealed class RevisionStore
    {
        readonly IBox box; readonly string name;
        long revision; int active = -1;
        public bool recovered;
        public RevisionStore(IBox storage, string name) { box = storage; this.name = name; }
        string Slot(int i) => "thock." + name + (i > 0 ? ".b" : ".a");

        static bool Decode(string raw, out long revision, out string body)
        {
            revision = 0; body = null;
            int cut = raw.IndexOf('\n');
            if (cut < 0) return false;
            string[] tag = raw.Substring(0, cut).Split(' ');
            body = raw.Substring(cut + 1);
            return tag.Length == 4 && tag[0] == "TYCOONPARK" && tag[1] == "1" && long.TryParse(tag[2], NumberStyles.None, CultureInfo.InvariantCulture, out revision) && Num.Crc32(body) == tag[3];
        }
        public T Load<T>(Func<string, T> open) where T : class
        {
            T best = null; bool failed = false;
            revision = 0; active = -1;
            for (int i = 0; i < 2; i++)
            {
                string raw = box.Get(Slot(i));
                if (raw == null) continue;
                if (!Decode(raw, out long r, out string body)) { failed = true; continue; }
                if (r <= revision) continue;
                try { best = open(body); active = i; revision = r; }
                catch (Exception e) when (e is FormatException || e is InvalidCastException || e is OverflowException || e is KeyNotFoundException) { failed = true; }
            }
            recovered = failed;
            return best;
        }
        // Une autre fenêtre a écrit entre-temps : on ne l'écrase pas.
        bool Foreign()
        {
            for (int i = 0; i < 2; i++) { string raw = box.Get(Slot(i)); if (raw != null && Decode(raw, out long r, out _) && r > revision) return true; }
            return false;
        }
        public bool Save(string body)
        {
            if (Foreign()) return false;
            int slot = active == 0 ? 1 : 0; long next = revision + 1;
            box.Set(Slot(slot), "TYCOONPARK 1 " + next.ToString(CultureInfo.InvariantCulture) + " " + Num.Crc32(body) + "\n" + body);
            if (!Decode(box.Get(Slot(slot)), out _, out _)) throw new IOException("Sauvegarde incomplète.");
            active = slot; revision = next;
            return true;
        }
        public void Clear() { for (int i = 0; i < 2; i++) box.Remove(Slot(i)); revision = 0; active = -1; }
    }

    public interface IRandom { double Next(); uint State { get; } }

    // mulberry32 : parties rejouables, mêmes tirages que la version web
    public sealed class Mulberry : IRandom
    {
        uint a;
        public Mulberry(uint seed) { a = seed; }
        public uint State => a;
        public double Next() { unchecked { a += 0x6d2b79f5u; uint t = a; t = (t ^ t >> 15) * (t | 1); t ^= t + (t ^ t >> 7) * (t | 61); return (t ^ t >> 14) / 4294967296.0; } }
    }

    public static class Num
    {
        public static double Clamp(double v, double a, double b) => v < a ? a : v > b ? b : v;
        public static double Lerp(double a, double b, double t) => a + (b - a) * t;
        // Range un rectangle dans une vue de w × h en l'écartant le moins possible des rectangles occupés (gauche, haut, droite, bas) ; faux s'il n'y a pas de place.
        public static bool Settle(ref double x, ref double y, double rw, double rh, double w, double h, List<(double x0, double y0, double x1, double y1)> busy)
        {
            const double gap = 6; if (rw + 2 * gap > w || rh + 2 * gap > h) return false;
            bool Put(ref double a, ref double b)
            {
                a = Math.Max(gap, Math.Min(w - gap - rw, a)); b = Math.Max(gap, Math.Min(h - gap - rh, b));
                foreach (var o in busy) if (a < o.x1 + gap - 0.01 && a + rw > o.x0 - gap + 0.01 && b < o.y1 + gap - 0.01 && b + rh > o.y0 - gap + 0.01) return false; return true;
            }
            double bx = x, by = y; if (Put(ref bx, ref by)) { x = bx; y = by; return true; }
            double near = double.PositiveInfinity, X = x, Y = y; int n = busy.Count * 2 + 1;
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
                {
                    double a = i == 0 ? x : (i & 1) == 1 ? busy[i / 2].x0 - gap - rw : busy[i / 2 - 1].x1 + gap, b = j == 0 ? y : (j & 1) == 1 ? busy[j / 2].y0 - gap - rh : busy[j / 2 - 1].y1 + gap;
                    if (Put(ref a, ref b)) { double d = Hypot(a - x, b - y); if (d < near) { near = d; X = a; Y = b; } }
                }
            x = X; y = Y; return near < double.PositiveInfinity;
        }
        public static double Hypot(double a, double b) => Math.Sqrt(a * a + b * b);
        // Puissance à exposant entier, calculée comme le moteur JavaScript des contrôles : au bit près, donc au même prix.
        public static double Pow(double x, int n) { double r = 1; while (n > 0) { if ((n & 1) != 0) r *= x; x *= x; n >>= 1; } return r; }

        public static string Crc32(string text)
        {
            uint crc = 0xffffffff;
            foreach (char c in text)
                for (int half = 0; half < 2; half++)
                {
                    crc ^= half == 0 ? (uint)(c & 255) : (uint)(c >> 8);
                    for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xedb88320u ^ (crc >> 1) : crc >> 1;
                }
            return (~crc).ToString("x8", CultureInfo.InvariantCulture);
        }

        static readonly string[] UNITS = { "", "", " M", " Md", " T", " Qa", " Qi", " Sx", " Sp", " Oc", " No", " Dc" };
        // Nombres à la française, espace fine insécable.
        public static string Coins(double n)
        {
            n = Math.Floor(n + 1e-9);
            if (n < 1e6)
            {
                string s = ((long)n).ToString(CultureInfo.InvariantCulture);
                return s.Length > 3 && n > 0 ? s.Substring(0, s.Length - 3) + "\u202f" + s.Substring(s.Length - 3) : s;
            }
            int k = 0;
            while (n >= 1000 && k < UNITS.Length - 1) { n /= 1000; k++; }
            int digits = n >= 100 ? 0 : n >= 10 ? 1 : 2, f = digits == 0 ? 1 : digits == 1 ? 10 : 100;
            string t = Fixed(Math.Floor(n * f) / f, digits);
            if (digits > 0) t = t.TrimEnd('0').TrimEnd('.');
            return t.Replace('.', ',') + UNITS[k];
        }
        public static string Decimal(double n, int d = 1)
        {
            string t = Fixed(n, d);
            int dot = t.IndexOf('.');
            if (dot > 0 && t.Substring(dot + 1).Trim('0').Length == 0) t = t.Substring(0, dot);
            return t.Replace('.', ',');
        }
        // Number.toFixed : arrondi de la valeur binaire exacte, au plus grand en cas d'égalité.
        public static string Fixed(double x, int d)
        {
            if (x < 0) return "-" + Fixed(-x, d);
            long bits = BitConverter.DoubleToInt64Bits(x);
            int e = (int)(bits >> 52 & 0x7ff); long m = bits & 0xfffffffffffffL;
            if (e == 0) e++; else m |= 1L << 52;
            e -= 1075;
            BigInteger num = m * BigInteger.Pow(10, d), q = e >= 0 ? num << e : ((num << 1) + (BigInteger.One << -e)) >> (1 - e);
            string s = q.ToString(CultureInfo.InvariantCulture);
            if (d == 0) return s;
            s = s.PadLeft(d + 1, '0');
            return s.Substring(0, s.Length - d) + "." + s.Substring(s.Length - d);
        }
    }

    // JSON réduit au nécessaire : objets, listes, nombres, textes, booléens.
    public static class Json
    {
        public static object Parse(string s) { int i = 0; object v = Value(s, ref i); Skip(s, ref i); if (i != s.Length) throw new FormatException("JSON : texte en trop."); return v; }
        static void Skip(string s, ref int i) { while (i < s.Length && (s[i] == ' ' || s[i] == '\n' || s[i] == '\r' || s[i] == '\t')) i++; }
        static char Peek(string s, int i) => i < s.Length ? s[i] : throw new FormatException("JSON : fin inattendue.");
        static object Value(string s, ref int i)
        {
            Skip(s, ref i);
            char c = Peek(s, i);
            if (c == '{')
            {
                var o = new Dictionary<string, object>(); i++; Skip(s, ref i);
                if (Peek(s, i) == '}') { i++; return o; }
                while (true)
                {
                    Skip(s, ref i); string k = Text(s, ref i); Skip(s, ref i);
                    if (Peek(s, i++) != ':') throw new FormatException("JSON : « : » attendu.");
                    o[k] = Value(s, ref i); Skip(s, ref i);
                    char n = Peek(s, i++); if (n == '}') return o; if (n != ',') throw new FormatException("JSON : « , » attendu.");
                }
            }
            if (c == '[')
            {
                var l = new List<object>(); i++; Skip(s, ref i);
                if (Peek(s, i) == ']') { i++; return l; }
                while (true) { l.Add(Value(s, ref i)); Skip(s, ref i); char n = Peek(s, i++); if (n == ']') return l; if (n != ',') throw new FormatException("JSON : « , » attendu."); }
            }
            if (c == '"') return Text(s, ref i);
            if (Word(s, ref i, "true")) return true;
            if (Word(s, ref i, "false")) return false;
            if (Word(s, ref i, "null")) return null;
            int from = i;
            while (i < s.Length && "+-.0123456789eE".IndexOf(s[i]) >= 0) i++;
            if (from == i || !double.TryParse(s.Substring(from, i - from), NumberStyles.Float, CultureInfo.InvariantCulture, out double d)) throw new FormatException("JSON : valeur illisible.");
            return d;
        }
        static bool Word(string s, ref int i, string w) { if (string.CompareOrdinal(s, i, w, 0, w.Length) != 0) return false; i += w.Length; return true; }
        static string Text(string s, ref int i)
        {
            if (Peek(s, i++) != '"') throw new FormatException("JSON : texte attendu.");
            var b = new StringBuilder();
            while (true)
            {
                char c = Peek(s, i++);
                if (c == '"') return b.ToString();
                if (c != '\\') { b.Append(c); continue; }
                c = Peek(s, i++);
                if (c == 'u') { if (i + 4 > s.Length) throw new FormatException("JSON : fin inattendue."); b.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture)); i += 4; }
                else b.Append(c == 'n' ? '\n' : c == 't' ? '\t' : c == 'r' ? '\r' : c == 'b' ? '\b' : c == 'f' ? '\f' : c);
            }
        }
        public static string Quote(string s)
        {
            var b = new StringBuilder("\"");
            foreach (char c in s) if (c == '"' || c == '\\') b.Append('\\').Append(c); else if (c < ' ') b.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture)); else b.Append(c);
            return b.Append('"').ToString();
        }
        public static string Number(double d) => d == Math.Floor(d) && Math.Abs(d) < 1e15 ? ((long)d).ToString(CultureInfo.InvariantCulture) : d.ToString("R", CultureInfo.InvariantCulture);
    }
}

namespace Thock
{
    // Réglages du joueur (js/main.js, T.prefs), gardés à part de la partie.
    public sealed class Prefs
    {
        public double music = 40, effects = 70; public bool calm, large, particles = true;
        public string Serialize() => "{\"music\":" + Json.Number(music) + ",\"effects\":" + Json.Number(effects) + ",\"calm\":" + B(calm) + ",\"large\":" + B(large) + ",\"particles\":" + B(particles) + "}";
        static string B(bool b) => b ? "true" : "false";
        public static Prefs Open(string text, bool calm)
        {
            var p = new Prefs { calm = calm };
            try
            {
                if (!(Json.Parse(text ?? "") is System.Collections.Generic.Dictionary<string, object> o)) return p;
                if (o.TryGetValue("music", out var v) && v is double m) p.music = Num.Clamp(m, 0, 100);
                if (o.TryGetValue("effects", out v) && v is double e) p.effects = Num.Clamp(e, 0, 100);
                if (o.TryGetValue("calm", out v) && v is bool c) p.calm = c;
                if (o.TryGetValue("large", out v) && v is bool l) p.large = l;
                if (o.TryGetValue("particles", out v) && v is bool q) p.particles = q;
            }
            catch (Exception) { /* réglages illisibles : valeurs de départ */ }
            return p;
        }
    }
}
