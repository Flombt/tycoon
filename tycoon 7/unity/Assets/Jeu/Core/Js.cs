// Les opérations de JavaScript dont le résultat doit être exactement le même ici.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ClesEnMain
{
    public static class Js
    {
        public static double Round(double v) => Math.Floor(v + .5);

        // Math.hypot de macOS : racine de fma(petit, petit, grand²), reproduite ici sans instruction fma.
        public static double Hypot(double x, double y)
        {
            double a = Math.Max(Math.Abs(x), Math.Abs(y)), b = Math.Min(Math.Abs(x), Math.Abs(y)), q = a * a, p = b * b, s = q + p;
            return Math.Sqrt(s + (p - (s - q) + Reste(b, b, p)));
        }

        // À trois termes : racine de fma(z, z, fma(x, x, y²)).
        public static double Hypot(double x, double y, double z) => Math.Sqrt(Fma(z, Fma(x, y * y)));
        // x·x + q arrondi une seule fois.
        static double Fma(double x, double q) { double p = x * x, s = q + p, t = s - q, e = (q - (s - t)) + (p - t); return s + (e + Reste(x, x, p)); }

        // +x.toFixed(n) : arrondi sur la valeur exacte du nombre, pas sur le produit déjà arrondi.
        public static double Fixe(double x, int n)
        {
            if (x < 0) return -Fixe(-x, n);
            double e = n == 2 ? 100 : n == 1 ? 10 : Math.Pow(10, n);
            double p = x * e, k = Math.Floor(p), d = p - k - .5, r = Reste(x, e, p);
            if (d + r >= 0) k++;
            return k / e;
        }
        static double Reste(double a, double b, double p)      // a*b - p, exact (Dekker)
        {
            const double S = 134217729;
            double c = S * a, ah = c - (c - a), al = a - ah;
            c = S * b; double bh = c - (c - b), bl = b - bh;
            return ((ah * bh - p) + ah * bl + al * bh) + al * bl;
        }
        public static string TexteFixe(double x, int n) => Fixe(x, n).ToString("F" + n, CultureInfo.InvariantCulture);

        // Trois chiffres significatifs : un montant affiché en abrégé est exactement celui qui est débité.
        public static double Arrondi(double v)
        {
            if (v < 100) return Math.Max(0, Round(v));
            double p = Math.Pow(10, Math.Floor(Math.Log10(v)) - 2);
            return Round(v / p) * p;
        }

        public static string Nombre(double v)
        {
            if (v == Math.Floor(v) && Math.Abs(v) < 1e15) return ((long)v).ToString(CultureInfo.InvariantCulture);
            string s = v.ToString("R", CultureInfo.InvariantCulture);
            return double.Parse(s, CultureInfo.InvariantCulture) == v ? s : v.ToString("G17", CultureInfo.InvariantCulture);
        }
    }

    // Lecteur JSON minimal : objets, listes, nombres, textes, booléens, null.
    public static class Json
    {
        public static object Lire(string s)
        {
            int i = 0;
            object v = Valeur(s, ref i);
            Blancs(s, ref i);
            if (i != s.Length) throw new FormatException("JSON : suite inattendue");
            return v;
        }
        static void Blancs(string s, ref int i) { while (i < s.Length && s[i] <= ' ') i++; }
        static void Attendre(string s, ref int i, string mot)
        {
            if (string.CompareOrdinal(s, i, mot, 0, mot.Length) != 0) throw new FormatException("JSON : " + mot + " attendu");
            i += mot.Length;
        }
        static object Valeur(string s, ref int i)
        {
            Blancs(s, ref i);
            if (i >= s.Length) throw new FormatException("JSON : fin inattendue");
            char c = s[i];
            if (c == '{')
            {
                var r = new Dictionary<string, object>();
                i++; Blancs(s, ref i);
                if (i < s.Length && s[i] == '}') { i++; return r; }
                for (;;)
                {
                    Blancs(s, ref i);
                    string k = Texte(s, ref i);
                    Blancs(s, ref i); Attendre(s, ref i, ":");
                    r[k] = Valeur(s, ref i);
                    Blancs(s, ref i);
                    if (i < s.Length && s[i] == ',') { i++; continue; }
                    Attendre(s, ref i, "}");
                    return r;
                }
            }
            if (c == '[')
            {
                var r = new List<object>();
                i++; Blancs(s, ref i);
                if (i < s.Length && s[i] == ']') { i++; return r; }
                for (;;)
                {
                    r.Add(Valeur(s, ref i));
                    Blancs(s, ref i);
                    if (i < s.Length && s[i] == ',') { i++; continue; }
                    Attendre(s, ref i, "]");
                    return r;
                }
            }
            if (c == '"') return Texte(s, ref i);
            if (c == 't') { Attendre(s, ref i, "true"); return true; }
            if (c == 'f') { Attendre(s, ref i, "false"); return false; }
            if (c == 'n') { Attendre(s, ref i, "null"); return null; }
            int j = i;
            while (j < s.Length && "+-.eE0123456789".IndexOf(s[j]) >= 0) j++;
            if (!double.TryParse(s.Substring(i, j - i), NumberStyles.Float, CultureInfo.InvariantCulture, out double v)) throw new FormatException("JSON : nombre illisible");
            i = j;
            return v;
        }
        static string Texte(string s, ref int i)
        {
            Attendre(s, ref i, "\"");
            var b = new StringBuilder();
            for (;;)
            {
                if (i >= s.Length) throw new FormatException("JSON : texte coupé");
                char c = s[i++];
                if (c == '"') return b.ToString();
                if (c != '\\') { b.Append(c); continue; }
                if (i >= s.Length) throw new FormatException("JSON : texte coupé");
                c = s[i++];
                switch (c)
                {
                    case 'n': b.Append('\n'); break;
                    case 't': b.Append('\t'); break;
                    case 'r': b.Append('\r'); break;
                    case 'b': b.Append('\b'); break;
                    case 'f': b.Append('\f'); break;
                    case 'u':
                        if (i + 4 > s.Length) throw new FormatException("JSON : texte coupé");
                        b.Append((char)ushort.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture)); i += 4; break;
                    default: b.Append(c); break;
                }
            }
        }
        public static void Ecrire(StringBuilder b, string s)
        {
            b.Append('"');
            foreach (char c in s)
                if (c == '"' || c == '\\') b.Append('\\').Append(c);
                else if (c == '\n') b.Append("\\n");
                else if (c < ' ') b.Append("\\u").Append(((int)c).ToString("x4"));
                else b.Append(c);
            b.Append('"');
        }
    }
}
