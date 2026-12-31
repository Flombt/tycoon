using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Vallee
{
    // Le « disque » : un dossier dans le jeu, un simple dictionnaire dans les épreuves (localStorage sur le web).
    public interface IDisk { string Get(string key); void Set(string key, string value); void Remove(string key); }

    public sealed class MemoryDisk : IDisk
    {
        public readonly Dictionary<string, string> d = new Dictionary<string, string>();
        public string Get(string key) => d.TryGetValue(key, out var v) ? v : null;
        public void Set(string key, string value) => d[key] = value;
        public void Remove(string key) => d.Remove(key);
    }

    // Un fichier par clé. L'écriture passe par un fichier d'attente : une coupure ne laisse jamais un texte à moitié écrit.
    public sealed class FolderDisk : IDisk
    {
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);
        readonly string root;
        public FolderDisk(string root) { this.root = root; Directory.CreateDirectory(root); }
        string File_(string key) => Path.Combine(root, key.Replace('/', Path.DirectorySeparatorChar) + ".sav");
        public string Get(string key) { string f = File_(key); return File.Exists(f) ? File.ReadAllText(f, Utf8) : null; }
        public void Set(string key, string value)
        {
            string f = File_(key), wait = f + ".tmp";
            Directory.CreateDirectory(Path.GetDirectoryName(f));
            using (var stream = new FileStream(wait, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                byte[] data = Utf8.GetBytes(value);
                stream.Write(data, 0, data.Length);
                stream.Flush(true);
            }
            if (File.Exists(f)) File.Delete(f);
            File.Move(wait, f);
        }
        public void Remove(string key) { string f = File_(key); if (File.Exists(f)) File.Delete(f); }
    }

    // Deux emplacements alternés, un numéro de révision et une somme de contrôle : js/core/store.js.
    public sealed class RevisionStore
    {
        const string Head = "VALLEE";
        static readonly uint[] Table = MakeTable();
        readonly IDisk disk;
        readonly string folder;
        int active = -1;
        bool read;
        public long revision;
        public bool recovered, damaged;

        static uint[] MakeTable()
        {
            var t = new uint[256];
            for (uint i = 0; i < 256; i++) { uint n = i; for (int k = 0; k < 8; k++) n = (n & 1) != 0 ? 0xedb88320 ^ (n >> 1) : n >> 1; t[i] = n; }
            return t;
        }
        static string Crc(string text)
        {
            uint c = 0xffffffff;
            foreach (char u in text) { c = Table[(c ^ u) & 255] ^ (c >> 8); c = Table[(c ^ (uint)(u >> 8)) & 255] ^ (c >> 8); }
            return (~c).ToString("X8", CultureInfo.InvariantCulture);
        }
        static (long revision, string body) Decode(string raw)
        {
            int lf = raw.IndexOf('\n');
            string[] tags = lf > 0 && lf < 90 ? raw.Substring(0, lf).Split(' ') : new string[0];
            string body = raw.Substring(lf + 1);
            if (tags.Length != 4 || tags[0] != Head || tags[1] != "1" || !long.TryParse(tags[2], NumberStyles.None, CultureInfo.InvariantCulture, out long r) || r < 1 || Crc(body) != tags[3])
                throw new FormatException("Sauvegarde incomplète");
            return (r, body);
        }

        public RevisionStore(IDisk disk, string folder) { this.disk = disk; this.folder = folder; }
        public string Slot(int i) => folder + (i != 0 ? "/parc-b" : "/parc-a");

        // `open` construit la partie : un emplacement n'est cru que si le jeu l'accepte.
        public X Load<X>(Func<string, X> open) where X : class
        {
            X best = null;
            bool failed = false;
            active = -1; revision = 0;
            for (int i = 0; i < 2; i++)
            {
                string raw = disk.Get(Slot(i));
                if (raw == null) continue;
                try
                {
                    var (r, body) = Decode(raw);
                    if (r <= revision) continue;
                    best = open(body); active = i; revision = r;
                }
                catch (Exception) { failed = true; }
            }
            recovered = failed && best != null;
            damaged = failed && best == null;
            read = true;
            return best;
        }
        // Une autre fenêtre a enregistré plus récemment : on ne l'écrase pas.
        public bool Stale
        {
            get
            {
                for (int i = 0; i < 2; i++)
                    try { string raw = disk.Get(Slot(i)); if (!string.IsNullOrEmpty(raw) && Decode(raw).revision > revision) return true; }
                    catch (FormatException) { /* illisible : rien à protéger */ }
                return false;
            }
        }
        public bool Save(string body)
        {
            if (!read) throw new InvalidOperationException("Charger la partie avant d’enregistrer");
            if (Stale) return false;
            long next = revision + 1;
            int slot = active == 0 ? 1 : 0;
            string key = Slot(slot), raw = Head + " 1 " + next.ToString(CultureInfo.InvariantCulture) + " " + Crc(body) + "\n" + body;
            disk.Set(key, raw);
            if (disk.Get(key) != raw) return false;
            active = slot; revision = next;
            return true;
        }
        // Une partie illisible est mise de côté, jamais effacée.
        public void SetAside(long stamp)
        {
            for (int i = 0; i < 2; i++) { string raw = disk.Get(Slot(i)); if (!string.IsNullOrEmpty(raw)) disk.Set(Slot(i) + ".illisible-" + stamp.ToString(CultureInfo.InvariantCulture), raw); }
            Clear();
        }
        public void Clear() { for (int i = 0; i < 2; i++) disk.Remove(Slot(i)); active = -1; revision = 0; }
    }
}
