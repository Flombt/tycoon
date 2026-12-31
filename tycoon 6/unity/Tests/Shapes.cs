// Les modèles 3D sont calculés par du code : chaque sommet est comparé à celui du jeu web.
// Écrit une ligne par modèle : nom, nombre de sommets, puis les sommets en binaire si un dossier est donné.
using System;
using System.IO;

namespace Trone.Tests
{
    public static class Shapes
    {
        public static void Ecrire(string dossier)
        {
            Directory.CreateDirectory(dossier);
            void Un(string nom, Forme f)
            {
                // Le web répète les sommets : a b c, a c d. On remet les nôtres dans cet ordre.
                using var w = new BinaryWriter(File.Create(Path.Combine(dossier, nom + ".bin")));
                for (int q = 0; q < f.v.Count / 40; q++) foreach (int k in new[] { 0, 1, 2, 0, 2, 3 }) for (int n = 0; n < 10; n++) w.Write(f.v[q * 40 + k * 10 + n]);
                Console.WriteLine($"{nom} {f.v.Count / 40 * 6}");
            }
            foreach (var p in Models.Pieces) Un("pieces-" + p.Key, Models.Make(p.Value));
            foreach (var p in Models.Gens) Un("gens-" + p.Key, Models.Make(p.Value));
            foreach (var p in Models.Decor) Un("decor-" + p.Key, Models.Make(p.Value));
            Un("camion", Models.Make(Models.Camion)); Un("fourgon", Models.Make(Models.Fourgon));
            for (int e = 0; e < 3; e++) Un("tapis-" + e, Models.Tapis(e));
            foreach (var f in Site.Courant.facilities) for (int n = 1; n <= 5; n++) Un($"atelier-{f.id}-{n}", Models.Atelier(f, n));
        }
    }
}
