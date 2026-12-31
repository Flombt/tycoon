using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace MobileTycoon.Park
{
    // SiteArchive's method, for any payload: two alternating files, a checksum, and a
    // staged write, so that the previous revision survives a cut at any moment.
    public sealed class RevisionStore : IDisposable
    {
        const string Header = "TYCOONPARK";
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        readonly string folder;
        readonly FileStream owner;
        int active = -1;
        long revision;
        bool read;
        public bool Recovered { get; private set; }

        public RevisionStore(string folder)
        {
            this.folder = folder;
            Directory.CreateDirectory(folder);
            owner = new FileStream(Path.Combine(folder, "site.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }

        public string Slot(int i) => Path.Combine(folder, i == 0 ? "parc-a.sav" : "parc-b.sav");

        // `open` builds the session: a file is only trusted if the game accepts it.
        public T Load<T>(Func<string, T> open) where T : class
        {
            T best = null;
            bool failed = false;
            active = -1;
            revision = 0;
            for (int i = 0; i < 2; i++)
            {
                if (!File.Exists(Slot(i))) continue;
                try
                {
                    string payload = Decode(File.ReadAllBytes(Slot(i)), out long version);
                    if (version <= revision) continue;
                    var session = open(payload);
                    if (session == null) throw new InvalidDataException("Partie vide.");
                    best = session;
                    active = i;
                    revision = version;
                }
                catch (Exception e) when (e is FormatException || e is ArgumentException || e is InvalidDataException) { failed = true; }
            }
            if (best == null && failed) throw new InvalidDataException("Aucune sauvegarde lisible. Les fichiers sont conservés.");
            Recovered = failed;
            read = true;
            return best;
        }

        public void Save(string payload)
        {
            if (!read) throw new InvalidOperationException("Charger la partie avant d'enregistrer.");
            long next = revision + 1;
            int slot = active == 0 ? 1 : 0;
            string target = Slot(slot), staging = target + ".tmp";
            byte[] data = Utf8.GetBytes(payload);
            byte[] header = Utf8.GetBytes(string.Format(CultureInfo.InvariantCulture, "{0} 1 {1} {2:X8}\n", Header, next, Crc(data, 0)));
            using (var stream = new FileStream(staging, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(header, 0, header.Length);
                stream.Write(data, 0, data.Length);
                stream.Flush(true);
            }
            Decode(File.ReadAllBytes(staging), out _);
            if (File.Exists(target)) File.Delete(target);
            File.Move(staging, target);
            active = slot;
            revision = next;
        }

        static string Decode(byte[] bytes, out long revision)
        {
            revision = 0;
            int lf = Array.IndexOf(bytes, (byte)10);
            string[] tags = lf > 0 && lf < 90 ? Encoding.ASCII.GetString(bytes, 0, lf).Split(' ') : Array.Empty<string>();
            if (tags.Length != 4 || tags[0] != Header || tags[1] != "1" ||
                !long.TryParse(tags[2], NumberStyles.None, CultureInfo.InvariantCulture, out revision) ||
                !uint.TryParse(tags[3], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint crc) || Crc(bytes, lf + 1) != crc)
                throw new InvalidDataException("Sauvegarde incomplète.");
            return Utf8.GetString(bytes, lf + 1, bytes.Length - lf - 1);
        }

        static uint Crc(byte[] bytes, int from)
        {
            uint crc = 0xffffffff;
            for (int i = from; i < bytes.Length; i++)
            {
                crc ^= bytes[i];
                for (int bit = 0; bit < 8; bit++) crc = (crc & 1) == 1 ? 0xedb88320u ^ (crc >> 1) : crc >> 1;
            }
            return ~crc;
        }

        public void Dispose() => owner.Dispose();
    }
}
