// Les calculs de JavaScript, à l'identique : une partie donne les mêmes nombres sur le web et ici.
using System;

namespace Trone
{
    public static class Js
    {
        public static double Round(double x) => Math.Floor(x + 0.5);
        public static double Clamp(double v, double a, double b) => Math.Max(a, Math.Min(b, v));
        public static double Lerp(double a, double b, double t) => a + (b - a) * t;
        public static double Sum(double[] a) { double n = 0; foreach (double v in a) n += v; return n; }

        // Math.hypot de JavaScriptCore : mise à l'échelle puis somme de Kahan. sqrt(a² + b²) diffère au dernier chiffre.
        public static double Hypot(double a, double b)
        {
            double max = Math.Max(Math.Abs(a), Math.Abs(b)); if (max == 0) max = 1;
            double sum = 0, reste = 0;
            Ajouter(a / max, ref sum, ref reste); Ajouter(b / max, ref sum, ref reste);
            return Math.Sqrt(sum) * max;
        }
        public static double Hypot(double a, double b, double c)
        {
            double max = Math.Max(Math.Max(Math.Abs(a), Math.Abs(b)), Math.Abs(c)); if (max == 0) max = 1;
            double sum = 0, reste = 0;
            Ajouter(a / max, ref sum, ref reste); Ajouter(b / max, ref sum, ref reste); Ajouter(c / max, ref sum, ref reste);
            return Math.Sqrt(sum) * max;
        }
        static void Ajouter(double v, ref double sum, ref double reste)
        {
            double s = v * v - reste, p = sum + s;
            reste = p - sum - s; sum = p;
        }
    }
}
