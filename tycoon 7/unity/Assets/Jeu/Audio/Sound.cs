// Musique et bruitages fabriqués en direct : aucun fichier audio. Musique à 40 %, effets à 70 % par défaut. Port de js/audio/sound.js.
// Les nœuds Web Audio (oscillateurs, enveloppes, écho, compresseur) sont recalculés ici, échantillon par échantillon.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ClesEnMain
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class Sound : MonoBehaviour
    {
        static double N(double n) => 440 * Math.Pow(2, (n - 69) / 12);
        static readonly int[][] ACCORDS = { new[] { 48, 64, 67, 71 }, new[] { 45, 60, 64, 67 }, new[] { 41, 57, 60, 64 }, new[] { 43, 59, 62, 65 }, new[] { 48, 64, 67, 72 }, new[] { 40, 59, 64, 67 }, new[] { 41, 60, 65, 69 }, new[] { 43, 59, 62, 67 } };
        static readonly int[] AIR = { 76, 0, 79, 0, 81, 79, 0, 76, 74, 0, 76, 0, 72, 0, 0, 0, 72, 74, 76, 0, 79, 0, 84, 0, 83, 0, 79, 0, 76, 0, 74, 0, 81, 0, 79, 76, 0, 79, 0, 74, 0, 76, 0, 72, 0, 0, 69, 72, 74, 0, 74, 76, 77, 0, 76, 0, 74, 0, 71, 0, 67, 0, 0, 0 };
        sealed class Note { public bool musique, triangle; public double f, t, duree, vol, attaque, phase; }

        Reglages g; bool pret; int pas; double suite; readonly Dictionary<string, double> dernier = new Dictionary<string, double>();
        readonly object verrou = new object(); readonly List<Note> notes = new List<Note>(); volatile bool muet; double temps, taux = 48000, gm, ge, cm, ce; double[] echo; int io; Compresseur comp;
        public float niveau; public int jouees;                     // crête et nombre de notes, pour les contrôles

        public void Demarrer(Reglages reglages)
        {
            if (pret) return; g = reglages; Brancher(); pret = true; Regler(); gm = cm; ge = ce; suite = .15; AudioSettings.OnAudioConfigurationChanged += Rebrancher;
        }
        // Un casque branché ou retiré : Unity arrête les sources et vide les clips fabriqués par le code. On refait la sortie et la musique reprend.
        void Rebrancher(bool appareil) { if (pret) { rebranche++; Brancher(); } }
        void OnDestroy() => AudioSettings.OnAudioConfigurationChanged -= Rebrancher;
        public int rebranche, effets;                  // sorties audio refaites, effets demandés, pour les contrôles
        void Brancher()
        {
            lock (verrou) { taux = AudioSettings.outputSampleRate; echo = new double[(int)Math.Round(.33 * taux)]; io = 0; comp = new Compresseur(taux); }
            var s = GetComponent<AudioSource>(); s.playOnAwake = false; s.loop = true; s.spatialBlend = 0; s.clip = AudioClip.Create("silence", (int)taux, 1, (int)taux, false); s.Play();
        }
        public void Regler() { if (!pret) return; cm = g.musique / 100 * .5; ce = g.effets / 100 * .8; }
        public void Pause(bool oui) { if (!pret) return; muet = oui; if (!oui) lock (verrou) suite = Math.Max(suite, temps + .1); }

        static void Ajouter(List<Note> l, bool m, double f, double t, double duree, double vol, bool triangle, double attaque = .008) => l.Add(new Note { musique = m, f = f, t = t, duree = duree, vol = vol, triangle = triangle, attaque = attaque });
        void Update()
        {
            if (!pret || muet) return;
            lock (verrou)
            {
                if (suite < temps - .5) suite = temps + .05; int avant = notes.Count;
                while (suite < temps + .4)
                {
                    if (g.musique > 0)
                    {
                        int k = pas % 128; var m = ACCORDS[(k >> 3) % 8]; double t = suite + (k % 2 != 0 ? .025 : 0); int air = AIR[k % 64], tour = pas / 128 % 3; void No(double n, double d, double v, bool tri, double a = .008) => Ajouter(notes, true, N(n), t, d, v, tri, a);
                        if (k % 8 == 0) { No(m[0], 1.5, .3, true); for (int i = 1; i < 4; i++) No(m[i], 2.3, .045, false, .35); }
                        if (k % 8 == 5) No(m[0] + 7, .6, .16, true);
                        if (k % 4 == 2) for (int i = 1; i < 4; i++) No(m[i] + 12, .22, .035, true);
                        if (air != 0 && tour != 2 && !(tour == 1 && k % 4 == 1)) { No(air, .75, .13, false); No(air + 12, .22, .035, false); }
                    }
                    pas++; suite += .272;
                }
                jouees += notes.Count - avant;
            }
        }
        public void Effet(string nom)
        {
            effets++; if (!pret || g.effets <= 0 || muet) return;
            lock (verrou)
            {
                double t = temps; if (dernier.TryGetValue(nom, out double d) && d > t - .07) return; dernier[nom] = t; jouees++;
                void n(int m, double q, double l, double v, bool tri = false) => Ajouter(notes, false, N(m), t + q, l, v, tri); void Suite(int[] m, double q, double l, double v, bool tri) { for (int i = 0; i < m.Length; i++) n(m[i], i * q, l, v, tri); }
                switch (nom)
                {
                    case "achat": n(72, 0, .16, .22, true); n(76, .05, .16, .2, true); n(84, .1, .3, .22, true); break;
                    case "vente": n(88, 0, .5, .11); n(93, .07, .6, .1); break;
                    case "touche": n(79, 0, .06, .14, true); break;
                    case "ouvre": n(67, 0, .1, .13); n(74, .05, .14, .13); break;
                    case "ferme": n(74, 0, .1, .1); n(67, .05, .12, .1); break;
                    case "refus": n(55, 0, .12, .16, true); n(52, .08, .16, .14, true); break;
                    case "doute": n(76, 0, .1, .16); n(83, .09, .18, .16); break;
                    case "reussi": Suite(new[] { 72, 76, 79, 84, 88 }, .06, .35, .17, true); break;
                    case "rate": n(64, 0, .2, .16, true); n(60, .13, .3, .15, true); break;
                    case "fete": Suite(new[] { 60, 64, 67, 72, 76, 79, 84 }, .075, .55, .17, true); break;
                    case "joyau": Suite(new[] { 84, 91, 96 }, .07, .45, .12, false); break;
                }
            }
        }

        void OnAudioFilterRead(float[] data, int canaux)
        {
            if (!pret || muet) { Array.Clear(data, 0, data.Length); return; }
            int n = data.Length / canaux; float crete = 0;
            lock (verrou)
            {
                double dt = 1 / taux, lm = 1 - Math.Exp(-dt / .1), le = 1 - Math.Exp(-dt / .03);
                for (int k = 0; k < n; k++, temps += dt)
                {
                    double m = 0, e = 0;
                    for (int i = 0; i < notes.Count; i++)
                    {
                        var o = notes[i]; double q = temps - o.t; if (q < 0) continue; if (q > o.duree + .05) { notes[i] = notes[notes.Count - 1]; notes.RemoveAt(notes.Count - 1); i--; continue; }
                        double env = q < o.attaque ? o.vol * q / o.attaque : q < o.duree ? o.vol * Math.Pow(.0006 / o.vol, (q - o.attaque) / (o.duree - o.attaque)) : .0006, p = o.phase, v = o.triangle ? (p < .25 ? 4 * p : p < .75 ? 2 - 4 * p : 4 * p - 4) : Math.Sin(2 * Math.PI * p);
                        o.phase = p + o.f * dt; if (o.phase >= 1) o.phase -= 1; if (o.musique) m += v * env; else e += v * env;
                    }
                    gm += (cm - gm) * lm; ge += (ce - ge) * le; m *= gm; double r = echo[io] * .22; echo[io] = m; if (++io == echo.Length) io = 0;
                    float s = (float)comp.Passer(m + e * ge + r); if (s > crete) crete = s; else if (-s > crete) crete = -s; for (int c = 0; c < canaux; c++) data[k * canaux + c] = s;
                }
            }
            niveau = Math.Max(niveau * .9f, crete);
        }

        // Compresseur des navigateurs, réglages d'usine : seuil -24 dB, coude 30 dB, rapport 12, attaque 3 ms, relâche 250 ms.
        sealed class Compresseur
        {
            const double SEUIL = -24, COUDE = 30, RAPPORT = 12; readonly double k, seuil, coude, yCoude, plein, attaque, sat, A, B, C, D, E; readonly double[] retard; int ir, div; double moyenne = 0, gain = 1, pire = -1, cible, rythme;
            static double Lin(double d) => Math.Pow(10, d / 20); static double Db(double v) => v > 0 ? 20 * Math.Log10(v) : -1000;
            double Courbe(double x, double q) => x < seuil ? x : seuil + (1 - Math.Exp(-q * (x - seuil))) / q;
            double Saturer(double x) => x < coude ? Courbe(x, k) : Lin(yCoude + (Db(x) - SEUIL - COUDE) / RAPPORT);
            double Pente(double x, double q) { if (x < seuil) return 1; double x2 = x * 1.001; return (Db(Courbe(x2, q)) - Db(Courbe(x, q))) / (Db(x2) - Db(x)); }
            public Compresseur(double taux)
            {
                seuil = Lin(SEUIL); coude = Lin(SEUIL + COUDE); double bas = .1, haut = 10000, q = 5; for (int i = 0; i < 15; i++) { if (Pente(coude, q) < 1 / RAPPORT) haut = q; else bas = q; q = Math.Sqrt(bas * haut); }
                k = q; yCoude = Db(Courbe(coude, k)); plein = Math.Pow(1 / Saturer(1), .6); attaque = .003 * taux; sat = .0025 * taux; double r = .25 * taux, y1 = r * .09, y2 = r * .16, y3 = r * .42, y4 = r * .98;
                A = y1; B = -1.5788320352845888 * y1 + 2.3305837032074286 * y2 - .9141194204840429 * y3 + .1623677525612032 * y4; C = .5334142869106424 * y1 - 1.272736789213631 * y2 + .9258856042207512 * y3 - .18656310191776226 * y4;
                D = .08783463138207234 * y1 - .1694162967925622 * y2 + .08588057951595272 * y3 - .00429891410546283 * y4; E = -.042416883008123074 * y1 + .1115693827987602 * y2 - .09764676325265872 * y3 + .028494263462021576 * y4; retard = new double[(int)(.006 * taux)];
            }
            public double Passer(double x)
            {
                if (div == 0)
                {
                    cible = Math.Asin(Math.Min(1, moyenne)) * 2 / Math.PI; double ecart = cible > 0 ? Db(gain / cible) : 1000;
                    if (cible > gain) { pire = -1; double z = .25 * (Math.Min(0, Math.Max(-12, ecart)) + 12); rythme = Lin(5 / (A + z * (B + z * (C + z * (D + z * E))))); }
                    else { if (ecart >= 1000) ecart = 1; if (pire == -1 || pire < ecart) pire = ecart; rythme = 1 - Math.Pow(.25 / Math.Max(.5, pire), 1 / attaque); }
                }
                if (++div == 32) div = 0; double a = Math.Abs(x), att = a <= .0001 ? 1 : Saturer(a) / a, vitesse = att > moyenne ? Lin(Math.Max(2, -Db(att)) / sat) - 1 : 1; moyenne = Math.Min(1, moyenne + (att - moyenne) * vitesse);
                if (rythme < 1) gain += (cible - gain) * rythme; else gain = Math.Min(1, Math.Max(gain, 1e-6) * rythme);
                double y = retard[ir]; retard[ir] = x; if (++ir == retard.Length) ir = 0; return y * plein * Math.Sin(Math.PI / 2 * gain);
            }
        }
    }
}
