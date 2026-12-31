// Lecture et écriture JSON, juste ce qu'il faut pour la sauvegarde et les réglages. Nombres en culture invariante.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Usine
{
    public sealed class JsonObject : Dictionary<string, object>
    {
        public object Need(string k) => TryGetValue(k, out var v) ? v : throw new FormatException("Champ absent · " + k);
        public double Number(string k) => Need(k) is double d ? d : throw new FormatException("Nombre attendu · " + k);
        // Un entier exact, comme Number.isSafeInteger.
        public long Whole(string k)
        {
            double d = Number(k);
            if (d != Math.Floor(d) || Math.Abs(d) > Wallet.Max) throw new FormatException("Entier attendu · " + k);
            return (long)d;
        }
        public int Int(string k) { long v = Whole(k); return v >= int.MinValue && v <= int.MaxValue ? (int)v : throw new FormatException("Entier trop grand · " + k); }
        public bool Bool(string k) => Need(k) is bool b ? b : throw new FormatException("Booléen attendu · " + k);
        public string Text(string k) => Need(k) as string;
        public JsonObject Object(string k) => Need(k) as JsonObject ?? throw new FormatException("Objet attendu · " + k);
        public List<object> List(string k) => Need(k) as List<object> ?? throw new FormatException("Liste attendue · " + k);
    }

    public static class Json
    {
        public static object Parse(string text)
        {
            int i = 0;
            object v = Value(text, ref i);
            Space(text, ref i);
            if (i != text.Length) throw new FormatException("JSON : texte en trop");
            return v;
        }
        static void Space(string s, ref int i) { while (i < s.Length && (s[i] == ' ' || s[i] == '\n' || s[i] == '\r' || s[i] == '\t')) i++; }
        static object Value(string s, ref int i)
        {
            Space(s, ref i);
            if (i >= s.Length) throw new FormatException("JSON coupé");
            char c = s[i];
            if (c == '{')
            {
                var o = new JsonObject(); i++;
                Space(s, ref i);
                if (i < s.Length && s[i] == '}') { i++; return o; }
                for (;;)
                {
                    Space(s, ref i);
                    string k = Text(s, ref i);
                    Space(s, ref i);
                    if (i >= s.Length || s[i++] != ':') throw new FormatException("JSON : « : » attendu");
                    o[k] = Value(s, ref i);
                    Space(s, ref i);
                    char e = i < s.Length ? s[i++] : '\0';
                    if (e == '}') return o;
                    if (e != ',') throw new FormatException("JSON : « , » attendu");
                }
            }
            if (c == '[')
            {
                var l = new List<object>(); i++;
                Space(s, ref i);
                if (i < s.Length && s[i] == ']') { i++; return l; }
                for (;;)
                {
                    l.Add(Value(s, ref i));
                    Space(s, ref i);
                    char e = i < s.Length ? s[i++] : '\0';
                    if (e == ']') return l;
                    if (e != ',') throw new FormatException("JSON : « , » attendu");
                }
            }
            if (c == '"') return Text(s, ref i);
            foreach (var (word, value) in new (string, object)[] { ("null", null), ("true", true), ("false", false) })
                if (string.CompareOrdinal(s, i, word, 0, word.Length) == 0) { i += word.Length; return value; }
            int from = i;
            while (i < s.Length && "+-.eE0123456789".IndexOf(s[i]) >= 0) i++;
            if (i == from || !double.TryParse(s.Substring(from, i - from), NumberStyles.Float, CultureInfo.InvariantCulture, out double d)) throw new FormatException("JSON : valeur inconnue");
            return d;
        }
        static string Text(string s, ref int i)
        {
            if (i >= s.Length || s[i++] != '"') throw new FormatException("JSON : texte attendu");
            var b = new StringBuilder();
            while (true)
            {
                if (i >= s.Length) throw new FormatException("JSON coupé");
                char c = s[i++];
                if (c == '"') return b.ToString();
                if (c != '\\') { b.Append(c); continue; }
                if (i >= s.Length) throw new FormatException("JSON coupé");
                c = s[i++];
                switch (c)
                {
                    case 'n': b.Append('\n'); break;
                    case 't': b.Append('\t'); break;
                    case 'r': b.Append('\r'); break;
                    case 'b': b.Append('\b'); break;
                    case 'f': b.Append('\f'); break;
                    case 'u':
                        if (i + 4 > s.Length || !ushort.TryParse(s.Substring(i, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ushort u)) throw new FormatException("JSON : \\u");
                        b.Append((char)u); i += 4; break;
                    default: b.Append(c); break;
                }
            }
        }
    }

    public sealed class JsonWriter
    {
        readonly StringBuilder b = new StringBuilder();
        bool comma;
        void Sep() { if (comma) b.Append(','); comma = true; }
        public JsonWriter Open(char c) { Sep(); b.Append(c); comma = false; return this; }
        public JsonWriter Close(char c) { b.Append(c); comma = true; return this; }
        public JsonWriter Key(string k) { Text(k); b.Append(':'); comma = false; return this; }
        public JsonWriter Num(double v)
        {
            Sep();
            // Les entiers sans exposant ; les autres avec tous leurs chiffres : la reprise doit être exacte au bit près.
            if (v == Math.Floor(v) && Math.Abs(v) < 1e15) b.Append(((long)v).ToString(CultureInfo.InvariantCulture)); else
            {
                string t = v.ToString("R", CultureInfo.InvariantCulture);
                b.Append(double.Parse(t, CultureInfo.InvariantCulture) == v ? t : v.ToString("G17", CultureInfo.InvariantCulture));
            }
            return this;
        }
        public JsonWriter Bool(bool v) { Sep(); b.Append(v ? "true" : "false"); return this; }
        public JsonWriter Text(string v)
        {
            Sep();
            if (v == null) { b.Append("null"); return this; }
            b.Append('"');
            foreach (char c in v)
            {
                if (c == '"' || c == '\\') b.Append('\\').Append(c);
                else if (c < ' ') b.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                else b.Append(c);
            }
            b.Append('"');
            return this;
        }
        public JsonWriter Field(string k, double v) => Key(k).Num(v);
        public JsonWriter Field(string k, bool v) => Key(k).Bool(v);
        public JsonWriter Field(string k, string v) => Key(k).Text(v);
        public JsonWriter Field(string k, IEnumerable<long> l) { Key(k).Open('['); foreach (long v in l) Num(v); return Close(']'); }
        public override string ToString() => b.ToString();
    }
}
