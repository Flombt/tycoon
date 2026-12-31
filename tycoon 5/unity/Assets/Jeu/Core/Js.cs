// Les quelques règles de calcul de JavaScript qui diffèrent de C#, et un lecteur de JSON sans dépendance.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Orbitri
{
    public static class Js
    {
        public const long MaxSafe = 9007199254740991;
        public static double Round(double x) => Math.Floor(x + .5);

        // Même somme compensée que Math.hypot : les longueurs du tracé tombent sur les mêmes bits.
        public static double Hypot(double a, double b)
        {
            double max = Math.Max(Math.Abs(a), Math.Abs(b));
            if (max == 0) return 0;
            double sum = 0, rest = 0;
            for (int i = 0; i < 2; i++)
            {
                double n = (i == 0 ? a : b) / max, add = n * n - rest, next = sum + add;
                rest = next - sum - add;
                sum = next;
            }
            return Math.Sqrt(sum) * max;
        }

        // Écriture d'un nombre comme JSON.stringify.
        public static string Text(double v)
        {
            if (v == Math.Floor(v) && Math.Abs(v) < 1e15) return ((long)v).ToString(CultureInfo.InvariantCulture);
            string r = v.ToString("R", CultureInfo.InvariantCulture);
            int e = r.IndexOf('E');
            if (e < 0) return r;
            int power = int.Parse(r.Substring(e + 1), CultureInfo.InvariantCulture);
            string digits = r.Substring(0, e), sign = digits[0] == '-' ? "-" : "";
            digits = digits.TrimStart('-').Replace(".", "");
            if (power < 0 && power >= -7) return sign + "0." + new string('0', -power - 1) + digits;
            if (power >= 0 && power < 21) return sign + digits.PadRight(power + 1, '0');
            return sign + digits[0] + (digits.Length > 1 ? "." + digits.Substring(1) : "") + "e" + (power < 0 ? "" : "+") + power;
        }
    }

    // null, bool, double, string, List<object>, Dictionary<string, object>
    public static class Json
    {
        public static object Parse(string text)
        {
            int i = 0;
            object v = Value(text, ref i, 0);
            Blank(text, ref i);
            if (i != text.Length) throw new FormatException("JSON : suite inattendue");
            return v;
        }
        static void Blank(string t, ref int i) { while (i < t.Length && (t[i] == ' ' || t[i] == '\n' || t[i] == '\r' || t[i] == '\t')) i++; }
        static FormatException Bad(int i) => new FormatException("JSON illisible au caractère " + i);

        static object Value(string t, ref int i, int depth)
        {
            Blank(t, ref i);
            if (i >= t.Length || depth > 40) throw Bad(i);
            char c = t[i];
            if (c == '{')
            {
                var map = new Dictionary<string, object>();
                i++; Blank(t, ref i);
                if (i < t.Length && t[i] == '}') { i++; return map; }
                while (true)
                {
                    Blank(t, ref i);
                    if (i >= t.Length || t[i] != '"') throw Bad(i);
                    string key = Quoted(t, ref i);
                    Blank(t, ref i);
                    if (i >= t.Length || t[i++] != ':') throw Bad(i);
                    map[key] = Value(t, ref i, depth + 1);
                    Blank(t, ref i);
                    if (i >= t.Length) throw Bad(i);
                    if (t[i] == ',') { i++; continue; }
                    if (t[i] == '}') { i++; return map; }
                    throw Bad(i);
                }
            }
            if (c == '[')
            {
                var list = new List<object>();
                i++; Blank(t, ref i);
                if (i < t.Length && t[i] == ']') { i++; return list; }
                while (true)
                {
                    list.Add(Value(t, ref i, depth + 1));
                    Blank(t, ref i);
                    if (i >= t.Length) throw Bad(i);
                    if (t[i] == ',') { i++; continue; }
                    if (t[i] == ']') { i++; return list; }
                    throw Bad(i);
                }
            }
            if (c == '"') return Quoted(t, ref i);
            if (Word(t, ref i, "null")) return null;
            if (Word(t, ref i, "true")) return true;
            if (Word(t, ref i, "false")) return false;
            int from = i;
            while (i < t.Length && ("+-.eE".IndexOf(t[i]) >= 0 || t[i] >= '0' && t[i] <= '9')) i++;
            if (i > from && double.TryParse(t.Substring(from, i - from), NumberStyles.Float, CultureInfo.InvariantCulture, out double n)) return n;
            throw Bad(from);
        }
        static bool Word(string t, ref int i, string w)
        {
            if (string.CompareOrdinal(t, i, w, 0, w.Length) != 0) return false;
            i += w.Length;
            return true;
        }
        static string Quoted(string t, ref int i)
        {
            var b = new StringBuilder();
            for (i++; i < t.Length; i++)
            {
                char c = t[i];
                if (c == '"') { i++; return b.ToString(); }
                if (c != '\\') { b.Append(c); continue; }
                if (++i >= t.Length) break;
                switch (t[i])
                {
                    case 'n': b.Append('\n'); break;
                    case 'r': b.Append('\r'); break;
                    case 't': b.Append('\t'); break;
                    case 'b': b.Append('\b'); break;
                    case 'f': b.Append('\f'); break;
                    case 'u':
                        if (i + 4 >= t.Length) throw Bad(i);
                        b.Append((char)int.Parse(t.Substring(i + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture)); i += 4; break;
                    default: b.Append(t[i]); break;
                }
            }
            throw Bad(i);
        }
        public static string Quote(string s)
        {
            var b = new StringBuilder("\"");
            foreach (char c in s)
                if (c == '"' || c == '\\') b.Append('\\').Append(c);
                else if (c < ' ') b.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                else b.Append(c);
            return b.Append('"').ToString();
        }
    }
}
