using System;
using System.Collections.Generic;

namespace Vallee
{
    // Tous les sons sont calculés : aucun fichier audio. La musique est une boîte à musique qui improvise sans fin.
    // Traduit de js/audio/sound.js ; `Render` remplit directement le tampon de la carte son, à la place du moteur du navigateur.
    public sealed class Sound
    {
        static readonly int[] SCALE = { 0, 2, 4, 7, 9, 12, 14, 16, 19 }, STEPS = { -2, -1, -1, 1, 1, 2 };
        static readonly int[][] CHORDS = { new[] { 0, 4, 7 }, new[] { 9, 12, 16 }, new[] { 5, 9, 12 }, new[] { 7, 11, 14 } };
        static readonly (double k, double g)[] PARTIALS = { (1, 1), (2.01, .28), (3.98, .09) };
        static double Hz(double n) => 261.63 * Math.Pow(2, n / 12);

        sealed class Tone { public bool music, triangle; public double start, stop, step, phase, peak, fall, level; }

        readonly object door = new object();
        readonly Settings settings;
        readonly List<Tone> tones = new List<Tone>();
        readonly Random luck;
        int rate;
        double[] echo;
        double b0, b1, a1, a2;
        double x1, x2, y1, y2, next, last;
        long now;              // échantillons déjà joués
        int beat, at = 4, head;
        bool awake, paused;
        double loudMusic, loudEffects;
        public int Voices { get { lock (door) return tones.Count; } }
        public bool Awake => awake;

        public Sound(Settings settings, int rate, int seed = 0)
        {
            this.settings = settings;
            luck = seed == 0 ? new Random() : new Random(seed);
            Tune(rate);
            Volumes();
        }
        void Tune(int rate)
        {
            this.rate = rate;
            head = 0;
            echo = new double[Math.Max(1, (int)Math.Round(.33 * rate))];
            // Passe-bas du navigateur : 2 600 Hz, résonance de 1 dB.
            double w = 2 * Math.PI * 2600 / rate, alpha = Math.Sin(w) / (2 * Math.Pow(10, 1 / 20.0)), a0 = 1 + alpha, cos = Math.Cos(w);
            b0 = (1 - cos) / 2 / a0; b1 = (1 - cos) / a0; a1 = -2 * cos / a0; a2 = (1 - alpha) / a0;
        }
        // Un casque branché peut changer la cadence de la carte son : la musique continue à la même hauteur, au même endroit.
        public void Retune(int rate)
        {
            lock (door)
            {
                if (rate <= 0 || rate == this.rate) return;
                double k = this.rate / (double)rate;
                now = (long)Math.Round(now / k);
                x1 = x2 = y1 = y2 = 0;
                foreach (var o in tones) { o.step *= k; o.fall = Math.Pow(o.fall, k); }
                Tune(rate);
            }
        }
        public int Rate => rate;
        public long Played { get { lock (door) return now; } }
        double Clock => now / (double)rate;
        // Comme sur le web, rien ne sonne avant le premier geste.
        public void Wake() { lock (door) { if (awake) return; awake = true; next = Clock + .3; } }
        public void Volumes() { lock (door) { loudMusic = settings.musique / 100 * .5; loudEffects = settings.effets / 100 * .6; } }
        public void Pause(bool on) { lock (door) paused = on; }

        // Une cloche : trois partiels, attaque de 6 ms, chute exponentielle.
        void Bell(bool music, double f, double t, double length, double v, bool triangle = false)
        {
            foreach (var (k, g) in PARTIALS)
            {
                double peak = v * g, end = length / Math.Sqrt(k);
                tones.Add(new Tone { music = music, triangle = triangle, start = t, stop = t + length + .05, step = f * k / rate, peak = peak, fall = Math.Pow(.0001 / peak, 1 / ((end - .006) * rate)), level = peak });
            }
        }
        // Pour l'épreuve : une seule cloche connue sur la voie de la musique, écho et passe-bas compris.
        public void Probe() { lock (door) { next = double.MaxValue; Bell(true, Hz(0), .005, 1.3, .32, true); } }
        void Compose(double until)
        {
            if (settings.musique == 0) { next = Math.Max(next, Clock + .1); return; }
            while (next < until)
            {
                var chord = CHORDS[(beat >> 3) % 4];
                int b = beat % 8;
                double t = next;
                if (b == 0) Bell(true, Hz(chord[0] - 12), t, 2.6, .32, true);
                if (b == 4) Bell(true, Hz(chord[2] - 12), t, 1.8, .2, true);
                if (b % 2 == 0) Bell(true, Hz(chord[(b >> 1) % 3]), t, 1.3, .12);
                // La mélodie marche par petits pas et revient toujours vers l'accord.
                if (luck.NextDouble() < (b % 2 == 0 ? .72 : .26))
                {
                    at = Math.Max(1, Math.Min(SCALE.Length - 1, at + STEPS[luck.Next(6)]));
                    Bell(true, Hz(SCALE[at] + 12), t, 1.7, .26);
                }
                beat++;
                next += .31;
            }
        }
        public void Fx(string name)
        {
            lock (door)
            {
                if (!awake || paused || settings.effets == 0) return;
                double t = Clock + .005;
                void n(double k, double d, double l, double v, bool triangle = false) => Bell(false, Hz(k), t + d, l, v, triangle);
                switch (name)
                {
                    case "vente": if (t - last < .16) return; last = t; n(24 + SCALE[luck.Next(5)], 0, .22, .055); break;
                    case "achat": n(12, 0, .3, .3); n(19, .07, .5, .3); break;
                    case "ouvert": { int i = 0; foreach (int k in new[] { 0, 4, 7, 12 }) n(k + 12, i++ * .08, .8, .26); break; }
                    case "objectif": { int i = 0; foreach (int k in new[] { 7, 12, 16, 19, 24 }) n(k + 12, i++ * .09, 1.1, .24); break; }
                    case "refus": n(-5, 0, .16, .22, true); break;
                    case "traineau": for (int i = 0; i < 7; i++) n(31 + i % 2 * 2, i * .09, .16, .12); break;
                    default: n(17, 0, .1, .12); break;
                }
            }
        }
        // Appelé par la carte son : `data` contient `channels` voies entrelacées, toutes identiques.
        public void Render(float[] data, int channels)
        {
            lock (door)
            {
                if (!awake || paused) { Array.Clear(data, 0, data.Length); return; }
                int frames = data.Length / channels;
                Compose((now + frames) / (double)rate);
                double attack = .006 * rate;
                for (int i = 0; i < frames; i++)
                {
                    double t = (now + i) / (double)rate, music = 0, effects = 0;
                    for (int k = tones.Count - 1; k >= 0; k--)
                    {
                        var o = tones[k];
                        if (t < o.start) continue;
                        if (t >= o.stop) { tones[k] = tones[tones.Count - 1]; tones.RemoveAt(tones.Count - 1); continue; }
                        double age = (t - o.start) * rate, p = o.phase, level;
                        if (age < attack) level = o.peak * age / attack;
                        else { level = o.level; if (o.level > .0001) o.level = Math.Max(.0001, o.level * o.fall); }
                        double wave = o.triangle ? (p < .25 ? 4 * p : p < .75 ? 2 - 4 * p : 4 * p - 4) : Math.Sin(2 * Math.PI * p);
                        o.phase = p + o.step - Math.Floor(p + o.step);
                        if (o.music) music += wave * level; else effects += wave * level;
                    }
                    music *= loudMusic;
                    double soft = b0 * music + b1 * x1 + b0 * x2 - a1 * y1 - a2 * y2;
                    x2 = x1; x1 = music; y2 = y1; y1 = soft;
                    double back = echo[head] * .32;
                    echo[head] = soft + back;
                    head = (head + 1) % echo.Length;
                    float v = (float)Math.Max(-1, Math.Min(1, soft + back + effects * loudEffects));
                    for (int c = 0; c < channels; c++) data[i * channels + c] = v;
                }
                now += frames;
            }
        }
    }
}
