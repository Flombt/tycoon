// Deux emplacements alternés, un numéro de révision et une somme de contrôle : la révision
// précédente survit à une coupure. Équivalent de js/core/store.js.
using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Orbitri
{
    public interface IDisk { string Get(string key); void Set(string key, string value); void Remove(string key); }

    // Un fichier par emplacement ; l'écriture passe par un fichier voisin pour ne jamais en laisser un à moitié écrit.
    public sealed class FolderDisk : IDisk
    {
        readonly string folder;
        public FolderDisk(string folder) { this.folder = folder; Directory.CreateDirectory(folder); }
        string PathOf(string key) => Path.Combine(folder, key);
        public string Get(string key) => File.Exists(PathOf(key)) ? File.ReadAllText(PathOf(key), Encoding.UTF8) : null;
        public void Set(string key, string value)
        {
            string at = PathOf(key), draft = at + ".tmp";
            using (var f = new FileStream(draft, FileMode.Create, FileAccess.Write))
            {
                var bytes = new UTF8Encoding(false).GetBytes(value);
                f.Write(bytes, 0, bytes.Length);
                f.Flush(true);
            }
            if (File.Exists(at)) File.Replace(draft, at, null); else File.Move(draft, at);
        }
        public void Remove(string key) { if (File.Exists(PathOf(key))) File.Delete(PathOf(key)); }
    }

    public sealed class Store
    {
        readonly IDisk disk;
        public readonly string Name;
        public int Slot = -1;
        public long Revision;
        public bool Recovered, Lost;

        public Store(IDisk disk, string name) { this.disk = disk; Name = name; }
        public string Key(int i) => Name + (i == 1 ? ".b" : ".a");

        public static string Crc(string text)
        {
            uint c = 0xffffffff;
            foreach (char ch in text)
            {
                c ^= (uint)(ch & 255);
                for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? (c >> 1) ^ 0xedb88320 : c >> 1;
                c ^= (uint)(ch >> 8);
                for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? (c >> 1) ^ 0xedb88320 : c >> 1;
            }
            return (~c).ToString("x", CultureInfo.InvariantCulture);
        }

        // open(contenu) construit la partie : un fichier n'est cru que si le jeu l'accepte.
        public Session Load(Func<State, Session> open)
        {
            Session best = null;
            bool failed = false;
            Slot = -1; Revision = 0;
            for (int i = 0; i < 2; i++)
            {
                string raw = null;
                try { raw = disk.Get(Key(i)); } catch (Exception) { failed = true; }
                if (string.IsNullOrEmpty(raw)) continue;
                try
                {
                    int cut = raw.IndexOf('\n');
                    var head = raw.Substring(0, cut).Split(' ');
                    string body = raw.Substring(cut + 1);
                    if (head.Length != 3 || head[0] != "ORBITRI" || Crc(body) != head[2]) throw new FormatException("Sauvegarde incomplète");
                    long rev = long.Parse(head[1], CultureInfo.InvariantCulture);
                    if (rev <= Revision) continue;
                    best = open(State.Parse(body));
                    Slot = i; Revision = rev;
                }
                catch (Exception) { failed = true; }
            }
            Recovered = failed && best != null;
            Lost = failed && best == null;
            return best;
        }

        public bool Save(State state)
        {
            string body = state.Text(), key = Key(Slot == 0 ? 1 : 0);
            string raw = "ORBITRI " + (Revision + 1).ToString(CultureInfo.InvariantCulture) + " " + Crc(body) + "\n" + body;
            try
            {
                disk.Set(key, raw);
                if (disk.Get(key) != raw) return false;
            }
            catch (Exception) { return false; }
            Slot = Slot == 0 ? 1 : 0; Revision++;
            return true;
        }

        public void Wipe() { for (int i = 0; i < 2; i++) try { disk.Remove(Key(i)); } catch (Exception) { /* disque indisponible */ } }
    }
}
