using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Snowlift
{
    internal static class GuideV7Inputs
    {
        internal static void Verify()
        {
            string project = Path.GetDirectoryName(Application.dataPath);
            string seal = Path.Combine(project, "SnowliftGuideV7.sha256");
            if (!File.Exists(seal))
                throw new InvalidOperationException("Assembler et vérifier le projet Guide V7 avec appliquer.py.");

            var lines = File.ReadAllLines(seal);
            if (lines.Length != 101 || lines[0] != "Snowlift Guide V7")
                throw new InvalidOperationException("Manifeste Guide V7 invalide.");

            using var sha = SHA256.Create();
            foreach (string line in lines[1..])
            {
                int separator = line.IndexOf('\t');
                if (separator != 64)
                    throw new InvalidOperationException("Empreinte Guide V7 invalide.");
                string relative = line[(separator + 1)..];
                string path = Path.Combine(project, relative);
                if (!File.Exists(path))
                    throw new FileNotFoundException("Entrée Guide V7 absente", relative);
                byte[] source = Path.GetExtension(relative) == ".png"
                    ? File.ReadAllBytes(path)
                    : Encoding.UTF8.GetBytes(File.ReadAllText(path).Replace("\r\n", "\n"));
                var hash = sha.ComputeHash(source);
                string actual = BitConverter.ToString(hash).Replace("-", "");
                if (!string.Equals(actual, line[..separator], StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Entrée Guide V7 modifiée : " + relative);
            }
        }
    }
}
