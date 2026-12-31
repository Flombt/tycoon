// Port de js/core/store.js : deux emplacements alternés, numéro de révision et somme de contrôle.
// Une écriture coupée laisse toujours la révision précédente intacte.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Trone
{
    // Ce que localStorage offrait au jeu web : du texte rangé sous un nom.
    public interface IStorage { string Get(string key); void Set(string key, string value); void Remove(string key); }
    public sealed class Memoire : IStorage
    {
        public readonly Dictionary<string, string> m = new Dictionary<string, string>();
        public string Get(string key) => m.TryGetValue(key, out var v) ? v : null;
        public void Set(string key, string value) => m[key] = value;
        public void Remove(string key) => m.Remove(key);
    }
    public sealed class Disque : IStorage      // un fichier par nom ; l'écriture passe par un fichier voisin, puis le remplace
    {
        readonly string root;
        public Disque(string root) { this.root = root; }
        string At(string key) => Path.Combine(root, key.Replace('/', Path.DirectorySeparatorChar));
        public string Get(string key) { string p = At(key); return File.Exists(p) ? File.ReadAllText(p, Encoding.UTF8) : null; }
        public void Set(string key, string value)
        {
            string p = At(key), neuf = p + ".neuf";
            Directory.CreateDirectory(Path.GetDirectoryName(p));
            using (var f = new FileStream(neuf, FileMode.Create)) { var b = new UTF8Encoding(false).GetBytes(value); f.Write(b, 0, b.Length); f.Flush(true); }
            if (File.Exists(p)) File.Replace(neuf, p, null); else File.Move(neuf, p);
        }
        public void Remove(string key) { string p = At(key); if (File.Exists(p)) File.Delete(p); }
    }

    public sealed class RevisionStore
    {
        const string HEADER = "TRONEPARK";
        readonly IStorage s; readonly string folder;
        int active = -1; int revision;
        public bool Recovered { get; private set; }
        public RevisionStore(IStorage storage, string folder) { s = storage; this.folder = folder; }
        string Slot(int i) => $"{folder}/partie-{(i != 0 ? 'b' : 'a')}.sav";

        static string Crc(string text)
        {
            uint c = 0xffffffff;
            foreach (char u in text) for (int n = 0; n < 2; n++) { c ^= (uint)(n == 0 ? u & 255 : u >> 8); for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? (c >> 1) ^ 0xedb88320 : c >> 1; }
            return (~c).ToString("x8");
        }
        public static int Decode(string raw, out string body)
        {
            int n = raw.IndexOf('\n'); var h = raw.Substring(0, Math.Max(0, n)).Split(' '); body = raw.Substring(n + 1);
            if (h.Length != 4 || h[0] != HEADER || h[1] != "1" || !int.TryParse(h[2], NumberStyles.None, CultureInfo.InvariantCulture, out int r) || r <= 0 || Crc(body) != h[3]) throw new IncompatibleException("Sauvegarde incomplète");
            return r;
        }
        // open construit la partie : un fichier n'est cru que si le jeu l'accepte.
        public Session Load(Func<State, Session> open)
        {
            Session best = null; bool failed = false;
            active = -1; revision = 0;
            for (int i = 0; i < 2; i++)
            {
                try
                {
                    string raw = s.Get(Slot(i));
                    if (raw == null) continue;
                    int r = Decode(raw, out string body);
                    if (r <= revision) continue;
                    best = open(Json.Read<State>(body)); active = i; revision = r;
                }
                catch (Exception) { failed = true; }
            }
            Recovered = failed;
            if (best == null && failed) for (int i = 0; i < 2; i++)      // illisible : mise de côté, jamais effacée
            {
                string raw = s.Get(Slot(i));
                if (raw != null) s.Set(Slot(i) + ".illisible", raw);
            }
            return best;
        }
        public void Save(State state)
        {
            string body = Json.Write(state); int next = revision + 1, slot = active == 0 ? 1 : 0;
            string raw = $"{HEADER} 1 {next.ToString(CultureInfo.InvariantCulture)} {Crc(body)}\n{body}";
            s.Set(Slot(slot), raw);
            if (s.Get(Slot(slot)) != raw) throw new IOException("Écriture refusée");
            active = slot; revision = next;
        }
    }

    public sealed class Prefs
    {
        public int musique = 40, effets = 70; public bool calme, grand, particules = true, illimite, offres = true;
        // Un réglage absent ou abîmé reprend seul sa valeur d'origine, les autres restent. Les volumes tiennent entre 0 et 100.
        public static Prefs Relire(string texte)
        {
            var p = new Prefs(); var lus = texte == null ? null : Json.Libre(texte); if (lus == null) return p;
            foreach (var f in typeof(Prefs).GetFields()) if (lus.TryGetValue(f.Name, out var o)) { if (f.FieldType == typeof(bool) && o is bool) f.SetValue(p, o); else if (f.FieldType == typeof(int) && o is double d) f.SetValue(p, (int)Js.Round(Js.Clamp(d, 0, 100))); }
            return p;
        }
    }
}
