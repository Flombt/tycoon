// Sauvegarde : port de js/core/store.js. Deux emplacements alternés, une révision, une somme de contrôle.
// La révision précédente reste lisible si l'écriture est coupée.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Usine
{
    // Le localStorage du web : un fichier par clé, ou la mémoire si le disque refuse.
    public interface IDisk { string Get(string key); void Set(string key, string value); void Remove(string key); }

    public sealed class MemoryDisk : IDisk
    {
        readonly Dictionary<string, string> m = new Dictionary<string, string>();
        public string Get(string key) => m.TryGetValue(key, out var v) ? v : null;
        public void Set(string key, string value) => m[key] = value;
        public void Remove(string key) => m.Remove(key);
    }

    public sealed class FolderDisk : IDisk
    {
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);
        readonly string root;
        public FolderDisk(string root) { this.root = root; Directory.CreateDirectory(root); }
        string File_(string key) => Path.Combine(root, key.Replace('/', Path.DirectorySeparatorChar));
        public string Get(string key) { string f = File_(key); return File.Exists(f) ? File.ReadAllText(f, Utf8) : null; }
        // Écrit à côté puis échange : une coupure laisse l'ancien fichier entier.
        public void Set(string key, string value)
        {
            string f = File_(key), staging = f + ".tmp";
            Directory.CreateDirectory(Path.GetDirectoryName(f));
            byte[] data = Utf8.GetBytes(value);
            using (var s = new FileStream(staging, FileMode.Create, FileAccess.Write, FileShare.None)) { s.Write(data, 0, data.Length); s.Flush(true); }
            if (File.Exists(f)) File.Replace(staging, f, null); else File.Move(staging, f);
        }
        public void Remove(string key) { string f = File_(key); if (File.Exists(f)) File.Delete(f); }
    }

    public sealed class RevisionStore
    {
        const string Header = "TYCOONUSINE";
        readonly string folder;
        readonly IDisk disk;
        public int active = -1;
        long revision;
        bool read;
        public bool Recovered { get; private set; }

        public RevisionStore(string folder, IDisk disk) { this.folder = folder; this.disk = disk; }
        public string Slot(int i) => folder + "/usine-" + "ab"[i] + ".sav";

        static string Crc(string text)
        {
            uint c = 0xffffffff;
            foreach (char ch in text)
                for (int b = 0; b < 2; b++)
                {
                    c ^= (uint)(b == 0 ? ch & 255 : ch >> 8);
                    for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xedb88320 ^ (c >> 1) : c >> 1;
                }
            return (~c).ToString("x8", CultureInfo.InvariantCulture);
        }

        static (long revision, string payload) Decode(string raw)
        {
            int lf = raw.IndexOf('\n');
            var tags = lf > 0 && lf < 90 ? raw.Substring(0, lf).Split(' ') : new string[0];
            string payload = raw.Substring(lf + 1);
            if (tags.Length != 4 || tags[0] != Header || tags[1] != "1" || !long.TryParse(tags[2], NumberStyles.None, CultureInfo.InvariantCulture, out long rev) || Crc(payload) != tags[3])
                throw new FormatException("Sauvegarde incomplète");
            return (rev, payload);
        }

        // open construit la partie : un fichier n'est retenu que si le jeu l'accepte.
        public T Load<T>(Func<string, T> open) where T : class
        {
            T best = null; bool failed = false;
            active = -1; revision = 0;
            for (int i = 0; i < 2; i++)
            {
                string raw = disk.Get(Slot(i));
                if (raw == null) continue;
                try
                {
                    var f = Decode(raw);
                    if (f.revision <= revision) continue;
                    best = open(f.payload); active = i; revision = f.revision;
                }
                catch (Exception) { failed = true; }
            }
            if (best == null && failed) throw new InvalidDataException("Aucune sauvegarde lisible. Les fichiers abîmés seront gardés de côté.");
            Recovered = failed; read = true;
            return best;
        }

        public bool Save(string payload)
        {
            if (!read) throw new InvalidOperationException("Charger la partie avant d'enregistrer.");
            long next = revision + 1; int slot = active == 0 ? 1 : 0;
            disk.Set(Slot(slot), Header + " 1 " + next.ToString(CultureInfo.InvariantCulture) + " " + Crc(payload) + "\n" + payload);
            Decode(disk.Get(Slot(slot)));
            active = slot; revision = next;
            return true;
        }

        public void Clear() { for (int i = 0; i < 2; i++) disk.Remove(Slot(i)); active = -1; revision = 0; read = true; }
    }

    // 30 pas par seconde, huit pas de rattrapage au plus.
    public sealed class FixedStepper
    {
        readonly double dt;
        public double acc;
        public FixedStepper(int hz) { dt = 1.0 / hz; }
        public double Interpolation => acc / dt;
        public void Advance(double delta, bool paused, Action step)
        {
            if (paused) { acc = 0; return; }
            acc = Math.Min(acc + delta, 8 * dt);
            while (acc >= dt) { step(); acc -= dt; }
        }
    }
}
