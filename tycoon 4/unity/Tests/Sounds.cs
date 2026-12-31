// Portage de tests/sounds.js : crête, durée utile, centre de gravité spectral des 60 premières ms.
using System;
using System.Collections.Generic;
using Thock;

static class Sounds
{
    static int bad;
    static double Centroid(float[] d)
    {
        const int N = 2048; double num = 0, den = 0;
        for (int k = 2; k < 420; k++) { double w = 2 * Math.PI * k / N, re = 0, im = 0; for (int i = 0; i < N; i++) { double v = (i < d.Length ? d[i] : 0) * (.5 - .5 * Math.Cos(2 * Math.PI * Math.Min(i + N / 2, N) / N)); re += v * Math.Cos(w * i); im -= v * Math.Sin(w * i); } double p = re * re + im * im; num += p * k * Synth.SR / N; den += p; }
        return num / den;
    }
    static double Look(string name, float[] d)
    {
        double peak = 0, sum = 0; foreach (float v in d) { if (float.IsNaN(v)) { Console.WriteLine("NaN " + name); bad++; return 0; } peak = Math.Max(peak, Math.Abs(v)); sum += v; }
        int end = d.Length; while (end > 0 && Math.Abs(d[end - 1]) < peak * .02) end--;
        double c = Centroid(d); Console.WriteLine(name.PadRight(18) + " crête " + Num.Fixed(peak, 2) + "  " + Num.Fixed(end / Synth.SR * 1000, 0).PadLeft(5) + " ms  centre " + Num.Fixed(c, 0).PadLeft(5) + " Hz");
        if (peak > .93 || peak < .05 || Math.Abs(d[d.Length - 1]) > .002 || Math.Abs(sum / d.Length) > .02) { Console.WriteLine("   ^ à revoir"); bad++; }
        return c;
    }
    public static int Run()
    {
        var y = new Synth(new Random().NextDouble); var c = new Dictionary<string, double>();
        foreach (var k in Site.KITS) c[k.id] = Look(k.id, y.KeySound(k.son, 1, false));
        Look("creme espace", y.KeySound(Site.KITS[0].son, 1.7, false)); Look("creme remontée", y.KeySound(Site.KITS[0].son, 1, true));
        if (!(c["miel"] < c["creme"] && c["creme"] < c["ardoise"] && c["creme"] < 420)) { Console.WriteLine("le thock doit rester grave et les kits se distinguer"); bad++; }
        foreach (var s in Synth.SOUNDS) Look(s.name, s.make(y));
        Console.WriteLine(bad > 0 ? bad + " son(s) à revoir" : "tous les sons sont propres");
        return bad > 0 ? 1 : 0;
    }
}
