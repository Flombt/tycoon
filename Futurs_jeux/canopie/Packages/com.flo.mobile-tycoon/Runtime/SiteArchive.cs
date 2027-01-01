using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace MobileTycoon
{
    // ValleyFormat CRC and ValleyArchive staging adapted to two alternating files.
    public sealed class SiteArchive : IDisposable
    {
        const string Header = "TYCOON";
        static readonly UTF8Encoding Utf8 = new(false, true);
        static readonly uint[] Table = MakeCrcTable();
        readonly string folder;
        readonly FileStream ownership;
        int active = -1;
        long revision;
        bool read;
        public bool Recovered { get; private set; }

        public SiteArchive(string folder)
        {
            this.folder = folder;
            Directory.CreateDirectory(folder);
            ownership = new FileStream(Path.Combine(folder, "site.lock"), FileMode.OpenOrCreate,
                FileAccess.ReadWrite, FileShare.None);
        }

        string Slot(int index) => Path.Combine(folder, index == 0 ? "site-a.sav" : "site-b.sav");

        public TycoonSession Load(SiteDefinition site)
        {
            active = -1;
            revision = 0;
            read = false;
            TycoonSession valid = null;
            bool failed = false;
            for (int i = 0; i < 2; i++)
            {
                string file = Slot(i);
                if (!File.Exists(file)) continue;
                try
                {
                    var candidate = Decode(File.ReadAllBytes(file), out long version);
                    var session = new TycoonSession(site, candidate);
                    if (version <= revision) continue;
                    valid = session;
                    active = i;
                    revision = version;
                }
                catch (Exception e) when (e is FormatException || e is ArgumentException || e is InvalidDataException)
                {
                    failed = true;
                }
            }

            if (valid == null && failed) throw new InvalidDataException("Aucune révision de partie lisible.");
            Recovered = failed;
            read = true;
            return valid ?? new TycoonSession(site);
        }

        public void Save(TycoonSession game)
        {
            if (!read) throw new InvalidOperationException("Ouvre la partie avant d’enregistrer.");
            long next = checked(revision + 1);
            int index = active == 0 ? 1 : 0;
            string target = Slot(index);
            string staging = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
            byte[] data = Utf8.GetBytes(game.Snapshot());
            byte[] header = Utf8.GetBytes(FormattableString.Invariant($"{Header} 1 {next} {Crc(data, 0):X8}\n"));
            try
            {
                using (var stream = new FileStream(staging, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(header, 0, header.Length);
                    stream.Write(data, 0, data.Length);
                    stream.Flush(true);
                }
                Decode(File.ReadAllBytes(staging), out long stagedRevision);
                if (stagedRevision != next) throw new InvalidDataException("Révision temporaire illisible.");
                // The active revision remains untouched throughout the publication.
                if (File.Exists(target)) File.Delete(target);
                File.Move(staging, target);
                active = index;
                revision = next;
            }
            finally
            {
                try { File.Delete(staging); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        static TycoonState Decode(byte[] bytes, out long revision)
        {
            int lf = Array.IndexOf(bytes, (byte)10);
            if (lf < 0 || lf > 80) throw new InvalidDataException("En-tête de sauvegarde absent.");
            string[] tags = Utf8.GetString(bytes, 0, lf).Split(' ');
            if (tags.Length != 4 || tags[0] != Header ||
                !int.TryParse(tags[1], NumberStyles.None, CultureInfo.InvariantCulture, out int format))
                throw new InvalidDataException("En-tête de sauvegarde inconnu.");
            if (format > 1) throw new NotSupportedException("Format de sauvegarde plus récent.");
            if (format != 1 || !long.TryParse(tags[2], NumberStyles.None, CultureInfo.InvariantCulture, out revision) ||
                revision < 1 || !uint.TryParse(tags[3], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint crc) ||
                Crc(bytes, lf + 1) != crc)
                throw new InvalidDataException("Sauvegarde incomplète.");
            var state = JsonUtility.FromJson<TycoonState>(Utf8.GetString(bytes, lf + 1, bytes.Length - lf - 1));
            if (state == null) throw new InvalidDataException("Partie vide.");
            if (state.schema > 1) throw new NotSupportedException("Version de partie plus récente.");
            return state;
        }

        static uint[] MakeCrcTable()
        {
            var values = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int bit = 0; bit < 8; bit++) c = (c & 1) == 1 ? 0xedb88320u ^ (c >> 1) : c >> 1;
                values[i] = c;
            }
            return values;
        }

        static uint Crc(byte[] bytes, int index)
        {
            uint state = 0xffffffff;
            for (int i = index; i < bytes.Length; i++) state = Table[(state ^ bytes[i]) & 255] ^ (state >> 8);
            return ~state;
        }

        public void Dispose() => ownership.Dispose();
    }
}
