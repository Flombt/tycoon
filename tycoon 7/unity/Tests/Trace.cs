// Écrit l'état complet de la ville à plusieurs moments. Le même passage dans le jeu web doit donner les mêmes nombres.
using System;

namespace ClesEnMain.Tests
{
    static class Trace
    {
        public static int Ecrire()
        {
            var s = new Session(); Console.WriteLine(s.e.Texte());
            void Jouer(int sec) { for (int i = 0; i < sec * Session.HZ; i++) s.Pas(); }
            Jouer(300); Console.WriteLine(s.e.Texte());
            s.e.pieces = 1e15; Rules.ToutAcheter(s); Console.WriteLine(s.e.Texte());
            s.Television(true); s.Inviter(); Jouer(97); Console.WriteLine(s.e.Texte());
            Jouer(1800); Console.WriteLine(s.e.Texte());
            s.NouvelleVille(); Jouer(600); Console.WriteLine(s.e.Texte());
            s = Session.Complete(null); Jouer(60); Console.WriteLine(s.e.Texte());
            return 0;
        }
    }
}
