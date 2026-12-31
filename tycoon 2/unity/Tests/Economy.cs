using System;
using System.Linq;

namespace Vallee
{
    // Portage de tests/economy.js : une partie complète, puis les règles d'équilibre.
    static class Economy
    {
        public static int Run()
        {
            var site = SiteMap.Make();
            var r = Player.Play(site, 7);
            var s = r.session;
            double rating = s.state.rating * 5;
            string F(double v, int n) => v.ToString("F" + n, Js.Inv);
            // L'occupation se lit sur une demi-heure de quatre parcs complets : quelques minutes d'un seul tirage ne disent rien d'un champ.
            var sold = new double[site.facilities.Count];
            var able = new double[site.facilities.Count];
            foreach (uint seed in new uint[] { 2463534242, 77, 991, 31415 })
            {
                var p = Session.Complete(site, 300);
                p.state.seed = seed;
                var start = p.state.facilities.Select(f => f.served).ToArray();
                for (int k = 0; k < 30 * 60 * Session.HZ; k++) p.Step();
                for (int i = 0; i < sold.Length; i++) { sold[i] += (p.state.facilities[i].served - start[i]) / 30; able[i] += p.Now(i).perMinute; }
            }
            var occ = site.facilities.Select((f, i) => (f.id, v: sold[i] / able[i])).OrderBy(x => x.v).ToArray();
            var last = occ[occ.Length - 1];
            double away = s.IncomePerMinute / 60 * site.offlineLimitSeconds * site.offlineRate / s.IncomePerMinute;
            var rules = new (string name, bool ok, string value)[]
            {
                ("premier achat en 20 s", r.first <= 20, F(r.first, 0) + " s"),
                ("au moins 8 achats en 3 min", r.three >= 8, r.three.ToString()),
                ("jamais plus de 90 s sans rien à acheter au début", r.wait <= 90, F(r.wait, 0) + " s"),
                ("jamais plus de 210 s ensuite", r.late <= 210, F(r.late, 0) + " s"),
                ("deuxième quartier entre 3 et 25 min", r.zone.Count > 0 && r.zone[0] >= 3 && r.zone[0] <= 25, string.Join(", ", r.zone.Select(z => Js.Text(z))) + " min"),
                ("progression complète entre 1 h 30 et 6 h", r.done >= 1.5 && r.done <= 6, F(r.done, 1) + " h"),
                ("une absence vaut au plus 60 min de recettes", away <= 60, F(away, 0) + " min"),
                ("note finale entre 3,2 et 5", rating >= 3.2 && rating <= 5, F(rating, 1)),
                ("aucun bâtiment désert ni saturé", occ[0].v >= .15 && last.v <= .95, occ[0].id + " " + F(occ[0].v, 2) + " … " + last.id + " " + F(last.v, 2))
            };
            int bad = 0;
            foreach (var (name, ok, value) in rules) { if (!ok) bad++; Console.WriteLine((ok ? "ok      " : "ÉCHEC   ") + name + " · " + value); }
            Console.WriteLine(bad > 0 ? bad + " règle(s) non tenue(s)" : "Toutes les règles d’économie sont tenues.");
            return bad > 0 ? 1 : 0;
        }
    }
}
