// Synthèse des sons par modes amortis (portage de js/audio/synth.js) : aucun fichier, aucun droit à vérifier.
// Un « thock » = un choc très bref (bruit filtré) qui fait sonner les modes graves du boîtier.
using System;
using System.Collections.Generic;

namespace Thock
{
    public sealed class Pad
    {
        const double SR = Synth.SR, TAU = Math.PI * 2;
        public readonly float[] d;
        readonly Func<double> random;
        public Pad(double sec, Func<double> random) { d = new float[(int)Math.Ceiling(sec * SR)]; this.random = random; }
        double Rnd() => random() * 2 - 1;

        // sinusoïde amortie, avec glissement de hauteur facultatif
        public Pad Mode(double f, double amp, double decay, double at = 0, double bend = 0, double bendTime = 0.02)
        {
            int i0 = (int)Math.Floor(at * SR), n = Math.Min(d.Length, i0 + (int)Math.Ceiling(decay * 7 * SR));
            double ph = 0;
            for (int i = i0; i < n; i++)
            {
                double t = (i - i0) / SR;
                ph += TAU * f * (bend == 0 ? 1 : 1 + bend * Math.Exp(-t / bendTime)) / SR;
                d[i] = (float)(d[i] + Math.Sin(ph) * amp * Math.Exp(-t / decay) * Math.Min(1, t * 2500));
            }
            return this;
        }
        // bruit entre deux coupures, enveloppe exponentielle ou en cloche
        public Pad Noise(double lo, double hi, double amp, double decay, double at = 0, double attack = 0.0003)
        {
            int i0 = (int)Math.Floor(at * SR), n = Math.Min(d.Length, i0 + (int)Math.Ceiling((attack + decay * 7) * SR));
            double a = 1 - Math.Exp(-TAU * hi / SR), b = 1 - Math.Exp(-TAU * lo / SR), l1 = 0, l2 = 0, h = 0;
            for (int i = i0; i < n; i++)
            {
                double t = (i - i0) / SR;
                l1 += a * (Rnd() - l1); l2 += a * (l1 - l2); h += b * (l2 - h);
                d[i] = (float)(d[i] + (l2 - h) * amp * (t < attack ? t / attack : Math.Exp(-(t - attack) / decay)));
            }
            return this;
        }
        public Pad Add(float[] src, double at = 0, double gain = 1)
        {
            int i0 = (int)Math.Floor(at * SR);
            for (int i = 0; i0 + i < d.Length && i + 1 < src.Length; i++) d[i0 + i] = (float)(d[i0 + i] + src[i] * gain);
            return this;
        }
        // niveau perçu constant d'un kit à l'autre, crête sous la saturation
        public float[] Done(double level = 0.2, double windowSec = 0.05)
        {
            int n = Math.Min(d.Length, (int)Math.Floor(windowSec * SR));
            double best = 1e-9, sum = 0;
            for (int i = 0; i < d.Length; i++) { sum += (double)d[i] * d[i]; if (i >= n) sum -= (double)d[i - n] * d[i - n]; if (sum > best) best = sum; }
            double g = level / Math.Sqrt(best / n); int fade = Math.Min(400, d.Length);
            for (int i = 0; i < d.Length; i++) d[i] = (float)(Math.Tanh(d[i] * g * 1.1) * 0.92);
            for (int i = 0; i < fade; i++) d[d.Length - 1 - i] = (float)(d[d.Length - 1 - i] * ((double)i / fade));
            return d;
        }
    }

    // volume, repos minimal (s), voix simultanées, fabrique
    public sealed class SoundSpec
    {
        public string name; public double volume, rest; public int voices; public Func<Synth, float[]> make;
    }

    // Une instance par fil d'exécution : seul le tirage au hasard a un état.
    public sealed class Synth
    {
        public const double SR = 44100;
        const double TAU = Math.PI * 2;
        readonly Func<double> random;
        public Synth(Func<double> random) { this.random = random; }
        double Rnd() => random() * 2 - 1;
        double J() => 1 + Rnd() * 0.022;
        Pad New(double sec) => new Pad(sec, random);
        public static double Midi(double m) => 440 * Math.Pow(2, (m - 69) / 12);

        static Son O(double pitch, double bright = double.NaN, double click = double.NaN) => new Son { voice = "thock", pitch = pitch, bright = bright, click = click };

        // Voix des kits. s : taille de touche (1 normale, 1.6 espace). up : remontée de la touche.
        void Thock(Pad p, Son o, double s, bool up = false)
        {
            double k = o.pitch * (up ? 1.55 : 1) / Math.Pow(s, 0.42), br = double.IsNaN(o.bright) ? 1 : o.bright, a = up ? 0.5 : 1;
            p.Mode(112 * k * J(), 1.05 * a, 0.050 * s, 0, 0.35, 0.008).Mode(187 * k * J(), 0.95 * a, 0.044, 0, 0.2, 0.006)
                .Mode(312 * k * J(), 0.85, 0.032).Mode(505 * k * J(), 0.55 * br, 0.022).Mode(840 * k * J(), 0.27 * br, 0.013)
                .Mode(1530 * k * J(), 0.09 * br, 0.007).Mode(2700 * J(), 0.05 * br, 0.004);
            p.Noise(120, 1500 * br, 1.5, 0.007).Noise(2500, 7000, 0.35 * (double.IsNaN(o.click) ? 1 : o.click), 0.0016);
            if (s > 1.2 && !up) p.Mode(410 * J(), 0.10, 0.03, 0.016).Noise(900, 2600, 0.25, 0.006, 0.014);     // stabilisateur
        }
        void Pop(Pad p, double s, bool up)
        {
            double f = (up ? 620 : 330) / Math.Pow(s, 0.4) * J();
            p.Mode(f, 1, 0.034, 0, up ? 0.5 : -0.52, 0.018).Mode(f * 2.02, 0.22, 0.016, 0, -0.45, 0.016).Noise(700, 3200, 0.25, 0.0025);
        }
        void Voice(Pad p, Son o, double s, bool up)
        {
            double f;
            switch (o.voice)
            {
                case "thock": Thock(p, o, s, up); break;
                case "clicky":
                    Thock(p, O(o.pitch * 1.25, 1.3, 1), s, up);
                    double at = up ? 0.004 : 0;
                    p.Mode(3900 * J(), 0.55, 0.0045, at).Mode(5600 * J(), 0.35, 0.003, at).Noise(3000, 9000, 1.1, 0.0022, at);
                    break;
                case "wood":
                    f = 392 * (up ? 1.5 : 1) / Math.Pow(s, 0.5) * J();
                    p.Mode(f, 1, 0.055).Mode(f * 2.76, 0.42, 0.022).Mode(f * 5.4, 0.16, 0.010).Mode(f * 0.5, 0.45, 0.035).Noise(300, 2600, 0.9, 0.004);
                    break;
                case "pop": Pop(p, s, up); break;
                case "stone":
                    f = 690 * (up ? 1.35 : 1) / Math.Pow(s, 0.45) * J();
                    p.Mode(f, 0.7, 0.016).Mode(f * 1.62, 0.5, 0.011).Mode(f * 2.41, 0.3, 0.008).Mode(150 / Math.Pow(s, 0.4), 0.95, 0.036).Mode(f * 3.8, 0.14, 0.005).Noise(400, 3600, 1.2, 0.004);
                    break;
                case "glass":
                    f = (up ? 2090 : 1568) / Math.Pow(s, 0.6) * J();
                    p.Mode(f, 0.42, 0.10).Mode(f * 2.32, 0.2, 0.055).Mode(f * 4.25, 0.08, 0.025).Mode(165, 0.7, 0.035).Noise(1500, 6000, 0.35, 0.002);
                    break;
                case "typewriter":
                    p.Mode(205 * J(), 0.8, 0.028).Mode(1180 * J(), 0.42, 0.014).Mode(2430 * J(), 0.34, 0.010).Mode(3820 * J(), 0.2, 0.007).Noise(700, 6500, 1.7, 0.0045);
                    if (!up) p.Noise(1200, 5200, 0.7, 0.004, 0.026).Mode(1720 * J(), 0.16, 0.009, 0.026);              // retour de la barre à caractères
                    if (s > 1.3 && !up) p.Mode(2637, 0.20, 0.30, 0.03).Mode(2637 * 2.71, 0.07, 0.16, 0.03);          // clochette de fin de ligne
                    break;
                case "drop":
                    f = (up ? 1080 : 700) / Math.Pow(s, 0.5) * J();
                    p.Mode(f, 0.9, 0.046, 0.004, -0.42, 0.024).Mode(f * 1.5, 0.28, 0.03, 0.018, -0.5, 0.02).Mode(140, 0.35, 0.03).Noise(1200, 4000, 0.18, 0.003);
                    break;
                case "brass":
                    f = (up ? 740 : 523) / Math.Pow(s, 0.5) * J();
                    p.Mode(98, 0.8, 0.05).Mode(f, 0.42, 0.13).Mode(f * 1.503, 0.24, 0.10).Mode(f * 2.67, 0.17, 0.06).Mode(f * 4.1, 0.08, 0.03).Noise(300, 3800, 0.9, 0.004);
                    break;
                case "arcade":
                    f = (up ? 988 : 330) / Math.Pow(s, 0.5);
                    double ph = 0; var d = p.d;
                    for (int i = 0; i < d.Length; i++) { double t = i / SR, fr = f * (t < 0.022 ? 1 : 1.5); ph = (ph + fr / SR) % 1; d[i] = (float)(d[i] + ((ph < 0.25 ? 1 : -1) + 0.5) * 0.4 * Math.Exp(-t / (up ? 0.014 : 0.03))); }
                    p.Mode(120, 0.9, 0.03, 0, 1.2, 0.01);
                    break;
                case "snow":
                    for (int k = 0; k < (up ? 4 : 10); k++) { double amp = 0.7 * random() + 0.25, decay = 0.0022 + random() * 0.003, when = Math.Pow(random(), 1.5) * 0.055; p.Noise(900, 5200, amp, decay, when, 0.0006); }
                    p.Noise(150, 900, 1.4, 0.022, 0, 0.004).Mode(130 / Math.Pow(s, 0.4), 0.65, 0.04);
                    break;
                case "cosmos":
                    f = Midi(up ? 84 : STARS[(int)Math.Floor(random() * 5)]) / (s > 1.3 ? 2 : 1);
                    p.Mode(f, 0.42, 0.26).Mode(f * 2.0, 0.16, 0.14).Mode(f * 5.42, 0.06, 0.03).Mode(120, 0.85, 0.05).Noise(400, 2200, 0.5, 0.004);
                    break;
                default: throw new ArgumentException("Voix inconnue : " + o.voice);
            }
        }
        static readonly int[] STARS = { 72, 74, 76, 79, 81 };

        public float[] KeySound(Son son, double size, bool up)
        {
            var p = New(son.voice == "cosmos" || son.voice == "glass" || son.voice == "brass" || son.voice == "typewriter" && size > 1.3 ? 0.9 : 0.34);
            Voice(p, son, size, up);
            return p.Done(up ? 0.075 : 0.24 * (size > 1.3 ? 1.1 : 1));
        }
        public float[] Make(string name) => SOUNDS[INDEX[name]].make(this);

        float[] Reveal(int[] notes, double decay, bool boom = false)
        {
            var p = New(0.8 + decay * 2.6);
            if (boom) p.Mode(50, 1.6, 0.25, 0, 1.8, 0.05).Noise(60, 800, 2, 0.04).Noise(4000, 11000, 0.35, 0.35, 0, 0.02);
            else Pop(p, 1, false);
            for (int k = 0; k < notes.Length; k++) p.Mode(Midi(notes[k]), 0.4, decay * 0.55, k * 0.045).Mode(Midi(notes[k]) * 3.93, 0.08, 0.05, k * 0.045);
            return p.Done(boom ? 0.25 : 0.18, 0.1);
        }

        static SoundSpec Spec(string name, double volume, double rest, int voices, Func<Synth, float[]> make) => new SoundSpec { name = name, volume = volume, rest = rest, voices = voices, make = make };

        // Sons de l'usine
        public static readonly SoundSpec[] SOUNDS =
        {
            Spec("lache", 0.42, 0.09, 3, y => { var p = y.New(0.3); y.Thock(p, O(0.82, 0.5, 0.2), 1.4); return p.Done(0.2); }),
            Spec("circuit", 0.30, 0.10, 2, y => y.New(0.3).Noise(1800, 5200, 0.6, 0.012, 0, 0.02).Mode(620, 0.5, 0.02, 0.05).Mode(1240, 0.3, 0.014, 0.05).Noise(500, 4000, 1, 0.004, 0.05).Done(0.15)),
            Spec("mousse", 0.42, 0.10, 2, y => y.New(0.42).Noise(60, 520, 2, 0.05, 0, 0.05).Mode(92, 0.9, 0.07, 0.045, 0.6, 0.03).Done(0.2)),
            Spec("switch", 0.36, 0.10, 2, y => { var p = y.New(0.5); for (int k = 0; k < 8; k++) { var q = y.New(0.12); y.Thock(q, O(1.9 + k * 0.09, 1.6, 1.6), 1); p.Add(q.d, k * 0.036, 0.6 + k * 0.04); } return p.Done(0.18); }),
            Spec("keycap", 0.44, 0.10, 2, y => { var p = y.New(0.75); for (int k = 0; k < 10; k++) { var q = y.New(0.25); y.Thock(q, O(1 + k * 0.07, 0.8, 0.6), 1); p.Add(q.d, k * 0.038 + y.random() * 0.008, 0.55 + 0.04 * k); } return p.Done(0.2); }),
            Spec("rgb", 0.26, 0.12, 2, y => { var p = y.New(1.1); int k = 0; foreach (int m in new[] { 72, 76, 79, 83, 86, 91 }) { p.Mode(Midi(m), 0.3, 0.16, k * 0.034).Mode(Midi(m) * 3.01, 0.05, 0.05, k * 0.034); k++; } return p.Done(0.13); }),
            Spec("test", 0.36, 0.10, 2, y => { var p = y.New(0.7); int k = 0; foreach (int m in new[] { 60, 64, 67, 72, 76 }) { var q = y.New(0.2); y.Thock(q, O(1.1, double.NaN, 0.8), 1); p.Add(q.d, k * 0.055, 0.7); p.Mode(Midi(m), 0.34, 0.09, k * 0.055); k++; } return p.Done(0.18); }),
            Spec("colis", 0.40, 0.12, 2, y => y.New(0.55).Noise(900, 4200, 0.8, 0.02, 0, 0.09).Mode(330, 0.9, 0.035, 0.16, -0.5, 0.02).Mode(130, 0.8, 0.05, 0.16).Noise(200, 1600, 1, 0.006, 0.16).Done(0.18)),
            Spec("vente", 0.34, 0.07, 4, y => y.New(0.6).Mode(1318.5, 0.5, 0.055).Mode(1975.5, 0.55, 0.13, 0.055).Mode(3951, 0.12, 0.05, 0.055).Mode(5274, 0.06, 0.02).Noise(3000, 9000, 0.25, 0.002).Done(0.13)),
            Spec("piece", 0.20, 0.035, 5, y => y.New(0.22).Mode(2093, 0.5, 0.035).Mode(4186, 0.2, 0.018).Mode(6100, 0.08, 0.008).Done(0.1)),
            Spec("achat", 0.62, 0.03, 5, y => { var p = y.New(0.6); y.Thock(p, O(0.95, double.NaN, 0.7), 1.2); p.Mode(Midi(76), 0.3, 0.10, 0.012).Mode(Midi(83), 0.22, 0.14, 0.05); return p.Done(0.24); }),
            Spec("machine", 0.80, 0.2, 1, y => { var p = y.New(1.9); p.Mode(58, 1.5, 0.16, 0, 1.1, 0.04).Noise(60, 900, 2.2, 0.03).Noise(1500, 6000, 0.7, 0.07, 0.03, 0.02); int k = 0; foreach (int m in new[] { 60, 67, 72, 76, 79, 84 }) { p.Mode(Midi(m), 0.4, 0.28, 0.10 + k * 0.055).Mode(Midi(m) * 2.76, 0.09, 0.06, 0.10 + k * 0.055); k++; } return p.Done(0.24, 0.12); }),
            Spec("palier", 0.66, 0.15, 2, y => { var p = y.New(1.5); int k = 0; foreach (int m in new[] { 72, 76, 79, 84, 88 }) { p.Mode(Midi(m), 0.4, 0.24, k * 0.06).Mode(Midi(m) * 4, 0.07, 0.05, k * 0.06); k++; } return p.Done(0.2, 0.1); }),
            Spec("refus", 0.40, 0.25, 1, y => y.New(0.3).Mode(165, 0.9, 0.04, 0, 0.1).Mode(147, 0.9, 0.05, 0.09).Noise(100, 700, 0.7, 0.008).Noise(100, 700, 0.7, 0.008, 0.09).Done(0.16)),
            Spec("clic", 0.44, 0.03, 3, y => { var p = y.New(0.2); y.Thock(p, O(1.45, 0.9, 0.8), 1); return p.Done(0.16); }),
            Spec("lettre", 0.30, 0.02, 4, y => y.New(0.8).Mode(523.25, 0.6, 0.17).Mode(523.25 * 3.93, 0.18, 0.045).Mode(523.25 * 9.2, 0.05, 0.012).Done(0.14)),
            Spec("mot", 0.56, 0.2, 2, y => { var p = y.New(1.6); foreach (var (m, t) in new[] { (72, 0), (79, 0.07), (84, 0.14), (88, 0.14), (91, 0.21) }) p.Mode(Midi(m), 0.4, 0.26, t).Mode(Midi(m) * 3.93, 0.1, 0.05, t); return p.Done(0.19, 0.1); }),
            Spec("pret", 0.50, 0.5, 1, y => { var p = y.New(1.4); for (int k = 0; k < 3; k++) p.Mode(Midi(79 + k * 5), 0.4, 0.2, k * 0.11).Mode(Midi(91 + k * 5), 0.12, 0.1, k * 0.11); return p.Done(0.17, 0.1); }),
            Spec("frenesie", 0.85, 0.5, 1, y => { var p = y.New(2.6); p.Mode(46, 1.8, 0.34, 0, 2.2, 0.06).Noise(60, 700, 2.6, 0.05).Noise(1800, 9000, 0.9, 0.35, 0, 0.01); int k = 0; foreach (int m in new[] { 48, 60, 67, 72, 76, 79, 84 }) { p.Mode(Midi(m) * y.J(), 0.34, 0.6, k * 0.018).Mode(Midi(m) * 2.004, 0.12, 0.35, k * 0.018); k++; } return p.Done(0.27, 0.15); }),
            Spec("dore", 0.62, 0.1, 2, y => { var p = y.New(1.6); int k = 0; foreach (int m in new[] { 84, 88, 91, 96, 100, 103, 108, 103, 108 }) p.Mode(Midi(m), 0.26, 0.17, k++ * 0.042); return p.Noise(5000, 11000, 0.3, 0.2, 0, 0.05).Done(0.16, 0.1); }),
            Spec("apparait", 0.34, 0.5, 1, y => y.New(1).Mode(1760, 0.3, 0.2).Mode(2637, 0.22, 0.24, 0.06).Mode(3520, 0.14, 0.2, 0.12).Done(0.1, 0.1)),
            Spec("roule", 0.55, 0.3, 1, y => { var p = y.New(1.25); double t = 0; int k = 0; while (t < 1.05) { var q = y.New(0.12); y.Thock(q, O(0.9 + k * 0.045, double.NaN, 0.9), 1); p.Add(q.d, t, 0.35 + 0.65 * t); t += 0.095 * (1 - 0.72 * t); k++; } return p.Done(0.2); }),
            Spec("commun", 0.60, 0.2, 1, y => y.Reveal(new[] { 72, 76, 79 }, 0.2)),
            Spec("rare", 0.64, 0.2, 1, y => y.Reveal(new[] { 72, 76, 79, 84 }, 0.3)),
            Spec("epique", 0.70, 0.2, 1, y => y.Reveal(new[] { 67, 72, 76, 79, 84, 88 }, 0.45)),
            Spec("legende", 0.80, 0.2, 1, y => y.Reveal(new[] { 60, 67, 72, 76, 79, 84, 88, 91 }, 0.7, true)),
            Spec("mythe", 0.90, 0.2, 1, y => y.Reveal(new[] { 48, 60, 67, 72, 76, 79, 83, 86, 91, 96 }, 1.0, true)),
            Spec("drone", 0.40, 1, 1, y =>
            {
                var p = y.New(1.6); var d = p.d; double ph = 0;
                for (int i = 0; i < d.Length; i++) { double t = i / SR, e = Math.Pow(Math.Sin(Math.PI * t / 1.6), 1.5); ph += (150 + 40 * Math.Sin(t * 5)) / SR; d[i] = (float)(((ph % 1) - 0.5) * 0.5 * e * (0.7 + 0.3 * Math.Sin(TAU * 26 * t))); }
                for (int q = 0; q < 2; q++) for (int i = 1; i < d.Length; i++) d[i] = (float)(d[i - 1] + 0.10 * ((double)d[i] - d[i - 1]));
                return p.Done(0.12, 0.2);
            }),
            Spec("neuve", 0.95, 1, 1, y => { var p = y.New(4.2); p.Noise(200, 5200, 1.1, 0.25, 0, 1.1).Mode(42, 2, 0.5, 1.1, 2, 0.08); int k = 0; foreach (int m in new[] { 48, 55, 60, 64, 67, 72, 76, 79, 84, 88 }) { p.Mode(Midi(m), 0.34, 0.95, 1.1 + k * 0.03).Mode(Midi(m) * 2.003, 0.12, 0.5, 1.1 + k * 0.03); k++; } return p.Done(0.26, 0.2); }),
        };
        public static readonly Dictionary<string, int> INDEX = Index();
        static Dictionary<string, int> Index() { var m = new Dictionary<string, int>(); for (int i = 0; i < SOUNDS.Length; i++) m[SOUNDS[i].name] = i; return m; }
    }
}
