// Contrôles sans Unity. Port de tests/run.sh.
//   dotnet run --project Tests -- rules                              règles du jeu
//   dotnet run --project Tests -- economy [profil] [heures] [graine] partie complète d'un profil
//   dotnet run --project Tests -- all-profiles [heures]              les cinq profils, en parallèle
//   dotnet run --project Tests -- prices                             barème recalculé, à comparer à Config/Prices.cs
//   dotnet run --project Tests -- trace                              états successifs, à comparer à ceux du jeu web
//   dotnet run --project Tests -- models                             empreinte des maillages, à comparer à empreintes.js
//   dotnet run --project Tests -- world                              empreinte des images composées, à comparer à ville.js
//   dotnet run --project Tests -- vue                                orientation, campagne et parcelles libres, propres à Unity
//   dotnet run --project Tests -- pages                              textes de la fiche, à comparer à pages.js
using System;
using System.Globalization;

namespace ClesEnMain.Tests
{
    static class Program
    {
        static int Main(string[] a)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            switch (a.Length > 0 ? a[0] : "rules")
            {
                case "rules": return Rules.Tout();
                case "economy": return Economy.Un(a.Length > 1 ? a[1] : "actif", a.Length > 2 ? double.Parse(a[2]) : 5, a.Length > 3 ? uint.Parse(a[3]) : 2463534242);
                case "all-profiles": return Economy.Tous(a.Length > 1 ? double.Parse(a[1]) : 6);
                case "prices": return PriceMaker.Ecrire(a);
                case "trace": return Trace.Ecrire();
                case "models": return ModelsTest.Ecrire();
                case "pages": return PagesTest.Ecrire();
                case "world": return WorldTest.Ecrire();
                case "vue": return WorldTest.Vue();
                case "old-saves": return OldSaves.Tout();
            }
            Console.Error.WriteLine("usage : dotnet run --project Tests -- rules | economy | all-profiles | prices | trace | models | world | pages | vue | old-saves");
            return 2;
        }
    }
}
