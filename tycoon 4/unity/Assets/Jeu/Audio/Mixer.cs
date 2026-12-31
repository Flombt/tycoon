// Table de mixage logicielle : remplace WebAudio, nœud pour nœud (voix, panoramique, pièce, compresseur, musique).
// Le fil du jeu dépose des ordres dans une file ; le fil audio les prend au début de chaque bloc : aucune attente, aucune allocation.
using System;
using System.Threading;

namespace Thock
{
    public sealed class Mixer
    {
        const double TAU = Math.PI * 2;
        public readonly int rate;
        long frames;
        public double Now => (double)Interlocked.Read(ref frames) / rate;

        // ---- ordres du fil du jeu ----
        enum Kind : byte { Shot, Tone, Hush, Fx, Room, Music }
        struct Order { public Kind kind; public float[] data; public double at, a, b, c, d; public bool flag; public int slot; }
        readonly Order[] queue = new Order[1024]; int head, tail;
        void Post(in Order o) { int h = head, n = (h + 1) & 1023; if (n == Volatile.Read(ref tail)) return; queue[h] = o; Volatile.Write(ref head, n); }

        public readonly int[] live = new int[64];                         // voix en cours par son ; -1 : pas de compte
        public void Shot(float[] data, double gain, double speed, double pan, double wet, int slot = -1) { if (slot >= 0) Interlocked.Increment(ref live[slot]); Post(new Order { kind = Kind.Shot, data = data, a = gain, b = speed, c = pan, d = wet, slot = slot }); }
        public void Tone(double at, double hz, double gain, double decay, bool triangle, double cut) => Post(new Order { kind = Kind.Tone, at = at, a = hz, b = gain, c = decay, d = cut, flag = triangle });
        public void Hush(double at, double gain, double decay, double hz, double offset) => Post(new Order { kind = Kind.Hush, at = at, a = hz, b = gain, c = decay, d = offset });
        public void Effects(double target) => Post(new Order { kind = Kind.Fx, a = target });
        public void RoomGain(double target) => Post(new Order { kind = Kind.Room, a = target });
        public void MusicGain(double target) => Post(new Order { kind = Kind.Music, a = target });

        // ---- voix, côté fil audio ----
        struct Voice { public float[] data; public double pos, step; public float l, r, wet; public int slot; }
        struct Note { public long start, peak, end, stop; public double ph, dph, gain, level, up, down; public bool triangle, filter; public double b0, b1, b2, a1, a2, x1, x2, y1, y2; }
        struct Hiss { public long start, end, stop; public int pos; public double level, down, b0, b2, a1, a2, x1, x2, y1, y2; }
        readonly Voice[] voices = new Voice[96]; int voiceCount;
        readonly Note[] notes = new Note[160]; int noteCount;
        readonly Hiss[] hushes = new Hiss[48]; int hushCount;
        readonly float[] noise;
        double fx = 1, fxTarget = 1, room = 0.5, roomTarget = 0.5, music, musicTarget; readonly double k03, k20;
        readonly Convolver conv; readonly Compressor comp;
        const int Q = 128;
        readonly float[] fxL = new float[Q], fxR = new float[Q], wetL = new float[Q], wetR = new float[Q], outL = new float[Q], outR = new float[Q], mus = new float[Q];
        int have = Q;                                                      // reste du dernier bloc de 128 déjà rendu
        public float peak;                                                 // crête du dernier appel, pour les contrôles

        public Mixer(int rate, float[] irL, float[] irR, float[] noise)
        {
            this.rate = rate; this.noise = noise; conv = new Convolver(irL, irR, rate); comp = new Compressor(rate, -14, 18, 4, 0.004, 0.14);
            k03 = 1 - Math.Exp(-1 / (0.03 * rate)); k20 = 1 - Math.Exp(-1 / (0.2 * rate));
        }
        // petite pièce boisée : c'est elle qui donne du corps aux chocs
        public static Mixer Create(int rate, Func<double> random)
        {
            var ir = new float[2][];
            for (int ch = 0; ch < 2; ch++)
            {
                var d = ir[ch] = new float[(int)Math.Floor(0.55 * rate)]; double l = 0;
                for (int i = 0; i < d.Length; i++) { double t = (double)i / rate; l += 0.28 * ((random() * 2 - 1) - l); d[i] = (float)(l * Math.Exp(-t / 0.085) * (t < 0.004 ? 0 : 1)); }
            }
            var hiss = new float[rate]; for (int i = 0; i < rate; i++) hiss[i] = (float)(random() * 2 - 1);
            return new Mixer(rate, ir[0], ir[1], hiss);
        }

        void Take()
        {
            int end = Volatile.Read(ref head);
            while (tail != end)
            {
                ref Order o = ref queue[tail];
                switch (o.kind)
                {
                    case Kind.Shot:
                        if (voiceCount == voices.Length) { if (o.slot >= 0) Interlocked.Decrement(ref live[o.slot]); break; }
                        double l = 1, r = 1;                               // sans panoramique : plein niveau des deux côtés, comme WebAudio
                        if (o.c != 0) { double x = (Math.Max(-0.8, Math.Min(0.8, o.c)) + 1) / 2 * Math.PI / 2; l = Math.Cos(x); r = Math.Sin(x); }
                        voices[voiceCount++] = new Voice { data = o.data, step = o.b * Synth.SR / rate, l = (float)(l * o.a), r = (float)(r * o.a), wet = (float)o.d, slot = o.slot };
                        break;
                    case Kind.Tone:
                        {
                            if (noteCount == notes.Length) break;
                            var n = new Note { start = Frame(o.at), peak = Frame(o.at + 0.012), end = Frame(o.at + o.c), stop = Frame(o.at + o.c + 0.02), dph = o.a / rate, gain = o.b, triangle = o.flag, filter = o.d > 0 };
                            n.up = o.b / Math.Max(1, n.peak - n.start); n.down = Math.Pow(0.0001 / o.b, 1.0 / Math.Max(1, n.end - n.peak));
                            if (n.filter)
                            {   // passe-bas, Q par défaut de WebAudio : 1 dB
                                double w = Math.PI * 2 * o.d / rate, cos = Math.Cos(w), al = Math.Sin(w) / (2 * Math.Pow(10, 1 / 20.0)), a0 = 1 + al;
                                n.b1 = (1 - cos) / a0; n.b0 = n.b2 = n.b1 / 2; n.a1 = -2 * cos / a0; n.a2 = (1 - al) / a0;
                            }
                            notes[noteCount++] = n; break;
                        }
                    case Kind.Hush:
                        {
                            if (hushCount == hushes.Length) break;
                            double w = TAU * o.a / rate, al = Math.Sin(w) / (2 * 0.8), a0 = 1 + al;
                            var h = new Hiss { start = Frame(o.at), end = Frame(o.at + o.c), stop = Frame(o.at + o.c + 0.05), pos = (int)(o.d * rate), level = o.b, b0 = al / a0, b2 = -al / a0, a1 = -2 * Math.Cos(w) / a0, a2 = (1 - al) / a0 };
                            h.down = Math.Pow(0.0001 / o.b, 1.0 / Math.Max(1, h.end - h.start)); hushes[hushCount++] = h; break;
                        }
                    case Kind.Fx: fxTarget = o.a; break;
                    case Kind.Room: roomTarget = o.a; break;
                    case Kind.Music: musicTarget = o.a; break;
                }
                o.data = null; Volatile.Write(ref tail, (tail + 1) & 1023);
            }
        }
        long Frame(double t) => (long)Math.Ceiling(t * rate - 1e-6);

        // Remplit un tampon entrelacé. Appelé par le fil audio.
        public void Render(float[] data, int channels)
        {
            Take();
            int n = data.Length / channels; float top = 0;
            for (int i = 0; i < n; i++)
            {
                if (have == Q) { Block(); have = 0; }
                float l = outL[have], r = outR[have++]; if (l > top) top = l; else if (-l > top) top = -l;
                if (channels == 1) data[i] = (l + r) * 0.5f;
                else { int k = i * channels; data[k] = l; data[k + 1] = r; for (int c = 2; c < channels; c++) data[k + c] = 0; }
            }
            peak = top;
        }

        void Block()
        {
            long t0 = frames;
            Array.Clear(fxL, 0, Q); Array.Clear(fxR, 0, Q); Array.Clear(wetL, 0, Q); Array.Clear(wetR, 0, Q); Array.Clear(mus, 0, Q);
            for (int v = 0; v < voiceCount; v++)
            {
                ref Voice o = ref voices[v]; var d = o.data; int len = d.Length; double pos = o.pos, step = o.step; float gl = o.l, gr = o.r, wet = o.wet; bool done = false;
                for (int i = 0; i < Q; i++)
                {
                    int p = (int)pos; if (p >= len) { done = true; break; }
                    float a = d[p], s = p + 1 < len ? a + (d[p + 1] - a) * (float)(pos - p) : a, l = s * gl, r = s * gr;
                    fxL[i] += l; fxR[i] += r; wetL[i] += l * wet; wetR[i] += r * wet; pos += step;
                }
                o.pos = pos;
                if (done) { if (o.slot >= 0) Interlocked.Decrement(ref live[o.slot]); voices[v--] = voices[--voiceCount]; voices[voiceCount].data = null; }
            }
            for (int v = 0; v < noteCount; v++)
            {
                ref Note o = ref notes[v];
                for (int i = 0; i < Q; i++)
                {
                    long t = t0 + i; if (t < o.start) continue; if (t >= o.stop) break;
                    double level = t < o.peak ? o.up * (t - o.start) : t == o.peak || o.level == 0 ? o.level = o.gain : t < o.end ? o.level *= o.down : 0.0001;
                    double ph = o.ph, x = o.triangle ? (ph < 0.25 ? ph * 4 : ph < 0.75 ? 2 - ph * 4 : ph * 4 - 4) : Math.Sin(ph * TAU);
                    ph += o.dph; if (ph >= 1) ph -= 1; o.ph = ph;
                    if (o.filter) { double y = o.b0 * x + o.b1 * o.x1 + o.b2 * o.x2 - o.a1 * o.y1 - o.a2 * o.y2; o.x2 = o.x1; o.x1 = x; o.y2 = o.y1; o.y1 = y; x = y; }
                    mus[i] += (float)(x * level);
                }
                if (t0 + Q >= o.stop) notes[v--] = notes[--noteCount];
            }
            for (int v = 0; v < hushCount; v++)
            {
                ref Hiss o = ref hushes[v];
                for (int i = 0; i < Q; i++)
                {
                    long t = t0 + i; if (t < o.start) continue; if (t >= o.stop) break;
                    double x = noise[o.pos]; if (++o.pos == noise.Length) o.pos = 0;
                    double y = o.b0 * x + o.b2 * o.x2 - o.a1 * o.y1 - o.a2 * o.y2; o.x2 = o.x1; o.x1 = x; o.y2 = o.y1; o.y1 = y;
                    mus[i] += (float)(y * (t < o.end ? o.level : 0.0001)); o.level *= o.down;
                }
                if (t0 + Q >= o.stop) hushes[v--] = hushes[--hushCount];
            }
            for (int i = 0; i < Q; i++)
            {
                float f = (float)fx, w = (float)room, m = (float)music * mus[i];
                outL[i] = fxL[i] * f + m; outR[i] = fxR[i] * f + m; wetL[i] *= w; wetR[i] *= w;
                fx += (fxTarget - fx) * k03; room += (roomTarget - room) * k03; music += (musicTarget - music) * k20;
            }
            conv.Process(wetL, wetR, outL, outR);
            comp.Process(outL, outR);
            Interlocked.Exchange(ref frames, t0 + Q);
        }
    }

    // Convolution stéréo par blocs : tête en blocs de 128 cachés dans les 4 ms muettes de la pièce, suite en blocs de 512.
    public sealed class Convolver
    {
        sealed class Stage
        {
            readonly int B, N, P; readonly Fft fft; readonly float[][] hlr, hli, hrr, hri, xlr, xli, xrr, xri; int slot;
            readonly float[] re, im, ylr, yli, yrr, yri, inL, inR; public readonly float[] outL, outR;
            // réponse découpée depuis « from » ; la sortie d'un bloc est due « lead » échantillons après son début
            public Stage(int block, float[] l, float[] r, int from, int to, float scale)
            {
                B = block; N = block * 2; P = Math.Max(1, (to - from + block - 1) / block); fft = new Fft(N); int H = B + 1;
                float[][] New() { var a = new float[P][]; for (int i = 0; i < P; i++) a[i] = new float[H]; return a; }
                hlr = New(); hli = New(); hrr = New(); hri = New(); xlr = New(); xli = New(); xrr = New(); xri = New();
                re = new float[N]; im = new float[N]; ylr = new float[H]; yli = new float[H]; yrr = new float[H]; yri = new float[H]; inL = new float[N]; inR = new float[N]; outL = new float[B]; outR = new float[B];
                for (int p = 0; p < P; p++)
                {
                    Array.Clear(re, 0, N); Array.Clear(im, 0, N);
                    for (int i = 0; i < B; i++) { int k = from + p * B + i; if (k < to && k < l.Length) { re[i] = l[k] * scale; im[i] = r[k] * scale; } }
                    fft.Run(re, im); Split(hlr[p], hli[p], hrr[p], hri[p]);
                }
            }
            // deux signaux réels dans une seule transformée complexe
            void Split(float[] lr, float[] li, float[] rr, float[] ri)
            {
                for (int k = 0; k <= B; k++) { int j = (N - k) & (N - 1); float a = re[k], b = im[k], c = re[j], d = im[j]; lr[k] = (a + c) * 0.5f; li[k] = (b - d) * 0.5f; rr[k] = (b + d) * 0.5f; ri[k] = (c - a) * 0.5f; }
            }
            public void Feed(float[] l, float[] r)
            {
                Array.Copy(inL, B, inL, 0, B); Array.Copy(inR, B, inR, 0, B); Array.Copy(l, 0, inL, B, B); Array.Copy(r, 0, inR, B, B);
                Array.Copy(inL, re, N); Array.Copy(inR, im, N); fft.Run(re, im); slot = (slot + P - 1) % P; Split(xlr[slot], xli[slot], xrr[slot], xri[slot]);
                Array.Clear(ylr, 0, B + 1); Array.Clear(yli, 0, B + 1); Array.Clear(yrr, 0, B + 1); Array.Clear(yri, 0, B + 1);
                for (int p = 0; p < P; p++)
                {
                    int s = (slot + p) % P; Mul(xlr[s], xli[s], hlr[p], hli[p], ylr, yli); Mul(xrr[s], xri[s], hrr[p], hri[p], yrr, yri);
                }
                for (int k = 0; k <= B; k++) { re[k] = ylr[k] - yri[k]; im[k] = -(yli[k] + yrr[k]); if (k > 0 && k < B) { re[N - k] = ylr[k] + yri[k]; im[N - k] = -(yrr[k] - yli[k]); } }
                fft.Run(re, im); float g = 1f / N;                         // transformée inverse par conjugaison
                for (int i = 0; i < B; i++) { outL[i] = re[B + i] * g; outR[i] = -im[B + i] * g; }
            }
            static void Mul(float[] ar, float[] ai, float[] br, float[] bi, float[] yr, float[] yi) { for (int k = 0; k < yr.Length; k++) { float a = ar[k], b = ai[k], c = br[k], d = bi[k]; yr[k] += a * c - b * d; yi[k] += a * d + b * c; } }
        }
        readonly Stage near, far; readonly float[] bufL = new float[512], bufR = new float[512], hL = new float[128], hR = new float[128]; int fill;
        public Convolver(float[] l, float[] r, int rate)
        {   // mise à niveau du ConvolverNode (normalize = true)
            double power = 0; for (int i = 0; i < l.Length; i++) power += (double)l[i] * l[i] + (double)r[i] * r[i];
            float scale = (float)(1 / Math.Max(Math.Sqrt(power / (2.0 * l.Length)), 0.000125) * 0.00125 * 44100 / rate);
            near = new Stage(128, l, r, 128, 512, scale); far = new Stage(512, l, r, 512, l.Length, scale);
        }
        // ajoute la pièce à la sortie ; un bloc fait 128 échantillons
        public void Process(float[] l, float[] r, float[] outL, float[] outR)
        {
            for (int i = 0; i < 128; i++) { outL[i] += near.outL[i] + far.outL[fill + i]; outR[i] += near.outR[i] + far.outR[fill + i]; }
            near.Feed(l, r); Array.Copy(l, 0, bufL, fill, 128); Array.Copy(r, 0, bufR, fill, 128); fill += 128;
            if (fill == 512) { fill = 0; far.Feed(bufL, bufR); }
        }
    }

    public sealed class Fft
    {
        readonly int n; readonly float[] cos, sin; readonly int[] rev;
        public Fft(int n)
        {
            this.n = n; cos = new float[n / 2]; sin = new float[n / 2]; rev = new int[n]; int bits = 0; while (1 << bits < n) bits++;
            for (int i = 0; i < n / 2; i++) { cos[i] = (float)Math.Cos(2 * Math.PI * i / n); sin[i] = (float)-Math.Sin(2 * Math.PI * i / n); }
            for (int i = 0; i < n; i++) { int r = 0; for (int b = 0; b < bits; b++) if ((i >> b & 1) != 0) r |= 1 << (bits - 1 - b); rev[i] = r; }
        }
        public void Run(float[] re, float[] im)
        {
            for (int i = 0; i < n; i++) { int j = rev[i]; if (j > i) { float t = re[i]; re[i] = re[j]; re[j] = t; t = im[i]; im[i] = im[j]; im[j] = t; } }
            for (int half = 1, step = n / 2; half < n; half <<= 1, step >>= 1)
                for (int k = 0, w = 0; k < half; k++, w += step)
                {
                    float c = cos[w], s = sin[w];
                    for (int a = k; a < n; a += half << 1) { int b = a + half; float x = re[b] * c - im[b] * s, y = re[b] * s + im[b] * c; re[b] = re[a] - x; im[b] = im[a] - y; re[a] += x; im[a] += y; }
                }
        }
    }

    // Compresseur calqué sur celui des navigateurs (DynamicsCompressorNode de Chromium), anticipation de 6 ms comprise.
    public sealed class Compressor
    {
        readonly double thrDb, thr, slope, k, kneeDb, knee, yKneeDb, makeup, attackFrames, satFrames, kA, kB, kC, kD, kE;
        readonly float[] dl, dr; int w; double detector, gain = 1, maxDiff = -1;
        static double Db(double x) => x > 0 ? 20 * Math.Log10(x) : -1000;
        static double Lin(double db) => Math.Pow(10, 0.05 * db);
        public Compressor(int rate, double threshold, double kneeWidth, double ratio, double attack, double release)
        {
            thrDb = threshold; thr = Lin(threshold); slope = 1 / ratio; kneeDb = threshold + kneeWidth; knee = Lin(kneeDb);
            double min = 0.1, max = 10000, q = 5;
            for (int i = 0; i < 15; i++)
            {
                double x2 = knee * 1.001, s = knee < thr ? 1 : (Db(Curve(x2, q)) - Db(Curve(knee, q))) / (Db(x2) - Db(knee));
                if (s < slope) max = q; else min = q; q = Math.Sqrt(min * max);
            }
            k = q; yKneeDb = Db(Curve(knee, k)); makeup = Math.Pow(1 / Saturate(1), 0.6);
            attackFrames = Math.Max(0.001, attack) * rate; satFrames = 0.0025 * rate; double rf = release * rate, y1 = rf * 0.09, y2 = rf * 0.16, y3 = rf * 0.42, y4 = rf * 0.98;
            kA = 0.9999999999999998 * y1 + 1.8432219684323923e-16 * y2 - 1.9373394351676423e-16 * y3 + 8.824516011816245e-18 * y4;
            kB = -1.5788320352845888 * y1 + 2.3305837032074286 * y2 - 0.9141194204840429 * y3 + 0.1623677525612032 * y4;
            kC = 0.5334142869106424 * y1 - 1.272736789213631 * y2 + 0.9258856042207512 * y3 - 0.18656310191776226 * y4;
            kD = 0.08783463138207234 * y1 - 0.1694162967925622 * y2 + 0.08588057951595272 * y3 - 0.00429891410546283 * y4;
            kE = -0.042416883008123074 * y1 + 0.1115693827987602 * y2 - 0.09764676325265872 * y3 + 0.028494263462021576 * y4;
            int delay = (int)(0.006 * rate); dl = new float[delay]; dr = new float[delay];
        }
        double Curve(double x, double q) => x < thr ? x : thr + (1 - Math.Exp(-q * (x - thr))) / q;
        double Saturate(double x) => x < knee ? Curve(x, k) : Lin(yKneeDb + slope * (Db(x) - kneeDb));
        public void Process(float[] l, float[] r)
        {
            for (int at = 0; at < l.Length; at += 32)
            {
                double want = Math.Asin(detector) / (0.5 * Math.PI), env; bool releasing = want > gain; double diff = want > 0 ? Db(gain / want) : double.PositiveInfinity;
                if (releasing)
                {
                    maxDiff = -1; if (double.IsNaN(diff) || double.IsInfinity(diff)) diff = -1;
                    double x = 0.25 * (Math.Min(0, Math.Max(-12, diff)) + 12), x2 = x * x;
                    env = Lin(5 / (kA + kB * x + kC * x2 + kD * x2 * x + kE * x2 * x2));
                }
                else
                {
                    if (double.IsNaN(diff) || double.IsInfinity(diff)) diff = 1;
                    if (maxDiff == -1 || maxDiff < diff) maxDiff = diff;
                    env = 1 - Math.Pow(0.25 / Math.Max(0.5, maxDiff), 1 / attackFrames);
                }
                for (int i = at; i < at + 32; i++)
                {
                    float a = l[i], b = r[i], ol = dl[w], or = dr[w]; dl[w] = a; dr[w] = b; if (++w == dl.Length) w = 0;
                    double x = Math.Max(Math.Abs(a), Math.Abs(b));
                    if (x < thr) { if (detector < 1) detector = Math.Min(1, detector + (1 - detector) * quiet); }       // sous le seuil : pas d'atténuation, calcul court
                    else { double att = Saturate(x) / x, rel = att > detector ? Lin(Math.Max(2, -Db(att)) / satFrames) - 1 : 1; detector = Math.Min(1, detector + (att - detector) * rel); }
                    if (env < 1) gain += (want - gain) * env; else gain = Math.Min(1, gain * env);
                    float g = (float)(makeup * Math.Sin(0.5 * Math.PI * gain)); l[i] = ol * g; r[i] = or * g;
                }
            }
        }
        double quiet => quietRate != 0 ? quietRate : quietRate = Lin(2 / satFrames) - 1;
        double quietRate;
    }
}
