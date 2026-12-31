// Le son est calculé : ce rendu de 24 secondes (musique, puis chaque effet) est comparé à celui de WebAudio.
using System;
using System.IO;

namespace Trone.Tests
{
    public static class SoundTest
    {
        public static readonly string[] Effets = { "clic", "refus", "achat", "ouverture", "objectif", "chasse", "vente" };
        public static void Ecrire(string fichier)
        {
            const int TAUX = 48000; var s = new Synth(TAUX); var p = new Partition(s); s.Volumes(0.4 * 0.5, 0.7 * 0.8); var bloc = new float[128];
            using var w = new BinaryWriter(File.Create(fichier)); int prochain = 0, effet = 0;
            for (int i = 0; i < 24 * TAUX / 128; i++)
            {
                if (i * 128 >= prochain) { p.Composer(); prochain += TAUX / 5; }      // toutes les 0,2 s
                if (effet < Effets.Length && i * 128 >= (3 + effet * 3) * TAUX) p.Jouer(Effets[effet++]);
                s.Remplir(bloc, 1); foreach (float x in bloc) w.Write(x);
            }
        }
    }
}
