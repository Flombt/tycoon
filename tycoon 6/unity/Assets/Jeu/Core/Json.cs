// Lecture et écriture du JSON de l'état : mêmes champs, même ordre et mêmes nombres que JSON.stringify du jeu web.
// Strict à la lecture : champ absent, inconnu ou du mauvais type, et la sauvegarde est refusée.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace Trone
{
    // Un champ ajouté après coup : une ancienne sauvegarde peut ne pas l'avoir, il garde alors sa valeur de départ.
    [AttributeUsage(AttributeTargets.Field)] public sealed class AjouteAttribute : Attribute { }

    public static class Json
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static readonly Dictionary<Type, FieldInfo[]> Champs = new Dictionary<Type, FieldInfo[]>();
        static FieldInfo[] Of(Type t)
        {
            lock (Champs)
            {
                if (Champs.TryGetValue(t, out var l)) return l;
                l = t.GetFields(BindingFlags.Public | BindingFlags.Instance);
                Array.Sort(l, (a, b) => a.MetadataToken.CompareTo(b.MetadataToken));
                return Champs[t] = l;
            }
        }

        public static string Write(object o) { var b = new StringBuilder(32768); Put(b, o); return b.ToString(); }
        public static string Number(double v)
        {
            if (Math.Abs(v) < 1e15 && Math.Floor(v) == v) return ((long)v).ToString(Inv);
            string r = v.ToString("R", Inv); int e = r.IndexOf('E');
            if (e < 0) return r;
            int p = int.Parse(r.Substring(e + 1), Inv);
            if (p >= 21 || p < -6) return r.Substring(0, e) + "e" + (p < 0 ? "-" : "+") + Math.Abs(p).ToString(Inv);
            string m = r.Substring(0, e), signe = m.StartsWith("-") ? "-" : ""; m = m.TrimStart('-').Replace(".", "");
            return p < 0 ? signe + "0." + new string('0', -p - 1) + m : signe + m.PadRight(p + 1, '0');
        }
        static void Put(StringBuilder b, object o)
        {
            switch (o)
            {
                case null: b.Append("null"); return;
                case bool v: b.Append(v ? "true" : "false"); return;
                case int v: b.Append(v.ToString(Inv)); return;
                case uint v: b.Append(v.ToString(Inv)); return;
                case double v: b.Append(Number(v)); return;
                case string v: Text(b, v); return;
                case IEnumerable l: { b.Append('['); bool n = false; foreach (var x in l) { if (n) b.Append(','); n = true; Put(b, x); } b.Append(']'); return; }
            }
            b.Append('{'); bool s = false;
            foreach (var f in Of(o.GetType())) { if (s) b.Append(','); s = true; Text(b, f.Name); b.Append(':'); Put(b, f.GetValue(o)); }
            b.Append('}');
        }
        static void Text(StringBuilder b, string s)
        {
            b.Append('"');
            foreach (char c in s)
                if (c == '"' || c == '\\') b.Append('\\').Append(c);
                else if (c == '\n') b.Append("\\n");
                else if (c < ' ') b.Append("\\u").Append(((int)c).ToString("x4"));
                else b.Append(c);
            b.Append('"');
        }

        public static T Read<T>(string text)
        {
            int p = 0; object o;
            try { o = Get(text, ref p, typeof(T)); Skip(text, ref p); }
            catch (Exception e) when (!(e is IncompatibleException)) { throw new IncompatibleException("texte illisible"); }
            if (p != text.Length || o == null) throw Bad("fin inattendue");
            return (T)o;
        }
        // Un objet quelconque, champ par champ : pour ce qui peut être abîmé en partie. Rien si le texte entier est illisible.
        public static Dictionary<string, object> Libre(string text)
        {
            try { int p = 0; var o = Quoi(text, ref p); Skip(text, ref p); return p == text.Length ? o as Dictionary<string, object> : null; } catch (Exception) { return null; }
        }
        static object Quoi(string t, ref int p)
        {
            Skip(t, ref p); char c = t[p]; if (c == '"') return Str(t, ref p); if (Word(t, ref p, "true")) return true; if (Word(t, ref p, "false")) return false; if (Word(t, ref p, "null")) return null;
            if (c == '[') { var l = new List<object>(); p++; if (!Eat(t, ref p, ']')) { do l.Add(Quoi(t, ref p)); while (Eat(t, ref p, ',')); Want(t, ref p, ']'); } return l; }
            if (c != '{') return Get(t, ref p, typeof(double));
            var d = new Dictionary<string, object>(); p++; if (!Eat(t, ref p, '}')) { do { Skip(t, ref p); string n = Str(t, ref p); Want(t, ref p, ':'); d[n] = Quoi(t, ref p); } while (Eat(t, ref p, ',')); Want(t, ref p, '}'); }
            return d;
        }
        public static State Copy(State s) => Read<State>(Write(s));

        static Exception Bad(string what) => new IncompatibleException(what);
        static void Skip(string t, ref int p) { while (p < t.Length && (t[p] == ' ' || t[p] == '\n' || t[p] == '\r' || t[p] == '\t')) p++; }
        static bool Eat(string t, ref int p, char c) { Skip(t, ref p); if (t[p] != c) return false; p++; return true; }
        static void Want(string t, ref int p, char c) { if (!Eat(t, ref p, c)) throw Bad($"« {c} » attendu"); }
        static bool Word(string t, ref int p, string w) { if (string.CompareOrdinal(t, p, w, 0, w.Length) != 0) return false; p += w.Length; return true; }

        static object Get(string t, ref int p, Type type)
        {
            Skip(t, ref p);
            if (type == typeof(string)) return Str(t, ref p);
            if (type == typeof(bool)) { if (Word(t, ref p, "true")) return true; if (Word(t, ref p, "false")) return false; throw Bad("vrai ou faux attendu"); }
            if (type == typeof(double) || type == typeof(int) || type == typeof(uint))
            {
                int a = p; while (p < t.Length && (char.IsDigit(t[p]) || t[p] == '-' || t[p] == '+' || t[p] == '.' || t[p] == 'e' || t[p] == 'E')) p++;
                double v = double.Parse(t.Substring(a, p - a), NumberStyles.Float, Inv);
                if (double.IsNaN(v) || double.IsInfinity(v)) throw Bad("nombre infini");
                if (type == typeof(double)) return v;
                if (Math.Floor(v) != v || v < (type == typeof(int) ? int.MinValue : 0) || v > (type == typeof(int) ? int.MaxValue : uint.MaxValue)) throw Bad("nombre entier attendu");
                return type == typeof(int) ? (object)(int)v : (uint)v;
            }
            bool array = type.IsArray;
            if (array || type.IsGenericType)
            {
                var item = array ? type.GetElementType() : type.GetGenericArguments()[0];
                var l = new List<object>();
                Want(t, ref p, '[');
                if (!Eat(t, ref p, ']')) { do l.Add(Get(t, ref p, item)); while (Eat(t, ref p, ',')); Want(t, ref p, ']'); }
                var r = array ? (IList)Array.CreateInstance(item, l.Count) : (IList)Activator.CreateInstance(type);
                for (int k = 0; k < l.Count; k++) if (array) r[k] = l[k]; else r.Add(l[k]);
                return r;
            }
            var o = Activator.CreateInstance(type); var fields = Of(type); var vus = new HashSet<FieldInfo>();
            Want(t, ref p, '{');
            if (!Eat(t, ref p, '}'))
            {
                do
                {
                    Skip(t, ref p); string name = Str(t, ref p); Want(t, ref p, ':');
                    var f = Array.Find(fields, x => x.Name == name) ?? throw Bad("champ inconnu " + name);
                    f.SetValue(o, Get(t, ref p, f.FieldType)); if (!vus.Add(f)) throw Bad("champ en double " + name);
                } while (Eat(t, ref p, ','));
                Want(t, ref p, '}');
            }
            foreach (var f in fields) if (!vus.Contains(f) && !f.IsDefined(typeof(AjouteAttribute), false)) throw Bad("champ manquant dans " + type.Name);
            return o;
        }
        static string Str(string t, ref int p)
        {
            if (t[p] != '"') throw Bad("texte attendu");
            var b = new StringBuilder(); p++;
            for (; t[p] != '"'; p++)
            {
                if (t[p] != '\\') { b.Append(t[p]); continue; }
                char c = t[++p];
                switch (c)
                {
                    case 'n': b.Append('\n'); break; case 't': b.Append('\t'); break; case 'r': b.Append('\r'); break; case 'b': b.Append('\b'); break; case 'f': b.Append('\f'); break;
                    case 'u': b.Append((char)int.Parse(t.Substring(p + 1, 4), NumberStyles.HexNumber, Inv)); p += 4; break;
                    default: b.Append(c); break;
                }
            }
            p++; return b.ToString();
        }
    }
}
