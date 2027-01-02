using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace MobileTycoon.Park
{
    // Same UTF-8 manifest as usine.telephone. No editor or device dependency.
    internal static class ParkPhoneInputs
    {
        static string Digest(string path)
        {
            using var stream = File.OpenRead(path);
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }

        public static void Verify(string root, string expected)
        {
            root = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string manifest = Path.Combine(root, "Entrees.sha256");
            if (Digest(manifest) != expected) throw new InvalidDataException("Manifeste du diagnostic modifié.");
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (string line in File.ReadLines(manifest, Encoding.UTF8))
            {
                string[] fields = line.Split('\t');
                if (fields.Length != 2 || fields[0].Length != 64 || !names.Add(fields[1]))
                    throw new InvalidDataException("Ligne ou doublon dans le manifeste.");
                string file = Path.GetFullPath(Path.Combine(root, fields[1]));
                if (!file.StartsWith(root, StringComparison.Ordinal) || !File.Exists(file) || Digest(file) != fields[0])
                    throw new InvalidDataException("Entrée de diagnostic absente ou modifiée · " + fields[1]);
            }
            if (!names.Contains("Assets/Jeu/Donnees/Site.json") ||
                !names.Contains("Packages/com.flo.mobile-tycoon/Park/ParkPhoneProbe.cs") ||
                !names.Contains("ProjectSettings/ProjectSettings.asset"))
                throw new InvalidDataException("Manifeste de diagnostic incomplet.");
            foreach (string prefix in new[] { "Assets", "Packages" })
            foreach (string file in Directory.EnumerateFiles(Path.Combine(root, prefix), "*", SearchOption.AllDirectories))
            {
                string name = file.Substring(root.Length).Replace('\\', '/');
                if (name == "Assets/Resources/ParkDiagnostic.txt" || name.EndsWith(".meta", StringComparison.Ordinal)) continue;
                if (!names.Contains(name)) throw new InvalidDataException("Entrée imprévue dans la copie · " + name);
            }
        }
    }
}
