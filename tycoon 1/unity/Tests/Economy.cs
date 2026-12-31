// Équilibrage : port de tests/economy.js. Le vrai moteur joue, les prix se posent au rythme voulu,
// puis plusieurs façons de jouer jugent le résultat.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Usine.Tests
{
    static class Economy
    {
        const int Hz = FactorySession.Hz;
        sealed class Act { public Buy kind; public int i, n; public double rank; }

        static List<Act> Order(SiteSpec site)
        {
            var l = new List<Act>(); const int Zone = 2;
            for (int i = 0; i < site.facilities.Length; i++)
            {
                var f = site.facilities[i]; double end = .02 * i;
                for (int n = f.openLevel; n < 5; n++) l.Add(new Act { kind = Buy.Level, i = i, n = n, rank = f.zone * Zone + n + end - (i == 0 ? .15 : 0) });
                for (int n = 0; n < 4; n++) { l.Add(new Act { kind = Buy.Speed, i = i, n = n, rank = f.zone * Zone + .55 + n + end }); l.Add(new Act { kind = Buy.Fare, i = i, n = n, rank = f.zone * Zone + .8 + n + end }); }
            }
            for (int z = 1; z < site.zones.Length; z++) l.Add(new Act { kind = Buy.Zone, i = z, n = z, rank = z * Zone - .02 });
            int last = (site.zones.Length - 1) * Zone + 3, m = site.parking.levels.Length;
            for (int n = 1; n < m; n++) l.Add(new Act { kind = Buy.Parking, i = 0, n = n, rank = .9 + (last - .9) * (n - 1) / (m - 1) });
            return l.OrderBy(a => a.rank).ToList();
        }
        static long Rounded(double v)
        {
            if (v < 20) return (long)Math.Max(1, Math.Floor(v));
            double d = Math.Pow(10, Math.Floor(Math.Log10(v))), step = v < 100 ? 5 : d / 10 * (v / d >= 5 ? 5 : 1);
            return (long)(Math.Floor(v / step + 1e-9) * step);
        }
        static long[] List(SiteSpec s, Act a) { var f = s.facilities[a.i]; return a.kind == Buy.Level ? f.costs : a.kind == Buy.Speed ? f.speedCosts : f.fareCosts; }
        static void Set(SiteSpec s, Act a, long p) { if (a.kind == Buy.Zone) s.zones[a.i].cost = p; else if (a.kind == Buy.Parking) s.parking.levels[a.n].cost = p; else List(s, a)[a.n] = p; }
        static long Previous(SiteSpec s, Act a) => a.kind == Buy.Zone ? s.zones[a.i - 1].cost : a.kind == Buy.Parking ? s.parking.levels[a.n - 1].cost : a.n > 0 ? List(s, a)[a.n - 1] : 0;

        static PriceSheet Price(double hours, double curve)
        {
            var site = Site.Blank();
            foreach (var f in site.facilities) { f.costs = new long[5]; f.speedCosts = new long[4]; f.fareCosts = new long[4]; }
            site.startingCoins = 60;
            var o = Order(site); int n = o.Count; const int Start = 7;
            var weight = o.Select((_, k) => Math.Pow((double)(k + 1) / n, curve)).ToArray(); double sum = 0;
            foreach (double w in weight) sum += w;
            double scale = Math.Max(1, (hours * 3600 - Start * n) / sum);
            var g = new FactorySession(site, null); long last = g.Tick;
            for (int k = 0; k < n; k++)
            {
                var a = o[k];
                double wait = Start + scale * weight[k], fare = a.kind == Buy.Zone ? 60 * a.i : a.kind == Buy.Parking ? 12 * a.n : site.facilities[a.i].fare;
                double floor = Math.Max(Previous(site, a) * 1.18, fare * 3), limit = g.Tick + (wait * 6 + 600) * Hz, part = k == 0 ? .45 : .97;
                for (; ; )
                {
                    bool free = a.kind == Buy.Zone || (a.kind == Buy.Parking ? g.state.parkingAt == 0 : !g.Building(a.i));
                    if (free && (k == 0 || g.Tick - last >= wait * Hz) && Rounded(g.Coins * part) >= floor) break;
                    if (g.Tick > limit) throw new InvalidOperationException($"Économie bloquée : {a.kind} {a.i} cran {a.n}, {g.Coins} pièces");
                    if (g.state.goal < site.goals.Length) site.goals[g.state.goal].reward = Rounded(Math.Max(10, g.IncomePerMinute / 60 * 18));
                    g.Step();
                }
                Set(site, a, Rounded(g.Coins * part));
                if (a.kind == Buy.Zone) site.zones[a.i].needOpen = Math.Min(site.zones[a.i].needOpen, g.OpenCount);
                if (!g.Purchase(g.Offer(a.kind, a.i))) throw new InvalidOperationException($"Achat refusé : {a.kind} {a.i} cran {a.n} : {g.Offer(a.kind, a.i).reason}");
                last = g.Tick;
            }
            // Les objectifs que cette partie n'a pas atteints reçoivent la prime du revenu final.
            for (int k = g.state.goal; k < site.goals.Length; k++) site.goals[k].reward = Rounded(g.IncomePerMinute / 60 * 18 * (1 + .25 * (k - g.state.goal)));
            return new PriceSheet
            {
                start = site.startingCoins, zones = site.zones.Select(z => z.cost).ToArray(), parking = site.parking.levels.Select(l => l.cost).ToArray(), goals = site.goals.Select(x => x.reward).ToArray(),
                facilities = site.facilities.ToDictionary(f => f.id, f => new PriceRow { levels = f.costs, speed = f.speedCosts, fare = f.fareCosts })
            };
        }

        // La même forme que Config/Prices.cs : la sortie peut le remplacer telle quelle.
        public static void Print()
        {
            var p = Price(2.6, 1.1); var b = new StringBuilder();
            static string A(long[] v) => "new long[] { " + string.Join(", ", v) + " }";
            b.Append("// Barème calculé par Tests (« prices ») : ne pas modifier à la main.\nusing System.Collections.Generic;\n\nnamespace Usine\n{\n");
            b.Append("    public sealed class PriceRow { public long[] levels, speed, fare; }\n");
            b.Append("    public sealed class PriceSheet { public long start; public long[] zones, parking, goals; public Dictionary<string, PriceRow> facilities; }\n\n");
            b.Append("    public static class Prices\n    {\n        public static readonly PriceSheet Sheet = new PriceSheet\n        {\n");
            b.Append($"            start = {p.start},\n            zones = {A(p.zones)},\n            parking = {A(p.parking)},\n            goals = {A(p.goals)},\n");
            b.Append("            facilities = new Dictionary<string, PriceRow>\n            {\n");
            foreach (var f in Site.Blank().facilities) { var r = p.facilities[f.id]; b.Append($"                [\"{f.id}\"] = new PriceRow {{ levels = {A(r.levels)}, speed = {A(r.speed)}, fare = {A(r.fare)} }},\n"); }
            b.Append("            }\n        };\n    }\n}\n");
            Console.Write(b);
        }

        // ------------------------------------------------------------------ façons de jouer
        static List<Quote> Offers(FactorySession g)
        {
            var l = new List<Quote>();
            for (int i = 0; i < g.n; i++) foreach (var k in new[] { Buy.Level, Buy.Speed, Buy.Fare }) l.Add(g.Offer(k, i));
            if (g.state.zones < g.site.zones.Length) l.Add(g.Offer(Buy.Zone, g.state.zones));
            l.Add(g.Offer(Buy.Parking, 0));
            return l.Where(q => !q.Max).ToList();
        }
        delegate Quote Choice(List<Quote> l, FactorySession g, Func<double> r);
        static Quote Cheapest(List<Quote> l) => l.OrderBy(q => q.cost).First();
        static readonly (string name, int pause, bool all, Choice pick)[] Styles =
        {
            // le moins cher d'abord, toutes les deux secondes
            ("actif", 2, false, (l, g, r) => Cheapest(l)),
            // agrandit d'abord la station la plus lente
            ("stratege", 2, false, (l, g, r) => { int b = g.Bottleneck; return l.Find(q => q.index == b && q.kind == Buy.Level) ?? l.Find(q => q.index == b && q.kind == Buy.Speed) ?? Cheapest(l); }),
            // tarif avant tout
            ("avide", 2, false, (l, g, r) => l.OrderBy(q => q.kind == Buy.Fare ? 0 : 1).ThenBy(q => q.cost).First()),
            // regarde son usine toutes les 45 secondes et achète tout ce qu'il peut
            ("distrait", 45, true, (l, g, r) => Cheapest(l)),
            // au hasard
            ("maladroit", 3, false, (l, g, r) => l[(int)Math.Floor(r() * l.Count)])
        };
        sealed class Report { public string name; public double first = -1, sec10, sec, end = -1, income10, note; public long income; public int early, secA, buys; public long sold, lost; public List<double> zones = new List<double> { 0 }; }

        static double Fixed(double v, int digits) => (double)Math.Round(decimal.Parse(v.ToString("F22", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture), digits, MidpointRounding.AwayFromZero)   /* toFixed : valeur exacte, égalité vers le haut */;
        static Report PlayAs(int style, int hours)
        {
            var (name, pause, all, pick) = Styles[style];
            var g = new FactorySession(Site.Create(), null); long start = g.Tick, lastPossible = g.Tick; var b = new Report { name = name };
            long seed = 7; int n = 0;
            double R() => (seed = seed * 48271 % 2147483647) / 2147483647.0;
            double Min() => (g.Tick - start) / 60.0 / Hz;
            while (Min() < hours * 60)
            {
                g.Step();
                if (g.Tick % 15 == 0)
                {
                    var l = Offers(g);
                    if (l.Count == 0) { b.end = Min(); break; }
                    if (l.Any(q => q.Available)) lastPossible = g.Tick;
                    double sec = (g.Tick - lastPossible) / (double)Hz;
                    if (Min() < 10) b.sec10 = Math.Max(b.sec10, sec);
                    if (sec > b.sec) { b.sec = sec; b.secA = (int)Js.Round(Min()); }
                }
                if (g.Tick % (pause * Hz) != 0) continue;
                for (int k = 0; k < (all ? 20 : 1); k++)
                {
                    var l = Offers(g).Where(q => q.Available).ToList();
                    if (l.Count == 0) break;
                    var q = pick(l, g, R);
                    if (!g.Purchase(q)) throw new InvalidOperationException("achat proposé puis refusé");
                    n++;
                    if (b.first < 0) b.first = Min() * 60;
                    if (Min() <= 3) b.early++;
                    if (q.kind == Buy.Zone) b.zones.Add(Fixed(Min(), 1));
                }
                if (n > 0 && Min() >= 10 && b.income10 == 0) b.income10 = Js.Round(g.IncomePerMinute);
            }
            for (int i = 0; i < 300 * Hz; i++) g.Step();
            b.buys = n; b.income = (long)Js.Round(g.IncomePerMinute); b.note = Fixed(g.state.rating * 5, 2); b.sold = g.state.served; b.lost = g.state.lost;
            b.sec = Js.Round(b.sec); b.sec10 = Js.Round(b.sec10); b.first = Js.Round(b.first); b.end = Js.Round(b.end);
            return b;
        }

        public static int Judge()
        {
            var all = Enumerable.Range(0, Styles.Length).Select(i => PlayAs(i, 9)).ToList(); var d = new List<string>(); var a = all[0];
            foreach (var b in all)
                Console.WriteLine(FormattableString.Invariant($"{{\"profil\":\"{b.name}\",\"premier\":{b.first},\"achats3\":{b.early},\"zones\":[{string.Join(",", b.zones.Select(z => z.ToString(CultureInfo.InvariantCulture)))}],\"sec10\":{b.sec10},\"sec\":{b.sec},\"secA\":{b.secA},\"fin\":{b.end},\"revenu10\":{b.income10},\"achats\":{b.buys},\"revenuFin\":{b.income},\"note\":{b.note},\"ventes\":{b.sold},\"perdus\":{b.lost}}}"));
            foreach (var b in all)
            {
                if (b.end < 0) d.Add($"{b.name} : la partie ne se termine pas");
                if (b.name != "distrait" && b.first > 20) d.Add($"{b.name} : premier achat à {b.first} s");
                if (b.sec10 > 90 * (b.name == "maladroit" ? 1.6 : 1)) d.Add($"{b.name} : {b.sec10} s sans achat possible dans les dix premières minutes");
                if (b.sec > 210) d.Add($"{b.name} : {b.sec} s sans achat possible vers {b.secA} min");
            }
            if (a.early < 8) d.Add($"seulement {a.early} achats en trois minutes");
            if (a.zones.Count < 2 || a.zones[1] < 3 || a.zones[1] > 25) d.Add("deuxième zone hors du créneau");
            if (a.end / 60 < 1.5 || a.end / 60 > 6) d.Add($"progression complète en {a.end / 60:F1} h");
            var ends = all.Select(b => b.end).Where(x => x > 0).ToList();
            if (ends.Max() / ends.Min() > 1.5) d.Add($"un style de jeu va {ends.Max() / ends.Min():F1} fois plus vite qu'un autre");
            if (a.note < 3.2 || a.note > 5) d.Add($"satisfaction finale de {a.note} étoiles");
            Console.WriteLine(d.Count > 0 ? "DÉFAUTS\n- " + string.Join("\n- ", d) : "Économie validée : toutes les règles du dépôt sont respectées.");
            return d.Count > 0 ? 1 : 0;
        }
    }
}
