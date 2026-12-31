// Lecture des sons : voix limitées et repos minimal, sons de touches du kit, musique générative (portage de js/audio/sound.js).
using System;
using System.Collections.Generic;
using System.Threading;

namespace Thock
{
    public sealed class Sound
    {
        static readonly int[] PENTA = { 0, 2, 4, 7, 9 };                   // tout ce qui monte en jeu monte dans cette gamme
        static int Degree(int n) => PENTA[((n % 5) + 5) % 5] + 12 * (int)Math.Floor(n / 5.0);

        sealed class KeySet { public float[][] down, up, wideDown, wideUp; }
        readonly Prefs prefs; readonly Random random = new Random(); public readonly Mixer mixer; readonly double[] last = new double[Synth.SOUNDS.Length];
        int lastKey = -1, coin; bool started; double nextBeat; int beat;
        public int played;                                                  // compteur pour les contrôles

        public Sound(Prefs prefs, int rate) { this.prefs = prefs; mixer = Mixer.Create(rate, random.NextDouble); for (int i = 0; i < last.Length; i++) last[i] = -9; }

        // ---- sons calculés à côté ----
        // Un seul fil calcule et écrit, le fil du jeu ne fait que lire : aucun verrou, donc aucune image qui attend un son.
        // Les sons sont faits à 44 100 Hz et le mixeur les adapte : ils restent bons quand la sortie change de fréquence.
        static readonly float[][] bank = new float[Synth.SOUNDS.Length][]; static readonly KeySet[] kits = new KeySet[Site.KITS.Length];
        static readonly string[] FIRST = { "clic", "lettre", "achat" };
        static int filling, complete, wantKit, urgent = -1, seeds = Environment.TickCount; static volatile bool stop;
        public static Action<string> Slow;                                  // pour les essais : ralentit exprès le calcul d'un son
        public void Warm()
        {
            stop = false; if (Volatile.Read(ref complete) != 0 || Interlocked.CompareExchange(ref filling, 1, 0) != 0) return;
            new Thread(() => { try { while (Next()) { } } finally { Volatile.Write(ref filling, 0); } }) { IsBackground = true, Name = "THOCK sons", Priority = ThreadPriority.BelowNormal }.Start();
        }
        public static void Stop() { stop = true; }
        // Un son par appel : celui que le jeu réclame, le kit choisi, les premiers sons utiles, la banque, puis les autres kits.
        static bool Next()
        {
            if (stop) return false; int u = Volatile.Read(ref urgent), k = Volatile.Read(ref wantKit); if (u >= 0 && bank[u] == null) return Clip(u); if (kits[k] == null) return Kit(k);
            foreach (string name in FIRST) if (bank[Synth.INDEX[name]] == null) return Clip(Synth.INDEX[name]);
            for (int i = 0; i < bank.Length; i++) if (bank[i] == null) return Clip(i);
            for (int i = 0; i < kits.Length; i++) if (kits[i] == null) return Kit(i);
            Volatile.Write(ref complete, 1); return false;
        }
        static bool Clip(int i) { Slow?.Invoke(Synth.SOUNDS[i].name); Volatile.Write(ref bank[i], Synth.SOUNDS[i].make(new Synth(Dice()))); return true; }
        static bool Kit(int i)
        {
            bool cut = false; Slow?.Invoke("kit " + i); var y = new Synth(Dice()); var son = Site.KITS[i].son;
            float[][] Make(double size, bool up, int n) { var a = new float[n][]; for (int j = 0; j < n && !(cut |= stop); j++) a[j] = y.KeySound(son, size, up); return a; }
            var k = new KeySet { down = Make(1, false, 7), up = Make(1, true, 4), wideDown = Make(1.7, false, 3), wideUp = Make(1.7, true, 2) };
            if (cut) return false; Volatile.Write(ref kits[i], k); return true;
        }
        static Func<double> Dice() => new Random(Interlocked.Increment(ref seeds)).NextDouble;

        // Un son demandé avant d'être prêt est joué dès qu'il l'est ; après un quart de seconde il tomberait à côté du geste, on l'oublie.
        readonly List<(int id, double until, Action run)> late = new List<(int, double, Action)>();
        void Later(int id, Action run) { foreach (var l in late) if (l.id == id) return; late.Add((id, mixer.Now + 0.25, run)); }
        void LaterPlay(int i, string name, double? semi, double gain, double pan) { Volatile.Write(ref urgent, i); Later(i, () => Play(name, semi, gain, pan)); }
        void LaterKey(bool up, bool wide, double pan) => Later(up ? -2 : -1, () => Key(up, wide, pan));   // à part : seul un son en retard coûte de la mémoire
        void CatchUp()
        {
            for (int i = 0; i < late.Count; i++)
            {
                var l = late[i]; bool ready = l.id < 0 ? Volatile.Read(ref kits[wantKit]) != null : Volatile.Read(ref bank[l.id]) != null; if (!ready && mixer.Now <= l.until) continue;
                late.RemoveAt(i--); if (ready) l.run();
            }
        }

        // premier geste : la musique peut partir
        public void Start() { if (started) return; started = true; nextBeat = mixer.Now + 0.3; beat = 0; }
        public void SetKit(string id) { Volatile.Write(ref wantKit, Math.Max(0, Array.FindIndex(Site.KITS, k => k.id == id))); }
        public void Volumes()
        {
            mixer.Effects(prefs.effects / 100 * 1.25); mixer.RoomGain(prefs.effects / 100 * 0.5); mixer.MusicGain(prefs.music / 100 * 0.5);
        }
        public void Play(string name, double? semi = null, double gain = 1, double pan = 0)
        {
            if (!started || prefs.effects == 0) return;
            int i = Synth.INDEX[name]; var s = Synth.SOUNDS[i]; double now = mixer.Now;
            if (now - last[i] < s.rest || Volatile.Read(ref mixer.live[i]) >= s.voices) return;
            var data = Volatile.Read(ref bank[i]); if (data == null) { LaterPlay(i, name, semi, gain, pan); return; }
            last[i] = now; played++;
            double rate = semi.HasValue ? Math.Pow(2, semi.Value / 12) : 0.965 + random.NextDouble() * 0.07;       // jamais deux fois exactement pareil
            mixer.Shot(data, s.volume * gain * (0.9 + random.NextDouble() * 0.1), rate, pan, 0.35, i);
        }
        public void Key(bool up, bool wide, double pan)
        {
            if (!started || prefs.effects == 0) return;
            var keys = Volatile.Read(ref kits[wantKit]); if (keys == null) { LaterKey(up, wide, pan); return; }
            var list = wide ? up ? keys.wideUp : keys.wideDown : up ? keys.up : keys.down;
            int k = random.Next(list.Length); if (k == lastKey) k = (k + 1) % list.Length; lastKey = k; played++;
            mixer.Shot(list[k], 1, 0.97 + random.NextDouble() * 0.06, pan * 0.55, 0.4);
        }
        // une marche de gamme par lettre juste : le mot devient une phrase musicale
        public void Letter(int n, int combo) => Play("lettre", Degree(n + Math.Min(4, combo / 40)), 0.9);
        static readonly int[] COINS = { 0, 2, 4, 7, 4, 7, 9, 12 };
        public void Sale(double gain, double pan) { coin = (coin + 1) % 8; Play("vente", COINS[coin] - 5, gain, pan); }
        public void Buy(int streak) => Play("achat", Degree(Math.Min(streak, 14)) - 2);

        // ---- musique : quatre accords doux, basse, balai et quelques notes au hasard de la gamme ----
        public void Pump(bool frenzy)
        {
            if (!started) return; CatchUp();
            double now = mixer.Now; if (nextBeat < now - 0.5) nextBeat = now + 0.05;
            while (nextBeat < now + 0.25) { if (prefs.music > 0) Bar(nextBeat, beat, frenzy); nextBeat += 60.0 / 84 / 2; beat++; }
        }
        void Tone(double at, double midi, double gain, double decay, bool triangle = false, double cut = 0) => mixer.Tone(at, Synth.Midi(midi), gain, decay, triangle, cut);
        void Hush(double at, double gain, double decay, double hz) => mixer.Hush(at, gain, decay, hz, random.NextDouble() * 0.5);
        static readonly int[][] CHORDS = { new[] { 41, 57, 60, 64, 67 }, new[] { 40, 55, 59, 62, 67 }, new[] { 38, 57, 60, 65, 69 }, new[] { 36, 55, 59, 64, 67 } };
        void Bar(double at, int n, bool frenzy)
        {
            var ch = CHORDS[n / 8 % 4]; int k = n % 8;
            if (k == 0) for (int i = 0; i < 4; i++) { Tone(at + i * 0.018, ch[i + 1], 0.10, 2.9); Tone(at + i * 0.018, ch[i + 1] + 12, 0.022, 1.4, true, 1800); }
            if (k == 5) for (int i = 2; i < 5; i++) Tone(at, ch[i], 0.05, 1.1);
            if (k == 0 || k == 3) Tone(at, ch[0], 0.24, k > 0 ? 0.5 : 0.95);
            if (k == 0 || k == 4) Tone(at, 31, 0.32, 0.16);
            if (k == 2 || k == 6) Hush(at, 0.09, 0.12, 1900);
            double late = at + (k % 2 > 0 ? 0.03 : 0);
            Hush(late, k % 2 > 0 ? 0.035 : 0.022, 0.05, 7500);
            if (random.NextDouble() < (frenzy ? 0.95 : 0.3)) Tone(late, 72 + Degree(random.Next(8)), frenzy ? 0.07 : 0.05, 0.8);
            if (frenzy) Tone(at + 60.0 / 84 / 4, 84 + Degree(random.Next(6)), 0.05, 0.35, true, 4000);
        }
    }
}
