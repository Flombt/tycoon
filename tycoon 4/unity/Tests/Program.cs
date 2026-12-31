// Contrôles sans Unity, portés de tycoon 4/tests.
//   rules      règles du jeu
//   economy    parties complètes, à 4 puis 0 frappes par seconde (graine facultative)
//   sounds     mesure des sons et du mixeur
//   costs, samples, mix : sorties comparées au web par compare.sh et mix.py ; speed : temps de calcul du mixeur
using System;
using System.Globalization;

static class Program
{
    static int Main(string[] a)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        switch (a.Length > 0 ? a[0] : "rules")
        {
            case "rules": return Rules.Run();
            case "economy": { uint seed = a.Length > 1 ? uint.Parse(a[1]) : (uint)Environment.TickCount; Economy.Run(4, seed); Economy.Run(0, seed); return 0; }
            case "sounds": return Sounds.Run();
            case "costs": Compare.Costs(); return 0;
            case "samples": Compare.Samples(a[1]); return 0;
            case "mix": Compare.Mix(a.Length > 1 ? a[1] : "keys,sounds,tones,hush"); return 0;
            case "speed": Compare.Speed(); return 0;
            default: Console.WriteLine("usage : rules | economy [graine] | sounds"); return 2;
        }
    }
}
