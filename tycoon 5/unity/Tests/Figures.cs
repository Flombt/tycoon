// Même liste que nombres.js : l'écriture des nombres doit être celle du web.
using System;

namespace Orbitri.Tests
{
    static class Figures
    {
        public static int Run()
        {
            foreach (double n in new[] { 0, .05, .15, .25, 1.005, 2.25, 9.95, 10, 26, 39.5, 100, 197.25, 999.5, 999.95, 1000, 12345, 999999, 1e6, 1234567, 9.999e6, 12.34e6, 123.4e6, 1e9, 5.678e9, 1e12, 4.2e15, 9007199254740991 })
                Console.WriteLine(string.Join("|", Numbers.Num(n), Numbers.Dec(n), Numbers.Dec(n, 0), Numbers.Fix(n, 0), Numbers.Fix(n, 1), Numbers.Fix(n, 2), Numbers.Time(Math.Min(n, 1e7))));
            return 0;
        }
    }
}
