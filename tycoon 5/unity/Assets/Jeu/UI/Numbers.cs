// Écriture des nombres et des durées (seconde moitié de js/ui/icons.js), sans dépendance à Unity.
using System;
using System.Globalization;
using System.Numerics;

namespace Orbitri
{
    public static class Numbers
    {
        const char THIN = '\u202F';
        static readonly double[] size = { 1e15, 1e12, 1e9, 1e6 };
        static readonly string[] unit = { "Bd", "Bn", "Md", "M" };

        // toFixed de JavaScript : la valeur binaire exacte, moitié arrondie vers le haut
        public static string Fix(double v, int d)
        {
            if (v < 0) return "-" + Fix(-v, d);
            long bits = BitConverter.DoubleToInt64Bits(v); int e = (int)(bits >> 52 & 2047); long m = bits & 0xFFFFFFFFFFFFFL;
            if (e == 0) e++; else m |= 1L << 52;
            e -= 1075;
            BigInteger n = new BigInteger(m) * BigInteger.Pow(10, d);
            n = e >= 0 ? n << e : (n * 2 + (BigInteger.One << -e)) >> (1 - e);
            string s = n.ToString(CultureInfo.InvariantCulture).PadLeft(d + 1, '0');
            return d == 0 ? s : s.Substring(0, s.Length - d) + "." + s.Substring(s.Length - d);
        }
        public static string Num(double n)
        {
            n = Math.Max(0, Js.Round(n));
            for (int i = 0; i < size.Length; i++)
                if (n >= size[i]) { double x = n / size[i], f = x < 10 ? 100 : x < 100 ? 10 : 1; return Js.Text(Math.Floor(x * f) / f).Replace('.', ',') + THIN + unit[i]; }
            string s = Fix(n, 0);
            for (int i = s.Length - 3; i > 0; i -= 3) s = s.Insert(i, THIN.ToString());
            return s;
        }
        public static string Dec(double n, int d = 1)
        {
            string s = Fix(n, d);
            return (d > 0 ? s.TrimEnd('0').TrimEnd('.') : s).Replace('.', ',');
        }
        public static string Time(double seconds)
        {
            long s = (long)Math.Ceiling(seconds), h = s / 3600, m = s % 3600 / 60;
            return h > 0 ? h + THIN.ToString() + "h " + m.ToString("00", CultureInfo.InvariantCulture) : m + ":" + (s % 60).ToString("00", CultureInfo.InvariantCulture);
        }
        public static string Percent(double n) => Fix(Math.Floor(n), 0) + THIN + "%";
    }
}
