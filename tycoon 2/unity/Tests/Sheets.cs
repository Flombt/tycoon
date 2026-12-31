using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Vallee
{
    // Tous les textes, boutons et jauges de chaque fiche, à plusieurs moments d'une partie. Témoin JavaScript : Tests/fiches.js.
    static class Sheets
    {
        static readonly StringBuilder text = new StringBuilder();
        static readonly StringBuilder words = new StringBuilder(), acts = new StringBuilder(), bars = new StringBuilder();
        static void Walk(El e)
        {
            if (e.act != null) acts.Append(' ').Append(e.act);
            if (e.set != null) acts.Append(' ').Append(e.set);
            if (e.fill >= 0) bars.Append(' ').Append(Js.Text(e.fill));
            if (e.kind == "text") words.Append(' ').Append(e.text);
            foreach (var k in e.kids) Walk(k);
        }
        static void Page(string name, int arg, Desk g)
        {
            words.Clear(); acts.Clear(); bars.Clear();
            var p = Pages.Make(name, arg, g);
            foreach (var e in p.body) Walk(e);
            string w = Regex.Replace(words.ToString(), "[ \n]+", " ").Trim();
            text.Append(name).Append(' ').Append(arg).Append(" « ").Append(p.title).Append(" » ").Append(w).Append(" |").Append(acts).Append(" |").Append(bars).Append('\n');
        }
        static void All(Desk g)
        {
            foreach (string c in new[] { "level", "speed", "fare" }) { g.choice = c; for (int i = 0; i < g.session.site.facilities.Count; i++) if (g.session.site.facilities[i].zone < g.session.state.zones) Page("batiment", i, g); }
            g.choice = "level";
            g.quote = g.session.QuoteBoost();
            foreach (string p in new[] { "parking", "parc", "carnet", "saison", "double", "flocons", "traineau", "chorale", "retour", "reglages", "effacer", "aide" }) Page(p, 0, g);
        }
        public static int Run(string folder)
        {
            var site = SiteMap.Make();
            var s = new Session(site);
            var g = new Desk { session = s };
            for (int k = 0; k < 1500 * 30; k++)
            {
                s.Step();
                if (k % 60 == 0)
                {
                    string kind = new[] { "parking", "zone", "level", "level", "speed", "fare" }[(int)Math.Floor(s.Random() * 6)];
                    int i = kind == "zone" ? s.state.zones : kind == "parking" ? 0 : (int)Math.Floor(s.Random() * site.facilities.Count);
                    var q = s.Quote(kind, i);
                    s.state.coins += 400 + k * .05;
                    if (q.Open) s.Buy(q);
                }
                if (k == 9000) { s.state.wallet.PlayedSecond(86400 * 20000.0); for (int n = 1; n < 400; n++) s.state.wallet.PlayedSecond(86400 * 20000.0 + n); s.BuyBoost(s.QuoteBoost()); }
                if (k == 15000) s.state.wallet.RememberReturn(12345, 5400);
                if (k % 2250 == 7) All(g);
            }
            g = new Desk { session = Session.Complete(site), profile = "essai" };
            g.session.unlimited = true;
            All(g);
            foreach (double v in new[] { 0, 7, 999, 1000, 12345, 99999, 100000, 123456, 999999, 1e6, 1234567, 12345678, 123456789, 1e9, 1.5e9, 98765432109, 7e11 }) text.Append(Fmt.Nombre(v)).Append(" · ").Append(Fmt.Un(v / 7)).Append(" · ").Append(Fmt.Duree(v / 3)).Append('\n');
            File.WriteAllText(Path.Combine(folder, "fiches.cs.txt"), text.ToString());
            Console.WriteLine("fiches.cs.txt écrit");
            return 0;
        }
    }
}
