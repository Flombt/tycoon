// Deux révisions alternées avec somme de contrôle. Port de js/core/store.js :
// si l'écriture est coupée, la révision précédente reste lisible.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ClesEnMain
{
    public interface IMagasin { string Lire(string cle); void Ecrire(string cle, string v); void Oter(string cle); }

    public sealed class MagasinMemoire : IMagasin
    {
        readonly Dictionary<string, string> m = new Dictionary<string, string>();
        public string Lire(string cle) => m.TryGetValue(cle, out var v) ? v : null;
        public void Ecrire(string cle, string v) => m[cle] = v;
        public void Oter(string cle) => m.Remove(cle);
    }

    // Un fichier par clé. L'écriture passe par un fichier voisin : l'ancien n'est jamais à moitié remplacé.
    public sealed class MagasinDossier : IMagasin
    {
        readonly string dossier;
        public MagasinDossier(string dossier) { this.dossier = dossier; }
        string Chemin(string cle) => Path.Combine(dossier, cle.Replace('/', Path.DirectorySeparatorChar) + ".sav");
        public string Lire(string cle) { string f = Chemin(cle); return File.Exists(f) ? File.ReadAllText(f, Encoding.UTF8) : null; }
        public void Ecrire(string cle, string v)
        {
            string f = Chemin(cle), t = f + ".tmp";
            Directory.CreateDirectory(Path.GetDirectoryName(f));
            using (var s = new FileStream(t, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                byte[] o = new UTF8Encoding(false).GetBytes(v);
                s.Write(o, 0, o.Length); s.Flush(true);
            }
            if (File.Exists(f)) File.Replace(t, f, null); else File.Move(t, f);
        }
        public void Oter(string cle) { string f = Chemin(cle); if (File.Exists(f)) File.Delete(f); }
    }

    public sealed class Archive
    {
        static uint[] table;
        public static string Crc(string s)
        {
            if (table == null)
            {
                var t = new uint[256];
                for (uint n = 0; n < 256; n++) { uint v = n; for (int k = 0; k < 8; k++) v = (v & 1) != 0 ? 0xedb88320 ^ (v >> 1) : v >> 1; t[n] = v; }
                table = t;
            }
            uint c = 0xffffffff;
            foreach (char k in s) { c = table[(c ^ k) & 255] ^ (c >> 8); c = table[(c ^ (uint)(k >> 8)) & 255] ^ (c >> 8); }
            return (~c).ToString("x8");
        }

        readonly IMagasin m; public readonly string cle;
        public int active = -1; public long revision; public bool reparee, illisible;
        public Archive(IMagasin m, string profil) { this.m = m; cle = "cles-en-main/" + profil + "/"; }

        public Session Lire(Func<Etat, Session> ouvrir)
        {
            Session mieux = null; bool echec = false;
            active = -1; revision = 0;
            for (int i = 0; i < 2; i++)
            {
                string brut;
                try { brut = m.Lire(cle + i); } catch (IOException) { return null; } catch (UnauthorizedAccessException) { return null; }
                if (string.IsNullOrEmpty(brut)) continue;
                try
                {
                    int t = brut.IndexOf('\n');
                    string[] tete = t < 0 ? Array.Empty<string>() : brut.Substring(0, t).Split(' ');
                    string corps = brut.Substring(t + 1);
                    if (tete.Length < 3 || tete[0] != "CLES1" || Crc(corps) != tete[2]) throw new InvalidDataException("Sauvegarde incomplète");
                    long rev = long.Parse(tete[1], CultureInfo.InvariantCulture);
                    if (rev <= revision) continue;
                    mieux = ouvrir(Etat.Lire(corps));
                    active = i; revision = rev;
                }
                catch (Exception) { echec = true; }
            }
            reparee = echec && mieux != null; illisible = echec && mieux == null;
            if (illisible) MettreDeCote();
            return mieux;
        }
        // Rien n'est effacé : une partie illisible est gardée à part.
        void MettreDeCote()
        {
            try { for (int i = 0; i < 2; i++) { string b = m.Lire(cle + i); if (!string.IsNullOrEmpty(b)) m.Ecrire(cle + "illisible-" + i, b); } }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        public bool Ecrire(Etat etat)
        {
            string corps = etat.Texte(); int i = active == 0 ? 1 : 0; long rev = revision + 1;
            try { m.Ecrire(cle + i, "CLES1 " + rev.ToString(CultureInfo.InvariantCulture) + " " + Crc(corps) + "\n" + corps); }
            catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; }
            active = i; revision = rev;
            return true;
        }
        public void Effacer() { for (int i = 0; i < 2; i++) m.Oter(cle + i); active = -1; revision = 0; }
    }

    // Pas fixe à 30 Hz, rattrapage limité à huit pas.
    public sealed class Cadence
    {
        double reste;
        public void Avancer(double delta, bool pause, Action pas)
        {
            if (pause) { reste = 0; return; }
            reste = Math.Min(reste + delta, 8 / 30.0);
            while (reste >= 1 / 30.0) { pas(); reste -= 1 / 30.0; }
        }
        public double Part => reste * 30;
    }
}
