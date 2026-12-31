// Contrôles sans Unity :
//   dotnet run --project Tests -- rules     règles du jeu (par défaut)
//   dotnet run --project Tests -- economy   parties complètes, sept façons de jouer
//   dotnet run --project Tests -- prices    barème recalculé, écrit sur la sortie
//   dotnet run --project Tests -- states    états bruts d'une partie, à comparer avec le jeu web
//   dotnet run --project Tests -- shapes <dossier>    sommets de tous les modèles 3D, à comparer aussi
//   dotnet run --project Tests -- sound <fichier>     24 secondes de son, à comparer aussi
using System;

namespace Trone.Tests
{
    static class Program
    {
        static int Main(string[] args)
        {
            switch (args.Length > 0 ? args[0] : "rules")
            {
                case "rules": return Rules.Eprouver() ? 0 : 1;
                case "economy": return Economy.Jouer() ? 0 : 1;
                case "prices": return Economy.Prix() ? 0 : 1;
                case "states": Economy.Etats(); return 0;
                case "shapes": Shapes.Ecrire(args.Length > 1 ? args[1] : "shapes"); return 0;
                case "sound": SoundTest.Ecrire(args.Length > 1 ? args[1] : "sound.f32"); return 0;
                default: Console.WriteLine("usage : dotnet run --project Tests -- rules | economy | prices | states | shapes | sound"); return 2;
            }
        }
    }
}
