using System;

namespace Vallee
{
    // dotnet run --project Tests -- rules | page | economy | parking | cycle | copie <dossier> | vue <dossier> | fiches <dossier> | son <dossier> | reprise <parties…>
    static class Program
    {
        static int Main(string[] args)
        {
            Console.OutputEncoding = new System.Text.UTF8Encoding(false);
            switch (args.Length > 0 ? args[0] : "rules")
            {
                case "rules": return Rules.Run();
                case "reprise": return Copy.Resume(args);
                case "page": return Screens.Run();
                case "economy": return Economy.Run();
                case "parking": return Cars.Run(args);
                case "cycle": return Cycle.Run(args);
                case "copie": return Copy.Run(args.Length > 1 ? args[1] : ".");
                case "vue": return View.Run(args.Length > 1 ? args[1] : ".");
                case "fiches": return Sheets.Run(args.Length > 1 ? args[1] : ".");
                case "son": return Noise.Run(args.Length > 1 ? args[1] : ".");
                default: Console.WriteLine("usage : rules | page | economy | parking | cycle | copie <dossier> | vue <dossier> | fiches <dossier> | son <dossier> | reprise <parties…>"); return 2;
            }
        }
    }
}
