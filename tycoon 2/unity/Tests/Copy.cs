using System;
using System.IO;
using System.Text;

namespace Vallee
{
    // Même départ, mêmes achats, mêmes instants que copie.js : les deux fichiers doivent être identiques au caractère près.
    static class Copy
    {
        // Des parties enregistrées par une version plus ancienne s'ouvrent, se jouent une demi-heure et se réenregistrent.
        // Un fichier écrit par le jeu commence par une ligne d'en-tête : révision et somme de contrôle.
        static string Body(string raw) => raw.StartsWith("VALLEE ") ? raw.Substring(raw.IndexOf('\n') + 1) : raw;
        public static int Resume(string[] files)
        {
            var site = SiteMap.Make();
            int bad = 0;
            for (int n = 1; n < files.Length; n++)
            {
                string t = Body(File.ReadAllText(files[n])), r;
                try
                {
                    var s = Session.Read(site, t);
                    int open = s.OpenCount; double earned = s.state.earned; bool same = s.Write() == t;
                    for (int k = 0; k < 54000; k++) s.Step();
                    r = (same ? "relue à l’identique" : "relue") + ", " + open + " bâtiments, puis 30 min : +" + Js.Text(Js.Round(s.state.earned - earned)) + " pièces, " + s.state.visitors.Count + " visiteurs, resauvée " + (Session.Read(site, s.Write()).Write() == s.Write() ? "true" : "false");
                }
                catch (Exception e) { bad++; r = "ÉCHEC " + e.Message; }
                Console.WriteLine(Path.GetFileName(files[n]) + " : " + r);
            }
            return bad > 0 ? 1 : 0;
        }
        public static int Run(string folder)
        {
            var site = SiteMap.Make();
            var b = new StringBuilder();
            foreach (uint seed in new uint[] { 2463534242, 77, 991 })
            {
                var s = new Session(site);
                s.state.seed = seed;
                string[] o = { "parking", "zone", "level", "fare", "speed" };
                for (int m = 0; m < 1200; m++)
                {
                    for (int k = 0; k < 3 * Session.HZ; k++) s.Step();
                    if (m % 20 == 0) b.Append(s.Write()).Append('\n');
                    for (int g = 0; g < 4; g++)
                    {
                        string kind = o[(int)Math.Floor(s.Random() * 5)];
                        int i = kind == "zone" ? s.state.zones : kind == "parking" ? 0 : (int)Math.Floor(s.Random() * site.facilities.Count);
                        var q = s.Quote(kind, i);
                        s.state.coins += 400;
                        if (q.Open) s.Buy(q);
                    }
                }
            }
            var full = Session.Complete(site, 0);
            for (int k = 0; k < 60; k++) { for (int i = 0; i < 300; i++) full.Step(); b.Append(full.Write()).Append('\n'); }
            File.WriteAllText(Path.Combine(folder, "copie.cs.txt"), b.ToString());
            File.WriteAllText(Path.Combine(folder, "economie.cs.txt"), string.Join("\n", Player.Play(site, 7).log) + "\n");
            return 0;
        }
    }
}
