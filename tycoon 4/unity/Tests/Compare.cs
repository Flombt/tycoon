// Sorties détaillées pour compare.sh : mêmes tirages imposés que la version web.
using System;
using System.Globalization;
using System.IO;
using Thock;

static class Compare
{
    static string R(double d) => d.ToString("E15", CultureInfo.InvariantCulture);
    public static void Costs()
    {
        var s = new Session(Session.Fresh(1));
        for (int i = 0; i < 8; i++) for (int l = 1; l <= 600; l++) Console.WriteLine(R(s.LevelCost(i, l)));
        for (int k = 0; k < Site.CADENCE.max; k++) { s.state.cadence = k; Console.WriteLine(R(s.Quote("cadence").cost) + " " + R(s.Period)); }
        foreach (double d in Session.stationAt) Console.WriteLine(R(d));
        for (double d = -3; d < 90; d += .37) { var p = Session.route.At(d); Console.WriteLine(R(p.x) + " " + R(p.z) + " " + R(Session.route.Yaw(d))); }
        for (double n = 1; n < 1e40; n *= 3.7) Console.WriteLine(Num.Coins(n) + " " + (n < 1e15 ? Num.Fixed(n / 7, 1) + " " + Num.Decimal(n / 16, 2) : ""));
    }
    public static void Samples(string file)
    {
        using (var w = new StreamWriter(file))
        {
            void Out(string name, float[] d) { w.Write("# " + name + " " + d.Length + "\n"); foreach (float v in d) w.Write(((int)Math.Floor(v * 1e6 + .5)).ToString(CultureInfo.InvariantCulture) + "\n"); }
            foreach (var k in Site.KITS) foreach (double size in new[] { 1, 1.7 }) foreach (bool up in new[] { false, true }) Out(k.id + size + up, new Synth(new Mulberry(99).Next).KeySound(k.son, size, up));
            foreach (var s in Synth.SOUNDS) Out(s.name, s.make(new Synth(new Mulberry(99).Next)));
        }
    }
    public static void Mix(string list)
    {
        const int SR = 48000; var parts = list.Split(','); bool Has(string p) => Array.IndexOf(parts, p) >= 0; Func<double> rnd = new Mulberry(5).Next;
        var m = Mixer.Create(SR, rnd); m.Effects(.7 * 1.25); m.RoomGain(.7 * .5); m.MusicGain(.4 * .5); var y = new Synth(rnd);
        var plan = new System.Collections.Generic.List<(int block, Action go)>();
        if (Has("keys")) for (int i = 0; i < 24; i++) { int j = i; var d = y.KeySound(Site.KITS[i % 16].son, i % 5 > 0 ? 1 : 1.7, i % 2 > 0); plan.Add((i * 45, () => m.Shot(d, 1, .97 + j * .002, (j % 7 - 3) * .15, .4))); }
        if (Has("sounds")) for (int i = 0; i < Synth.SOUNDS.Length; i++) { var s = Synth.SOUNDS[i]; var d = s.make(y); plan.Add((100 + i * 50, () => m.Shot(d, s.volume, 1.02, 0, .35))); }
        if (Has("tones")) for (int i = 0; i < 20; i++) m.Tone(.1 + i * .2, Synth.Midi(40 + i * 3), .2, .3 + i * .05, i % 2 > 0, i % 4 == 1 ? 1800 : 0);
        if (Has("hush")) for (int i = 0; i < 10; i++) m.Hush(.2 + i * .4, .09, .12, i % 2 > 0 ? 1900 : 7500, i * .05);
        var o = Console.OpenStandardOutput(); var b = new float[256]; var u = new byte[1024];
        for (int t = 0; t < SR * 5 / 128; t++) { foreach (var p in plan) if (p.block == t) p.go(); m.Render(b, 2); Buffer.BlockCopy(b, 0, u, 0, 1024); o.Write(u, 0, 1024); }
    }
    public static void Speed()
    {
        var r = new Random(1); var y = new Synth(r.NextDouble); var m = Mixer.Create(48000, r.NextDouble); var d = y.KeySound(Site.KITS[0].son, 1, false); var b = new float[512];
        var w = System.Diagnostics.Stopwatch.StartNew(); double worst = 0;
        for (int t = 0; t < 1875; t++) { double a = w.Elapsed.TotalMilliseconds; if (t % 8 == 0) m.Shot(d, 1, 1, .2, .4); m.Render(b, 2); if (t > 200) worst = Math.Max(worst, w.Elapsed.TotalMilliseconds - a); }
        Console.WriteLine("10 s de son en " + w.ElapsedMilliseconds + " ms ; bloc le plus long " + Num.Fixed(worst, 2) + " ms sur 5,33");
    }
}
