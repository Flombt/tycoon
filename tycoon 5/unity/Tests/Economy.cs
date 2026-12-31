// Le vrai moteur est joué en entier par plusieurs profils. Équivalent de tests/economy.js : même texte, mêmes bornes.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Orbitri.Tests
{
    static class Economy
    {
        sealed class Profile { public string Name, How; public int Every, Hand; }
        static readonly Profile[] Profiles =
        {
            new Profile { Name = "actif", Every = 1, Hand = 25, How = "cheap" }, new Profile { Name = "passif", Every = 5, Hand = 0, How = "cheap" },
            new Profile { Name = "distrait", Every = 45, Hand = 0, How = "cheap" }, new Profile { Name = "hasard", Every = 3, Hand = 5, How = "random" },
            new Profile { Name = "gourmand", Every = 2, Hand = 10, How = "dear" },
        };
        sealed class Report
        {
            public int First, Buys, Buys3, Dry10, Dry, DryAt; public long Inc10, IncEnd, Sorted, Burnt; public double End, Clean; public int Finds;
            public List<double> Zones = new List<double>(), Lines = new List<double>(), Lost; public List<long> Log = new List<long>(); public List<double> Use;
        }
        // toFixed de JavaScript : valeur exacte, moitié arrondie vers le haut
        static string F(double v, int n) => Math.Round(decimal.Parse(v.ToString("F20", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture), n, MidpointRounding.AwayFromZero).ToString("F" + n, CultureInfo.InvariantCulture);
        static double Fix(double v) => double.Parse(F(v, 1), CultureInfo.InvariantCulture);
        static string Join(IEnumerable<double> v) => string.Join(",", v.Select(Js.Text));

        static Report Play(Profile p, int hours)
        {
            const int HZ = Site.HZ;
            var game = new Session(Site.Main);
            var r = new Report();
            int last = 0; long dice = 7;
            double Rnd() => (dice = dice * 16807 % 2147483647) / 2147483647.0;
            for (int sec = 1; sec < hours * 3600; sec++)
            {
                for (int k = 0; k < HZ; k++) game.Step();
                game.Events.Clear();
                if (p.Hand > 0 && sec % (int)Js.Round(60.0 / p.Hand) == 0)
                {
                    var it = game.State.Belt.Find(b => b.K != 0 && (b.F >= 0 || game.State.Lines[b.T].Level == 0));
                    if (it != null) game.Salvage(it.Id);
                }
                if (sec % p.Every == 0) for (int n = 0; n < 6; n++)
                {
                    var can = game.Best.OrderBy(q => q.Cost).ToList();      // tri stable, comme en JavaScript
                    if (can.Count == 0) break;
                    var fresh = can.Find(q => q.Kind == "zone" || q.Kind == "level" && q.Level == 0);
                    var pick = fresh ?? (p.How == "random" ? can[(int)Math.Floor(Rnd() * can.Count)] : p.How == "dear" ? can[can.Count - 1] : can[0]);
                    if (!game.Buy(pick)) throw new Exception("achat refusé");
                    r.Buys++; if (r.First == 0) r.First = sec;
                    if (sec <= 180) r.Buys3++;
                    int dry = sec - last; last = sec;
                    if (sec <= 600) r.Dry10 = Math.Max(r.Dry10, dry);
                    if (dry > r.Dry) { r.Dry = dry; r.DryAt = (int)Js.Round(sec / 60.0); }
                    if (pick.Kind == "zone") r.Zones.Add(Fix(sec / 60.0));
                    if (pick.Kind == "level" && pick.Level == 0) r.Lines.Add(Fix(sec / 60.0));
                }
                if (sec == 600) r.Inc10 = game.IncomePerMinute;
                if (sec % 900 == 0) r.Log.Add(game.IncomePerMinute);
                var s = game.State;
                if (game.Quote("zone").Reason == "max" && s.Lines.All(l => l.Level == 5 && l.Speed == 10 && l.Fare == 10) && s.Dock.Level == 10
                    && s.Scanner.Level == 5 && s.Scanner.Speed == 10 && s.Pad.Level == 5 && s.Pad.Fare == 10 && s.Burner.Level == 5) { r.End = sec / 60.0; break; }
            }
            for (int k = 0; k < 240 * HZ; k++) game.Step();
            r.IncEnd = game.IncomePerMinute; r.Clean = Js.Round(game.Clean * 100); r.Sorted = game.State.Sorted; r.Burnt = game.State.Burnt;
            r.Use = game.State.Lines.Select((l, i) => Js.Round(100 * game.Per(l.Sold) / game.LineRate(i))).ToList();
            r.Lost = game.State.Lines.Select(l => Fix(game.Per(l.Lost))).ToList();
            r.Finds = game.FindCount;
            return r;
        }

        public static int Run()
        {
            int bad = 0;
            void Fail(string m) { bad++; Console.WriteLine("  ✗ " + m); }
            var ends = new List<double>();
            foreach (var p in Profiles)
            {
                var r = Play(p, 9);
                string n = p.Name;
                Console.WriteLine($"{n} : fin {F(r.End / 60, 2)} h, {r.Buys} achats, 1er à {r.First} s, {r.Buys3} en 3 min, attente max {r.Dry10} s puis {r.Dry} s (min {r.DryAt}), revenu {r.Inc10} → {r.IncEnd}");
                Console.WriteLine($"   modules {Join(r.Zones)} min, lignes {Join(r.Lines)} min, occupation {Join(r.Use)} %, perdus {Join(r.Lost)}, propre {Js.Text(r.Clean)} %, triés {r.Sorted}, brûlés {r.Burnt}, trouvailles {r.Finds}");
                Console.WriteLine($"   revenu/min par quart d'heure : {string.Join(",", r.Log.Take(20))}");
                if (r.End == 0) Fail(n + " ne termine pas"); else ends.Add(r.End);
                double slow = n == "distrait" ? 1.6 : 1;
                if (n != "distrait" && r.First > 20) Fail($"{n} : premier achat à {r.First} s");
                if (r.Dry10 > 90 * slow) Fail($"{n} : {r.Dry10} s sans achat au début");
                if (r.Dry > (n == "actif" || n == "hasard" || n == "gourmand" ? 210 : 260)) Fail($"{n} : {r.Dry} s sans achat");
                if (n != "actif") continue;
                if (r.Buys3 < 8) Fail("moins de 8 achats en 3 min");
                if (r.Zones[0] < 3 || r.Zones[0] > 25) Fail("deuxième module à " + r.Zones[0] + " min");
                if (r.End < 90 || r.End > 360) Fail("durée " + r.End + " min");
                if (r.IncEnd > r.Inc10 * 80) Fail("revenus ×" + r.IncEnd / r.Inc10);
                for (int i = 0; i < r.Use.Count; i++) if (r.Use[i] < 22 || r.Use[i] > 97) Fail($"{Site.Main.Lines[i].Name} occupée à {r.Use[i]} %");
            }
            if (ends.Max() / ends.Min() > 1.8) Fail("écart entre profils ×" + F(ends.Max() / ends.Min(), 2));
            Console.WriteLine(bad > 0 ? $"\n{bad} défaut(s)" : "\nÉquilibre validé");
            return bad > 0 ? 1 : 0;
        }
    }
}
