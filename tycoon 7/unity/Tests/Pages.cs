// Écrit chaque page de la fiche pour plusieurs moments de la partie, à comparer au web (Tests/pages.js).
using System;
using System.Linq;

namespace ClesEnMain.Tests
{
    sealed class JeuMuet : IJeu
    {
        public Session s { get; set; } public string couleur => Wallet.COULEURS.First(c => c.id == s.e.portefeuille.couleur).teinte; public bool essai { get; set; } public Reglages reglages { get; } = new Reglages(); public string etatSauvegarde => "Partie enregistrée sur cet appareil";
    }
    static class PagesTest
    {
        static void Tout(string nom, JeuMuet j)
        {
            var p = new Pages(j); var s = j.s; void P(string t, string o = null, int i = 0) { p.page = new Page { t = t, o = o, i = i, minute = s.Minute }; if (t == "boost" && s.BoostReste == 0) p.page.d = s.DeviserBoost(); var (titre, html) = p.Composer(); Console.WriteLine(nom + " | " + t + " " + o + " " + i + " | " + titre + " | " + html); }
            for (int i = -1; i < Site.lieux.Length; i++) P("lieu", null, i); P("quartiers"); foreach (string o in new[] { "objectifs", "activite", "ville" }) P("carnet", o); P("boutique", "pieces"); P("boutique", "couleurs"); P("boost"); P("retour"); P("reglages"); P("aide"); P("effacer"); P("partir");
            Console.WriteLine(nom + " prets " + string.Join("", Enumerable.Range(-1, Site.lieux.Length + 1).Select(i => Pages.Pret(s, i) ? 1 : 0)));
        }
        public static int Ecrire()
        {
            foreach (double v in new[] { 0, 7, 999, 1000, 9999, 10000, 12345, 100000, 123456, 999999, 1e6, 1234567, 10500000, 2.5e9, 1e12, 3.21e14 }) Console.WriteLine(Pages.Argent(v) + " | " + Pages.Duree(v));
            foreach (double v in new[] { .2, 59.1, 60, 61.5, 599, 601, 3599.5, 3725 }) Console.WriteLine(Pages.Duree(v));
            var s = new Session(); var j = new JeuMuet { s = s }; Tout("départ", j); void Jouer(int sec) { for (int i = 0; i < sec * 30; i++) s.Pas(); }
            Jouer(200); Tout("200 s", j); s.e.pieces = 250000; foreach (var (q, i) in new[] { ("niveau", 0), ("niveau", 2), ("a", 2), ("b", 2), ("equipe", 0), ("honoraires", 0), ("parking", 0), ("quartier", 1) }) { var d = s.Deviser(q, i); if (string.IsNullOrEmpty(d.refus)) s.Acheter(d); }
            s.e.nom = "Chez \"Léa\" & <co>"; s.e.portefeuille.@base = 1234; s.e.portefeuille.absence = 4000; Tout("travaux", j); Jouer(120); s.e.boost = s.e.tic + 9000; s.e.portefeuille.actif = 400; s.e.portefeuille.jour = 5; j.essai = true; Tout("plus tard", j);
            j.s = s = Session.Complete(null); Jouer(60); Tout("complet", j); return 0;
        }
    }
}
