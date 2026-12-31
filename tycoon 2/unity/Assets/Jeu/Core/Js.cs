using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Vallee
{
    // Les fonctions de JavaScript dont le résultat exact compte : arrondis, puissances, nombres écrits, JSON.
    public static class Js
    {
        public static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static double Round(double x) => Math.Floor(x + .5);
        public static double Clamp(double v, double a, double b) => v < a ? a : v > b ? b : v;

        // a*b + c arrondi une seule fois, comme l'instruction du processeur : Unity n'a pas Math.FusedMultiplyAdd.
        static double Fma(double a, double b, double c)
        {
            const double SPLIT = 134217729;
            double p = a * b, k = SPLIT * a, ah = k - (k - a), al = a - ah;
            k = SPLIT * b;
            double bh = k - (k - b), bl = b - bh, e = ah * bh - p + ah * bl + al * bh + al * bl;
            double s = p + c, z = s - p, t = p - (s - z) + (c - z);
            return s + (t + e);
        }
        // Les racines du moteur JavaScript : une simple somme de carrés s'en écarte au dernier chiffre.
        public static double Hypot(double a, double b)
        {
            a = Math.Abs(a); b = Math.Abs(b);
            double low = Math.Min(a, b), high = Math.Max(a, b);
            return Math.Sqrt(Fma(low, low, high * high));
        }
        public static double Hypot(double a, double b, double c) => Math.Sqrt(Fma(c, c, Fma(a, a, b * b)));
        public static double Pow(double x, double y)
        {
            int n = (int)y;
            if (n != y || n < 0 || n > 1000) return Math.Pow(x, y);
            double r = 1;
            for (; n > 0; n >>= 1) { if ((n & 1) != 0) r *= x; x *= x; }
            return r;
        }

        // Un nombre tel que JavaScript l'écrit : le plus court qui se relit à l'identique, sans exposant.
        public static string Text(double v)
        {
            if (v == Math.Floor(v) && Math.Abs(v) < 9e15) return ((long)v).ToString(Inv);
            string r = v.ToString("R", Inv);
            if (double.Parse(r, Inv) != v) r = v.ToString("G17", Inv);
            int e = r.IndexOf('E');
            if (e < 0) return r;
            int power = int.Parse(r.Substring(e + 1), Inv);
            string digits = r.Substring(0, e), sign = "";
            if (power < -7 || power > 20) return digits + "e" + (power > 0 ? "+" : "") + power.ToString(Inv);
            if (digits[0] == '-') { sign = "-"; digits = digits.Substring(1); }
            int dot = digits.IndexOf('.');
            int whole = dot < 0 ? digits.Length : dot;
            digits = digits.Replace(".", "");
            whole += power;
            if (whole <= 0) return sign + "0." + new string('0', -whole) + digits;
            return sign + (whole >= digits.Length ? digits.PadRight(whole, '0') : digits.Substring(0, whole) + "." + digits.Substring(whole));
        }

        // ---------------------------------------------------------------- JSON
        public sealed class Writer
        {
            readonly StringBuilder b = new StringBuilder(32768);
            bool first = true;
            Writer Key(string k) { if (!first) b.Append(','); first = false; if (k != null) { Quote(k); b.Append(':'); } return this; }
            void Quote(string s)
            {
                b.Append('"');
                foreach (char c in s)
                    switch (c)
                    {
                        case '"': b.Append("\\\""); break;
                        case '\\': b.Append("\\\\"); break;
                        case '\n': b.Append("\\n"); break;
                        case '\r': b.Append("\\r"); break;
                        case '\t': b.Append("\\t"); break;
                        default: if (c < ' ') b.Append("\\u").Append(((int)c).ToString("x4")); else b.Append(c); break;
                    }
                b.Append('"');
            }
            public Writer Open(string k = null, char c = '{') { Key(k); b.Append(c); first = true; return this; }
            public Writer Close(char c = '}') { b.Append(c); first = false; return this; }
            public Writer Put(string k, double v) { Key(k); b.Append(Text(v)); return this; }
            public Writer Put(string k, bool v) { Key(k); b.Append(v ? "true" : "false"); return this; }
            public Writer Put(string k, string v) { Key(k); Quote(v ?? ""); return this; }
            public Writer Put(string k, IEnumerable<double> list) { Open(k, '['); foreach (var v in list) Put(null, v); return Close(']'); }
            public Writer Put(string k, IEnumerable<long> list) { Open(k, '['); foreach (var v in list) Put(null, v); return Close(']'); }
            public override string ToString() => b.ToString();
        }

        public sealed class Node
        {
            public Dictionary<string, object> map;
            public bool Has(string k) => map.ContainsKey(k);
            object Get(string k) => map.TryGetValue(k, out var v) ? v : throw new FormatException("Sauvegarde incompatible · champ « " + k + " » absent");
            public double Num(string k) => Get(k) is double d ? d : throw new FormatException("Sauvegarde incompatible · nombre « " + k + " »");
            public long Long(string k) => Whole(Num(k), k);
            public int Int(string k) { long v = Long(k); return v >= int.MinValue && v <= int.MaxValue ? (int)v : throw new FormatException("Sauvegarde incompatible · valeur « " + k + " »"); }
            static long Whole(double d, string k) => d == Math.Floor(d) && Math.Abs(d) <= 9007199254740991d ? (long)d : throw new FormatException("Sauvegarde incompatible · entier « " + k + " »");
            public bool Bool(string k) => Get(k) is bool b ? b : throw new FormatException("Sauvegarde incompatible · oui ou non « " + k + " »");
            public string Str(string k) => Get(k) as string ?? throw new FormatException("Sauvegarde incompatible · texte « " + k + " »");
            public Node Obj(string k) => new Node { map = Get(k) as Dictionary<string, object> ?? throw new FormatException("Sauvegarde incompatible · bloc « " + k + " »") };
            List<object> Items(string k) => Get(k) as List<object> ?? throw new FormatException("Sauvegarde incompatible · liste « " + k + " »");
            public List<Node> List(string k)
            {
                var r = new List<Node>();
                foreach (var o in Items(k)) r.Add(new Node { map = o as Dictionary<string, object> ?? throw new FormatException("Sauvegarde incompatible · liste « " + k + " »") });
                return r;
            }
            public List<double> Nums(string k)
            {
                var r = new List<double>();
                foreach (var o in Items(k)) r.Add(o is double d ? d : throw new FormatException("Sauvegarde incompatible · liste « " + k + " »"));
                return r;
            }
            public List<long> Longs(string k) { var r = new List<long>(); foreach (var d in Nums(k)) r.Add(Whole(d, k)); return r; }
        }

        public static Node Parse(string text)
        {
            int i = 0;
            Exception Bad() => new FormatException("Texte illisible au caractère " + i);
            void Space() { while (i < text.Length && text[i] <= ' ') i++; }
            char Peek() { Space(); return i < text.Length ? text[i] : throw Bad(); }
            void Eat(char c) { if (Peek() != c) throw Bad(); i++; }
            string Str()
            {
                Eat('"');
                var b = new StringBuilder();
                for (; ; )
                {
                    if (i >= text.Length) throw Bad();
                    char c = text[i++];
                    if (c == '"') return b.ToString();
                    if (c != '\\') { b.Append(c); continue; }
                    if (i >= text.Length) throw Bad();
                    c = text[i++];
                    if (c == 'u') { if (i + 4 > text.Length) throw Bad(); b.Append((char)int.Parse(text.Substring(i, 4), NumberStyles.HexNumber, Inv)); i += 4; }
                    else b.Append(c == 'n' ? '\n' : c == 'r' ? '\r' : c == 't' ? '\t' : c == 'b' ? '\b' : c == 'f' ? '\f' : c);
                }
            }
            object Word(string w, object v) { if (string.CompareOrdinal(text, i, w, 0, w.Length) != 0) throw Bad(); i += w.Length; return v; }
            object Value()
            {
                char c = Peek();
                if (c == '{')
                {
                    var m = new Dictionary<string, object>();
                    i++;
                    if (Peek() == '}') { i++; return m; }
                    for (; ; ) { Space(); string k = Str(); Eat(':'); m[k] = Value(); if (Peek() == ',') { i++; continue; } Eat('}'); return m; }
                }
                if (c == '[')
                {
                    var l = new List<object>();
                    i++;
                    if (Peek() == ']') { i++; return l; }
                    for (; ; ) { l.Add(Value()); if (Peek() == ',') { i++; continue; } Eat(']'); return l; }
                }
                if (c == '"') return Str();
                if (c == 't') return Word("true", true);
                if (c == 'f') return Word("false", false);
                if (c == 'n') return Word("null", null);
                int from = i;
                while (i < text.Length && "+-.eE0123456789".IndexOf(text[i]) >= 0) i++;
                return double.TryParse(text.Substring(from, i - from), NumberStyles.Float, Inv, out double d) ? d : throw Bad();
            }
            var root = Value() as Dictionary<string, object> ?? throw Bad();
            Space();
            if (i != text.Length) throw Bad();
            return new Node { map = root };
        }
    }
}
