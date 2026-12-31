// Musique et effets calculés : chaque ligne a sa note, l'usine qui grandit joue plus riche.
// Équivalent de js/audio/sound.js ; le navigateur fournissait oscillateurs, écho et compresseur, recopiés ici.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Orbitri
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class Sound : MonoBehaviour
    {
        enum Wave { Sine, Triangle, Square, Noise }
        enum Bus { Effects, Music }
        sealed class Voice
        {
            public Wave Wave; public Bus Bus; public double Start, Len, F, Bend, Vol, Q = 1, Phase;
            double x1, x2, y1, y2, seed = 1;
            public bool Done(double t) => t > Start + Len + .03;
            double Gain(double t)
            {
                double up = Wave == Wave.Noise ? Len * .15 : Math.Min(.02, Len / 4);
                if (t < up) return Vol * t / up;
                return t >= Len ? .0008 : Vol * Math.Pow(.0008 / Vol, (t - up) / (Len - up));
            }
            static double Blep(double p, double d) { if (p < d) { p /= d; return p + p - p * p - 1; } if (p > 1 - d) { p = (p - 1) / d; return p * p + p + p + 1; } return 0; }
            public double Next(double time, double rate)
            {
                double t = time - Start; if (t < 0) return 0;
                double f = Bend == 0 ? F : F * Math.Pow(Bend, Math.Min(1, t / Len)), o;
                if (Wave == Wave.Noise)
                {
                    seed = seed * 16807 % 2147483647; double x = seed / 1073741823.5 - 1, w = 2 * Math.PI * f / rate, a = Math.Sin(w) / (2 * Q), n = 1 + a;
                    o = (a * x - a * x2 + 2 * Math.Cos(w) * y1 - (1 - a) * y2) / n; x2 = x1; x1 = x; y2 = y1; y1 = o;
                }
                else
                {
                    double d = f / rate; Phase += d; if (Phase >= 1) Phase -= 1;
                    o = Wave == Wave.Sine ? Math.Sin(Phase * 2 * Math.PI) : Wave == Wave.Triangle ? (Phase < .25 ? 4 * Phase : Phase < .75 ? 2 - 4 * Phase : 4 * Phase - 4) : (Phase < .5 ? 1 : -1) + Blep(Phase, d) - Blep((Phase + .5) % 1, d);
                }
                return o * Gain(t);
            }
        }

        static readonly int[] scale = { 0, 2, 4, 7, 9, 12, 14 };
        static readonly int[][] chords = { new[] { 0, 7, 16 }, new[] { -3, 4, 12 }, new[] { -7, 0, 9 }, new[] { -5, 2, 11 } };
        static double Hz(double n) => 261.63 * Math.Pow(2, n / 12);

        public double Music = .4, Effects = .7;
        public int Open = 1;
        readonly Dictionary<string, double> last = new Dictionary<string, double>();
        readonly List<Voice> voices = new List<Voice>();
        int beat; double next;
        volatile bool awake;
        double clock, rate = 48000;               // horloge du son, avancée par le fil audio
        double[] echo; int head;
        double musicGain, effectsGain;
        public double Peak, Energy; public long Heard;   // relevé du contrôle automatique

        AudioSource source; double heardAt, heardClock;
        void Awake() { source = GetComponent<AudioSource>(); source.loop = true; source.spatialBlend = 0; source.playOnAwake = false; Knee(); Restart(true); }
        void OnEnable() => AudioSettings.OnAudioConfigurationChanged += Restart;
        void OnDisable() => AudioSettings.OnAudioConfigurationChanged -= Restart;
        // Casque branché ou débranché : Unity arrête la source et perd le clip, il faut tout relancer.
        void Restart(bool device)
        {
            int r = AudioSettings.outputSampleRate; if (r <= 0) return;
            lock (voices) if (echo == null || r != (int)rate) { rate = r; echo = new double[(int)(rate * .38)]; head = 0; }
            var old = source.clip; source.Stop(); source.clip = AudioClip.Create("Silence", r, 1, r, false); source.Play(); if (old) Destroy(old);
            heardAt = Time.realtimeSinceStartupAsDouble; heardClock = clock;
        }
        // la nouvelle sortie n'est pas toujours prête quand Unity prévient : tant que l'horloge du son est arrêtée, on réessaie
        void Watch()
        {
            double t = Time.realtimeSinceStartupAsDouble;
            if (clock != heardClock) { heardClock = clock; heardAt = t; } else if (t - heardAt > 3) Restart(true);
        }
        // comme sur le web, le son commence au premier geste
        public void Wake() { if (awake) return; Levels(); lock (voices) next = clock + .1; awake = true; }
        public void Levels() { musicGain = Math.Pow(Music, 1.5) * .5; effectsGain = Math.Pow(Effects, 1.5) * .7; }

        void Note(double f, double t, double len, double vol, Wave wave = Wave.Sine, Bus bus = Bus.Effects, double bend = 0) => voices.Add(new Voice { F = f, Start = t, Len = len, Vol = vol, Wave = wave, Bus = bus, Bend = bend == 0 ? 0 : Math.Max(20, f * bend) / f });
        void Hiss(double t, double len, double vol, double f0, double f1, double q = 1) => voices.Add(new Voice { F = f0, Bend = f1 / f0, Start = t, Len = len, Vol = vol, Wave = Wave.Noise, Q = q });

        public void Play(string kind, int i = 0)
        {
            if (!awake || Effects == 0) return;
            lock (voices)
            {
                double t = clock + .005, gap = kind == "made" ? .16 : kind == "launch" ? .5 : kind == "scan" ? .2 : .05;
                if (last.TryGetValue(kind, out double was) && t - was < gap) return; last[kind] = t;
                void Run(int[] notes, double step, double len, double vol, Wave w, int up) { for (int k = 0; k < notes.Length; k++) Note(Hz(notes[k] + up), t + k * step, len, vol, w); }
                switch (kind)
                {
                    case "made": Note(Hz(scale[i] + 12), t, .35, .07, Wave.Triangle); break;
                    case "scan": Note(Hz(31), t, .07, .018, Wave.Square); break;
                    case "hand": Note(Hz(scale[i % 7] + 12), t, .16, .22, Wave.Triangle); Note(Hz(scale[i % 7] + 24), t + .06, .26, .16); break;
                    case "launch": Hiss(t, 1.7, .22, 180, 1100, .7); Note(Hz(-12), t, .9, .1, Wave.Sine, Bus.Effects, 2.4); break;
                    case "buy": Note(Hz(12), t, .12, .16, Wave.Triangle); Note(Hz(19), t + .07, .22, .16, Wave.Triangle); break;
                    case "built": Run(new[] { 0, 4, 7, 12 }, .08, .4, .15, Wave.Triangle, 12); break;
                    case "find": Run(new[] { 7, 12, 16, 19, 24 }, .07, .5, .13, Wave.Sine, 12); break;
                    case "goal": Run(new[] { 0, 7, 12, 16 }, .1, .6, .14, Wave.Triangle, 12); break;
                    case "zone": Hiss(t, 1.2, .12, 300, 1600); Run(new[] { 0, 4, 7, 11, 14, 19 }, .11, 1, .13, Wave.Triangle, 0); break;
                    case "no": Note(Hz(-3), t, .14, .12, Wave.Triangle, Bus.Effects, .8); break;
                    case "tap": Note(Hz(24), t, .05, .05); break;
                }
            }
        }
        // la musique s'écrit un quart de seconde à l'avance
        public void Tick()
        {
            Watch(); if (!awake) return;
            lock (voices)
            {
                double now = clock; if (Music == 0) { next = now + .1; return; }
                if (next < now - .5) next = now + .05;
                while (next < now + .25)
                {
                    int b = beat++; double t = next; var ch = chords[(b >> 4) % 4]; next += .29;
                    if (b % 16 == 0)
                    {
                        foreach (int n in ch) { Note(Hz(n - 12), t, 5, .075, Wave.Triangle, Bus.Music); Note(Hz(n - 12) * 1.004, t, 5, .05, Wave.Sine, Bus.Music); }
                        Note(Hz(ch[0] - 24), t, 4.4, .16, Wave.Sine, Bus.Music);
                    }
                    double seed = Math.Sin(b * 91.7 + (b >> 6) * 13) * 1e4, r = seed - Math.Floor(seed);
                    if (b % 2 == 0 && r < .3 + Open * .05) Note(Hz(ch[(int)Math.Floor(r * 97) % 3] + 12 + (r > .4 ? 12 : 0)), t, 1.5, .05, Wave.Sine, Bus.Music);
                    if (Open > 2 && b % 8 == 4) Note(Hz(ch[0] - 12), t, .3, .06, Wave.Triangle, Bus.Music);
                    if (Open > 4 && b % 4 == 2) Note(Hz(36), t, .04, .012, Wave.Square, Bus.Music);
                }
            }
        }

        // ------------------------------------------------------------- compresseur du navigateur (−24 dB, coude 30, 12:1)
        const double T = .0630957, KNEE = 1.9952623;
        double k = 5, kneeDb, makeup = 1, gain = 1, average = 1;
        static double Db(double x) => 20 * Math.Log10(x);
        double Curve(double x) => x < T ? x : T + (1 - Math.Exp(-k * (x - T))) / k;
        double Shape(double x) => x < KNEE ? Curve(x) : Math.Pow(10, (kneeDb + (Db(x) - Db(KNEE)) / 12) / 20);
        void Knee()
        {
            double lo = .1, hi = 10000;
            for (int i = 0; i < 15; i++) { double slope = (Db(Curve(KNEE * 1.001)) - Db(Curve(KNEE))) / Db(1.001); if (slope < 1 / 12.0) hi = k; else lo = k; k = Math.Sqrt(lo * hi); }
            kneeDb = Db(Curve(KNEE)); makeup = Math.Pow(1 / Shape(1), .6);
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (!awake) { clock += data.Length / channels / rate; return; }
            double attack = 1 - Math.Exp(-1 / (.003 * rate)), release = 1 - Math.Exp(-1 / (.25 * rate)), peak = 0, sum = 0;
            lock (voices)
            {
                for (int i = 0; i < data.Length; i += channels)
                {
                    double m = 0, f = 0, now = clock;
                    for (int v = 0; v < voices.Count; v++) { var o = voices[v]; double s = o.Next(now, rate); if (o.Bus == Bus.Music) m += s; else f += s; }
                    double late = echo[head]; echo[head] = m + late * .34; head = (head + 1) % echo.Length;
                    double x = (m + late * .3) * musicGain + f * effectsGain, a = Math.Abs(x), want = a < .0001 ? 1 : Math.Min(1, Shape(a) / a);
                    average += (want - average) * (want < average ? 1 : .004); gain += (average - gain) * (average < gain ? attack : release);
                    x *= gain * makeup; peak = Math.Max(peak, Math.Abs(x)); sum += x * x;
                    for (int c = 0; c < channels; c++) data[i + c] = (float)Math.Max(-1, Math.Min(1, x));
                    clock += 1 / rate;
                }
                voices.RemoveAll(v => v.Done(clock));
            }
            Peak = Math.Max(Peak, peak); Energy += sum; Heard += data.Length / channels;
        }
    }
}
