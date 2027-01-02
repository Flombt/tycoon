// Une partie écrite par la version d'avant s'ouvre et continue. Même sortie que : sh tests/run.sh old-saves (jeu web).
using System;
using System.IO;

namespace ClesEnMain
{
    static class OldSaves
    {
        public static int Tout()
        {
            string ici = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(ici, "Validation"))) ici = Path.GetDirectoryName(ici) ?? throw new DirectoryNotFoundException("Validation");
            int rates = 0;
            foreach (string nom in new[] { "mise-a-jour/debut", "mise-a-jour/milieu", "mise-a-jour/autocar", "mise-a-jour-2026-12-31/debut", "mise-a-jour-2026-12-31/travaux", "mise-a-jour-2026-12-31/autocar", "mise-a-jour-2027-01-01/debut", "mise-a-jour-2027-01-01/parking", "mise-a-jour-2027-01-01/autocar" })
            {
                var m = new MagasinMemoire(); m.Ecrire("cles-en-main/" + nom + "/0", File.ReadAllText(Path.Combine(ici, "Validation", nom.Replace("/", "/sauvegardes-avant/") + ".txt")));
                var s = new Archive(m, nom).Lire(e => new Session(e)); if (s == null) { rates++; Console.WriteLine("RATÉ  " + nom + " ne s’ouvre pas"); continue; }
                double avant = s.e.ventes, pieces = Math.Floor(s.e.pieces); bool car = s.e.car != null; for (int i = 0; i < 600 * Session.HZ; i++) s.Pas();
                if (s.e.ventes <= avant || s.e.car != null || s.e.parkingFin != 0 || s.e.lieux.Exists(l => l.fin != 0)) { rates++; Console.WriteLine("RATÉ  " + nom + " ne continue pas"); }
                Console.WriteLine("  " + nom + " : " + pieces + " pièces" + (car ? ", autocar à l’arrêt" : "") + " ; dix minutes plus tard " + Math.Floor(s.e.pieces) + " pièces, " + (s.e.ventes - avant) + " ventes, " + s.e.perdus + " perdus");
            }
            Console.WriteLine(rates != 0 ? rates + " ratée(s)" : "OK : anciennes parties ouvertes"); return rates == 0 ? 0 : 1;
        }
    }
}
