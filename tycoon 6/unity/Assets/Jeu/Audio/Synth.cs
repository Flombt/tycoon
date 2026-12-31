// Ce que WebAudio offrait à js/audio/sound.js, en C# pur : lames, souffles, deux volumes et le compresseur du navigateur.
// Sans UnityEngine : Tests/Sound.cs écrit le résultat pour le comparer à un rendu du web.
using System;
using System.Collections.Generic;

namespace Trone
{
    public sealed class Synth
    {
        sealed class Voix { public bool bruit, musique; public double t0, f, f1, v, d, q; public double x1, x2, y1, y2; }
        public readonly double taux; readonly float[] bruit;
        readonly object verrou = new object(); readonly List<Voix> voix = new List<Voix>(64);
        double gm = 1, ge = 1, cm = 1, ce = 1, lisse; long n; bool marche = true;
        readonly Compresseur compresseur; float[] tampon = new float[0];

        public Synth(double taux) { this.taux = taux; lisse = 1 - Math.Exp(-1 / (0.05 * taux)); bruit = new float[(int)taux]; double s = 1; for (int i = 0; i < bruit.Length; i++) { s = s * 16807 % 2147483647; bruit[i] = (float)(s / 1073741823 - 1); } compresseur = new Compresseur(taux); }
        public double Maintenant { get { lock (verrou) return n / taux; } }
        public bool Marche { get => marche; set { lock (verrou) marche = value; } }
        public void Volumes(double musique, double effets) { lock (verrou) { cm = musique; ce = effets; } }
        public void Lame(double f, double t, double v, double d, bool musique) { lock (verrou) voix.Add(new Voix { f = f, t0 = t, v = v, d = d, musique = musique }); }
        public void Souffle(double t, double d, double f0, double f1, double v, double q = 1) { lock (verrou) voix.Add(new Voix { bruit = true, t0 = t, d = d, f = f0, f1 = f1, v = v, q = q }); }

        public void Remplir(float[] sortie, int canaux)
        {
            int m = sortie.Length / canaux; if (tampon.Length < m) tampon = new float[m]; Array.Clear(tampon, 0, m);
            lock (verrou)
            {
                if (!marche) { Array.Clear(sortie, 0, sortie.Length); return; }
                for (int k = voix.Count - 1; k >= 0; k--) { var v = voix[k]; if ((n - v.t0 * taux) / taux > v.d) voix.RemoveAt(k); }
                for (int i = 0; i < m; i++, n++)
                {
                    double t = n / taux, sm = 0, se = 0; gm += (cm - gm) * lisse; ge += (ce - ge) * lisse;
                    for (int k = 0; k < voix.Count; k++)
                    {
                        var v = voix[k]; double u = t - v.t0; if (u < 0 || u >= v.d) continue;
                        if (!v.bruit)
                        {
                            double g = u < 0.004 ? v.v * u / 0.004 : v.v * Math.Pow(0.0004 / v.v, (u - 0.004) / (v.d - 0.004)), w = 2 * Math.PI * v.f * u, o = (Math.Sin(w) + 0.16 * Math.Sin(3.93 * w)) * g; if (v.musique) sm += o; else se += o;
                        }
                        else
                        {
                            double x = bruit[(int)Math.Round(u * taux) % bruit.Length], w0 = 2 * Math.PI * v.f * Math.Pow(v.f1 / v.f, u / v.d) / taux, a = Math.Sin(w0) / (2 * v.q), a0 = 1 + a, y = (a * x - a * v.x2 + 2 * Math.Cos(w0) * v.y1 - (1 - a) * v.y2) / a0;
                            v.x2 = v.x1; v.x1 = x; v.y2 = v.y1; v.y1 = y; double p = v.d * 0.18; se += y * (u < p ? v.v * u / p : v.v * Math.Pow(0.0005 / v.v, (u - p) / (v.d - p)));
                        }
                    }
                    tampon[i] = (float)(sm * gm + se * ge);
                }
            }
            compresseur.Traiter(tampon, m);
            for (int i = 0; i < m; i++) for (int c = 0; c < canaux; c++) sortie[i * canaux + c] = tampon[i];
        }

        // DynamicsCompressorNode avec ses réglages d'origine : seuil -24 dB, genou 30 dB, rapport 12, attaque 3 ms, relâche 250 ms.
        sealed class Compresseur
        {
            const double SEUIL = -24, GENOU = 30, PENTE = 1 / 12.0; readonly double lin = L(SEUIL), k, genou, yGenou, appoint, attaque, sat, kA, kB, kC, kD, kE;
            readonly float[] retard = new float[1024]; int lire, ecrire; double moyenne, gain = 1, maxAttaque = -1; int reste; double cible, vitesse;
            static double L(double db) => Math.Pow(10, 0.05 * db); static double Db(double x) => x > 0 ? 20 * Math.Log10(x) : -1000;
            public Compresseur(double taux)
            {
                double x = L(SEUIL + GENOU), bas = 0.1, haut = 10000; k = 5; for (int i = 0; i < 15; i++) { double x2 = x * 1.001, p = x < lin ? 1 : (Db(Courbe(x2, k)) - Db(Courbe(x, k))) / (Db(x2) - Db(x)); if (p < PENTE) haut = k; else bas = k; k = Math.Sqrt(bas * haut); }
                genou = L(SEUIL + GENOU); yGenou = Db(Courbe(genou, k)); appoint = Math.Pow(1 / Saturer(1), 0.6); attaque = Math.Max(0.001, 0.003) * taux; sat = 0.0025 * taux; double r = 0.25 * taux, y1 = r * 0.09, y2 = r * 0.16, y3 = r * 0.42, y4 = r * 0.98;
                kA = 0.9999999999999998 * y1 + 1.8432219684323923e-16 * y2 - 1.9373394351676423e-16 * y3 + 8.824516011816245e-18 * y4; kB = -1.5788320352845888 * y1 + 2.3305837032074286 * y2 - 0.9141194204840429 * y3 + 0.1623677525612032 * y4;
                kC = 0.5334142869106424 * y1 - 1.272736789213631 * y2 + 0.9258856042207512 * y3 - 0.18656310191776226 * y4; kD = 0.08783463138207234 * y1 - 0.1694162967925622 * y2 + 0.08588057951595272 * y3 - 0.00429891410546283 * y4; kE = -0.042416883008123074 * y1 + 0.1115693827987602 * y2 - 0.09764676325265872 * y3 + 0.028494263462021576 * y4;
                ecrire = (int)(0.006 * taux);
            }
            double Courbe(double x, double q) => x < lin ? x : lin + (1 - Math.Exp(-q * (x - lin))) / q;
            double Saturer(double x) => x < genou ? Courbe(x, k) : L(yGenou + PENTE * (Db(x) - (SEUIL + GENOU)));
            public void Traiter(float[] s, int m)
            {
                for (int i = 0; i < m; i++)
                {
                    if (reste-- <= 0)      // tous les 32 échantillons
                    {
                        reste = 31; if (double.IsNaN(moyenne) || double.IsInfinity(moyenne)) moyenne = 1; cible = Math.Asin(moyenne) / (Math.PI / 2); double ecart = cible > 0 ? Db(gain / cible) : double.PositiveInfinity;
                        if (cible > gain) { maxAttaque = -1; if (double.IsInfinity(ecart) || double.IsNaN(ecart)) ecart = -1; double x = 0.25 * (Math.Max(-12, Math.Min(0, ecart)) + 12), x2 = x * x; vitesse = L(5 / (kA + kB * x + kC * x2 + kD * x2 * x + kE * x2 * x2)); }
                        else { if (double.IsInfinity(ecart) || double.IsNaN(ecart)) ecart = 1; if (maxAttaque == -1 || maxAttaque < ecart) maxAttaque = ecart; vitesse = 1 - Math.Pow(0.25 / Math.Max(0.5, maxAttaque), 1 / attaque); }
                    }
                    double e = Math.Abs(s[i]), a = e <= 0.0001 ? 1 : Saturer(e) / e, db = Math.Max(2, -Db(a)), relache = L(db / sat) - 1; moyenne = Math.Min(1, moyenne + (a - moyenne) * (a > moyenne ? relache : 1));
                    if (vitesse < 1) gain += (cible - gain) * vitesse; else gain = Math.Min(1, gain * vitesse);
                    retard[ecrire] = s[i]; s[i] = (float)(retard[lire] * appoint * Math.Sin(Math.PI / 2 * gain)); ecrire = (ecrire + 1) & 1023; lire = (lire + 1) & 1023;
                }
            }
        }
    }

    // La partition : musique de marimba et effets de js/audio/sound.js.
    public sealed class Partition
    {
        static readonly int[] SUITE = { 0, 4, 5, 3, 0, 4, 3, 4 }, GAMME = { 0, 2, 4, 5, 7, 9, 11 }; const double TEMPO = 60 / 104.0 / 2; const int RIEN = -99;
        static readonly int[][] MOTIFS = { new[] { 0, 2, 4, 2, 5, 4, 2, RIEN }, new[] { 4, RIEN, 2, 4, 7, RIEN, 5, 4 }, new[] { 0, 2, 4, 7, 5, RIEN, 4, 2 }, new[] { 2, RIEN, 4, 5, 4, 2, 1, RIEN } };
        static double Note(int d) => 261.63 * Math.Pow(2, (GAMME[(d % 7 + 7) % 7] + 12 * (int)Math.Floor(d / 7.0)) / 12.0);
        readonly Synth c; public double suite; int pas; double vente;
        public Partition(Synth c) { this.c = c; suite = c.Maintenant + 0.1; }
        public void Attendre() => suite = Math.Max(suite, c.Maintenant + 0.1);
        public void Composer()
        {
            while (suite < c.Maintenant + 0.5)
            {
                int p = pas++, mesure = p / 8, k = p % 8, acc = SUITE[mesure % 8], phrase = mesure / 8 % 3, m = MOTIFS[(mesure + phrase) % 4][k]; double t = suite;
                if (k == 0 || k == 4) c.Lame(Note(acc - 14 + (k != 0 ? 4 : 0)), t, 0.34, 0.5, true);
                if (k % 2 != 0) foreach (int q in new[] { 0, 2, 4 }) c.Lame(Note(acc + q - 7), t, 0.055, 0.24, true);
                if (m != RIEN && !(phrase == 1 && mesure % 2 != 0)) c.Lame(Note(acc + m), t, 0.2, 0.42, true);
                if (phrase == 2 && k % 4 == 2) c.Lame(Note(acc + 9), t, 0.07, 0.35, true);
                suite += TEMPO * (k % 2 != 0 ? 0.94 : 1.06);
            }
        }
        public void Jouer(string quoi)
        {
            double t = c.Maintenant + 0.005; void N(int d, double q, double v = 0.3, double l = 0.3) => c.Lame(Note(d), t + q, v, l, false); void Suite(int[] l, double q0, double pas, double v, double d) { for (int k = 0; k < l.Length; k++) N(l[k], q0 + k * pas, v, d); }
            switch (quoi)
            {
                case "clic": N(7, 0, 0.14, 0.09); break; case "refus": N(0, 0, 0.2, 0.14); N(-2, 0.09, 0.2, 0.2); break; case "achat": N(4, 0); N(7, 0.07); N(11, 0.14, 0.26, 0.4); break;
                case "ouverture": c.Souffle(t, 1.5, 1500, 260, 0.42, 0.8); Suite(new[] { 4, 6, 8, 11, 13 }, 0.1, 0.08, 0.24, 0.5); break; case "objectif": Suite(new[] { 4, 6, 8, 11, 13 }, 0, 0.09, 0.25, 0.55); break;
                case "chasse": c.Souffle(t, 0.9, 900, 1700, 0.22); c.Souffle(t + 0.55, 1.1, 1500, 180, 0.3, 2.2); break;
                case "vente": if (t - vente < 0.16) return; vente = t; N(11 + pas % 3, 0, 0.07, 0.16); break;
            }
        }
    }
}
