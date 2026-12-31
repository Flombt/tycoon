// Le son : port de js/audio/sound.js. Tout est calculé ici, aucune ressource extérieure. Rien ne joue avant le premier geste ;
// la musique se compose hors du fil principal pour ne pas figer l'image.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace Usine
{
    public sealed class Sound
    {
        const int HZ = 22050, Root = 60; const double TAU = Math.PI * 2, Tempo = 104;
        static readonly int[] Scale = { 0, 2, 4, 5, 7, 9, 10 };                          // mixolydien, marimba
        // volume, repos minimal entre deux lectures (s), voix simultanées
        static readonly Dictionary<string, (float gain, double rest, int most)> Voices = new Dictionary<string, (float, double, int)>
        { ["clic"] = (.34f, .06, 1), ["achat"] = (.46f, .1, 2), ["refus"] = (.3f, .25, 1), ["ouverture"] = (.55f, .4, 1), ["objectif"] = (.5f, .6, 1) };
        static double Freq(int m) => 440 * Math.Pow(2, (m - 69) / 12.0);
        static int Degree(int d) => Root + 12 * (int)Math.Floor(d / 7.0) + Scale[(d % 7 + 7) % 7];

        readonly GameObject host; readonly List<AudioSource> pool = new List<AudioSource>(); readonly Dictionary<string, AudioClip> bank = new Dictionary<string, AudioClip>(); readonly Dictionary<string, double> last = new Dictionary<string, double>();
        AudioSource tune, room; Task<(float[] music, float[] factory)> work; bool awake, asleep; double music = .4, effects = .7;
        public int Played { get; private set; }
        public bool Playing => tune != null && tune.isPlaying;
        readonly Dictionary<string, float[]> scores = new Dictionary<string, float[]>(); float[] song, hum; bool lost;
        // Casque branché ou débranché : Unity coupe tout et vide les sons fabriqués ici. On les refait à l'image suivante.
        public Sound(GameObject host) { this.host = host; AudioSettings.OnAudioConfigurationChanged += _ => lost = true; }
        public void Unplugged() => lost = true;
        public bool Whole => !lost && tune.clip != null && bank.Values.All(c => c != null && c.samples > 0);
        void Renew()
        {
            lost = false; if (!awake) return;
            foreach (var p in scores.ToArray()) Keep(p.Key, p.Value);
            foreach (var s in pool) { s.Stop(); s.clip = null; }
            if (tune != null) { Refill(tune, song, 2); Refill(room, hum, 1); AudioListener.pause = asleep; }
        }
        void Keep(string k, float[] y) { if (bank.TryGetValue(k, out var old)) UnityEngine.Object.Destroy(old); scores[k] = y; var c = AudioClip.Create(k, y.Length, 1, HZ, false); c.SetData(y, 0); bank[k] = c; }
        static void Refill(AudioSource s, float[] y, int channels) { float at = s.clip != null ? s.time : 0; var old = s.clip; s.Stop(); var c = AudioClip.Create(old.name, y.Length / channels, channels, HZ, false); c.SetData(y, 0); s.clip = c; UnityEngine.Object.Destroy(old); s.time = Mathf.Min(at, c.length - .1f); s.Play(); }

        public static float[] Note(int midi, double seconds, double force)
        {
            int n = (int)Math.Floor(seconds * HZ); var y = new float[n]; double f = Freq(midi) * TAU / HZ;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)HZ;
                y[i] = (float)((Math.Sin(f * i) * Math.Exp(-t * 4.6) + .32 * Math.Sin(f * 3.93 * i) * Math.Exp(-t * 13) + .1 * Math.Sin(f * 9.2 * i) * Math.Exp(-t * 30)) * force * Math.Min(1, Math.Min(i / 64.0, (n - i) / 900.0)));
            }
            return y;
        }
        static void Lay(float[] track, float[] sound, double at, double gain) { int o = (int)Math.Floor(at * HZ), n = track.Length; for (int i = 0; i < sound.Length; i++) track[(o + i) % n] = (float)(track[(o + i) % n] + (double)sound[i] * gain); }
        static void Even(double peak, params float[][] tracks) { double m = 1e-9; foreach (var t in tracks) foreach (float v in t) m = Math.Max(m, Math.Abs(v)); foreach (var t in tracks) for (int i = 0; i < t.Length; i++) t[i] = (float)(t[i] * (peak / m)); }
        static float[] Run(double gap, double length, double force, params int[] notes) { var y = new float[(int)Math.Ceiling((gap * notes.Length + length) * HZ) + 1]; for (int i = 0; i < notes.Length; i++) Lay(y, Note(notes[i], length, force), i * gap, 1); Even(.9, y); return y; }

        // À appeler depuis un geste de la personne.
        public void Wake()
        {
            if (awake) return;
            awake = true; int T = Root; var G = Scale;
            Keep("clic", Run(.07, .12, .6, T + 12)); Keep("achat", Run(.06, .35, .5, T + 12, T + 12 + G[4])); Keep("refus", Run(.08, .22, .5, T - 5, T - 8));
            Keep("ouverture", Run(.085, .7, .5, T, T + G[2], T + G[4], T + 12, T + 12 + G[2])); Keep("objectif", Run(.1, .9, .5, T + 12, T + 12 + G[2], T + 12 + G[4], T + 24));
            work = Task.Run(() => (Compose(new System.Random()), Factory(new System.Random())));
        }
        // À chaque image : la musique commence dès qu'elle est prête.
        public void Tick()
        {
            if (lost) Renew();
            if (work == null || !work.IsCompleted) return;
            var w = work; work = null;
            if (w.IsFaulted) { Debug.LogException(w.Exception); return; }
            song = w.Result.music; hum = w.Result.factory;
            tune = Loop("musique", w.Result.music, 2); room = Loop("atelier", w.Result.factory, 1); Volumes(music, effects); tune.Play(); room.Play();
        }
        AudioSource Loop(string name, float[] y, int channels) { var c = AudioClip.Create(name, y.Length / channels, channels, HZ, false); c.SetData(y, 0); var s = Source(); s.clip = c; s.loop = true; return s; }
        AudioSource Source() { var s = host.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0; return s; }

        public void Volumes(double music, double effects) { this.music = music; this.effects = effects; if (tune != null) { tune.volume = (float)(music * .5 * .8); room.volume = (float)(music * .5 * .3 / .4); } }
        public void Sleep(bool on) { asleep = on; AudioListener.pause = on; }

        public static float[] Compose(System.Random dice)
        {
            double beat = 60 / Tempo; const int bars = 16; int n = (int)Math.Floor(bars * 4 * beat * HZ); var left = new float[n]; var right = new float[n];
            int[] chords = { 0, 3, 0, 4, 0, 3, 6, 4 }; const int _ = int.MinValue;
            int[][] tunes = { new[] { 0, _, 2, 4, _, 2, _, 4 }, new[] { 4, _, 2, _, 0, 2, _, _ }, new[] { 0, 2, _, 4, _, 5, 4, _ }, new[] { 2, _, _, 0, _, 2, _, _ } };
            for (int m = 0; m < bars; m++)
            {
                int root = chords[m % 8]; double at = m * 4 * beat;
                for (int b = 0; b <= 2; b += 2) { var y = Note(Degree(root) - 24 + (b != 0 && m % 2 != 0 ? 7 : 0), beat * 1.8, .55); Lay(left, y, at + b * beat, 1); Lay(right, y, at + b * beat, 1); }
                for (int b = 1; b <= 3; b += 2) for (int k = 0; k <= 4; k += 2) { var y = Note(Degree(root + k), beat * 1.4, .15); Lay(left, y, at + b * beat + k * .008, .8); Lay(right, y, at + b * beat + k * .008, .55); }
                if (m % 8 != 7) { var line = tunes[(m + (m >> 3)) % 4]; for (int b = 0; b < 8; b++) if (line[b] != _) { var y = Note(Degree(root + line[b]) + 12, beat * 1.5, .26); Lay(left, y, at + b * beat / 2, .55); Lay(right, y, at + b * beat / 2, .85); } }
                for (int b = 0; b < 8; b++) { var y = new float[1300]; double p = 0; for (int i = 0; i < y.Length; i++) { double w = dice.NextDouble() * 2 - 1; y[i] = (float)((w - p) * Math.Exp(-i / (double)HZ * 60) * (b % 2 != 0 ? .035 : .02)); p = w; } Lay(left, y, at + b * beat / 2, 1); Lay(right, y, at + b * beat / 2, 1); }
            }
            Even(.82, left, right);
            var both = new float[n * 2]; for (int i = 0; i < n; i++) { both[2 * i] = left[i]; both[2 * i + 1] = right[i]; }
            return both;
        }
        // Fond d'atelier : ventilation basse, coups de presse lointains, jets d'air. La boucle se referme sur elle-même.
        public static float[] Factory(System.Random dice)
        {
            const int secs = 12, n = secs * HZ; var y = new float[n]; double a = 0, b = 0;
            for (int i = 0; i < n; i++) { a += (dice.NextDouble() * 2 - 1 - a) * .03; b += (a - b) * .12; y[i] = (float)(b * 1.5 * (.75 + .25 * Math.Sin(TAU * 3 * i / n))); }
            const int f = HZ / 2; for (int i = 0; i < f; i++) y[i] = (float)(y[i] * (i / (double)f) + y[n - f + i] * (1 - i / (double)f));
            var o = new float[n - f]; Array.Copy(y, o, o.Length);
            var hit = new float[(int)(HZ * .4)]; for (int i = 0; i < hit.Length; i++) { double t = i / (double)HZ; hit[i] = (float)((Math.Sin(TAU * 420 * t) + .6 * Math.Sin(TAU * 1130 * t) + .3 * Math.Sin(TAU * 2290 * t)) * Math.Exp(-t * 17) * .05 * Math.Min(1, i / 40.0)); }
            foreach (double t in new[] { .6, 2.1, 2.45, 4.8, 6.9, 7.25, 9.4, 10.6 }) Lay(o, hit, t, .5 + dice.NextDouble() * .5);
            var air = new float[HZ / 2]; double p = 0; for (int i = 0; i < air.Length; i++) { double w = dice.NextDouble() * 2 - 1, q = Math.Sin(Math.PI * i / air.Length); air[i] = (float)((w - p) * .02 * q * q); p = w; }
            foreach (double t in new[] { 1.4, 5.6, 8.5 }) Lay(o, air, t, 1);
            return o;
        }

        public void Play(string key)
        {
            if (!awake || asleep || effects == 0 || !bank.TryGetValue(key, out var clip)) return;
            var (gain, rest, most) = Voices[key]; double now = Time.realtimeSinceStartupAsDouble; int live = 0; AudioSource free = null;
            foreach (var s in pool) if (s.isPlaying) { if (s.clip == clip) live++; } else free = s;
            if (last.TryGetValue(key, out double before) && now - before < rest || live >= most) return;
            last[key] = now; Played++;
            if (free == null) pool.Add(free = Source());
            free.clip = clip; free.volume = (float)(gain * effects * .9); free.Play();
        }
    }
}
