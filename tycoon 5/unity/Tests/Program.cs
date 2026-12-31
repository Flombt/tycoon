using System;

namespace Orbitri.Tests
{
    static class Program
    {
        static int Main(string[] args)
        {
            switch (args.Length > 0 ? args[0] : "rules")
            {
                case "rules": return Rules.Run();
                case "economy": return Economy.Run();
                case "trace": return Trace.Run();
                case "modeles": return Meshes.Run(args[1]);
                case "nombres": return Figures.Run();
                default: Console.WriteLine("usage : dotnet run --project Tests -- rules | economy | trace | modeles <fichier> | nombres"); return 2;
            }
        }
    }
}
