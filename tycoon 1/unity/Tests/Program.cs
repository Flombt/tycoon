// Contrôles sans Unity, sur les mêmes fichiers que le jeu.
//   dotnet run --project Tests -- rules [groupe]   règles du jeu (tests/rules.js du web)
//   dotnet run --project Tests -- economy          parties complètes, cinq façons de jouer (tests/economy.js)
//   dotnet run --project Tests -- prices           barème recalculé, écrit sur la sortie (Config/Prices.cs)
//   dotnet run --project Tests -- empreintes       empreintes d'état, à comparer à empreintes.js
using System;

namespace Usine.Tests
{
    static class Program
    {
        static int Main(string[] args)
        {
            Console.OutputEncoding = new System.Text.UTF8Encoding(false);
            string quoi = args.Length > 0 ? args[0] : "rules", detail = args.Length > 1 ? args[1] : null;
            switch (quoi)
            {
                case "rules": return Rules.Run(detail);
                case "economy": return Economy.Judge();
                case "prices": Economy.Print(); return 0;
                case "empreintes": Empreintes.Run(Console.WriteLine); return 0;
                case "etat": Etat.Dump(); return 0;
                default: Console.WriteLine("usage : dotnet run --project Tests -- rules | economy | prices | empreintes"); return 2;
            }
        }
    }
}
