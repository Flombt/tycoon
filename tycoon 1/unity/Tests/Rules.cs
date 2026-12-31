// Port de tests/rules.js : mêmes groupes, mêmes contrôles.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Usine.Tests
{
    static class Rules
    {
        const int Hz = FactorySession.Hz;
        static readonly SiteSpec Plant = Site.Create();
        static string only;
        static int done, failed;

        static void Ok(bool v, string what) { done++; if (!v) { failed++; Console.WriteLine("  ÉCHEC · " + what); } }
        static void Group(string name, Action f)
        {
            if (only != null && only != name) return;
            int before = failed, n = done; var t = Stopwatch.StartNew();
            f();
            Console.WriteLine((failed == before ? "ok     " : "RATÉ   ") + name.PadRight(12) + (done - n) + " contrôles, " + t.ElapsedMilliseconds + " ms");
        }
        static void Run(FactorySession g, double s) { for (long i = (long)Js.Round(s * Hz); i > 0; i--) g.Step(); }
        static bool Refused(Action f) { try { f(); return false; } catch (Exception) { return true; } }
        static bool Buys(FactorySession g, Buy k, int i) => g.Purchase(g.Offer(k, i));
        static FactorySession New(bool unlimited = false, bool cold = false) => new FactorySession(Plant, null, unlimited, cold);
        static FactorySession Open(string t, bool unlimited = false) => new FactorySession(Plant, FactoryState.Read(t), unlimited);
        // Joue vite : tout ce qui est achetable le devient, dans l'ordre de la chaîne.
        internal static void Play(FactorySession g, double minutes)
        {
            for (int s = 0; s < minutes * 60; s++)
            {
                Run(g, 1);
                Buys(g, Buy.Zone, g.state.zones); Buys(g, Buy.Parking, 0);
                for (int i = 0; i < g.n; i++) foreach (var k in new[] { Buy.Level, Buy.Speed, Buy.Fare }) Buys(g, k, i);
            }
        }

        // Deux rectangles orientés se touchent-ils ? (axes séparateurs)
        const double L = 2.1, W = 1.05;
        static bool Touch(Placement a, Placement b)
        {
            double dx = b.x - a.x, dz = b.z - a.z;
            if (dx * dx + dz * dz > L * L + W * W) return false;
            foreach (var (ux, uz) in new[] { (a.dx, a.dz), (-a.dz, a.dx), (b.dx, b.dz), (-b.dz, b.dx) })
            {
                double R(Placement p) => Math.Abs(p.dx * ux + p.dz * uz) * L / 2 + Math.Abs(-p.dz * ux + p.dx * uz) * W / 2;
                if (Math.Abs(dx * ux + dz * uz) > R(a) + R(b) - .06) return false;
            }
            return true;
        }
        static void Contacts(FactorySession g, int seconds, Dictionary<string, int> seen)
        {
            string Name(Car c) => c.phase + ">" + c.goal + (c.phase == CarPhase.Flow ? "<" + c.from : "");
            for (int i = 0; i < seconds * Hz; i++)
            {
                g.Step();
                if (i % 5 != 0) continue;
                var p = g.state.cars.Select(c => (at: g.PlaceCar(c, 1), c)).OrderBy(q => q.at.x).ToArray();
                for (int j = 0; j < p.Length; j++)
                    for (int k = j + 1; k < p.Length && p[k].at.x - p[j].at.x < 2.6; k++)
                        if (Touch(p[j].at, p[k].at))
                        {
                            string key = string.Join(" / ", new[] { Name(p[j].c), Name(p[k].c) }.OrderBy(x => x, StringComparer.Ordinal)) + $" vers {p[j].at.x:F1}, {p[j].at.z:F1}";
                            seen[key] = seen.TryGetValue(key, out int n) ? n + 1 : 1;
                        }
            }
        }

        public static int Run(string group)
        {
            only = group;
            Group("contact", () =>
            {
                var seen = new Dictionary<string, int>();
                var g = New(unlimited: true);
                Play(g, 3); Contacts(g, 120, seen);
                Contacts(FactorySession.Complete(Plant), 180, seen);
                Contacts(New(), 180, seen);
                // Chaîne partielle : chaque étape de l'histoire a son propre chemin vers le parc.
                for (int n = 2; n <= 9; n++)
                {
                    var h = New(unlimited: true, cold: true);
                    h.state.zones = 5;
                    for (int i = 0; i < h.n; i++) h.state.facilities[i].level = i < n ? 1 + i % 3 : i == h.shop ? 3 : 0;
                    h.state.parkingLevel = 5; Run(h, 60); Contacts(h, 60, seen);
                }
                foreach (var v in seen) Console.WriteLine("   " + v.Value + " fois  " + v.Key);
                Ok(seen.Count == 0, seen.Count + " sortes de contact entre voitures");
            });

            Group("debit", () =>
            {
                var g = FactorySession.Complete(Plant); long before = g.state.served;
                Run(g, 600);
                Ok(g.state.served - before > 200, "usine finie : " + (g.state.served - before) + " ventes en dix minutes");
                var h = New(); Run(h, 1800);
                Ok(h.state.served > 120, "usine neuve laissée seule : " + h.state.served + " ventes en trente minutes");
                Ok(h.state.cars.Count < 40, "pas de voitures accumulées : " + h.state.cars.Count);
            });

            // Une voiture ou une file en attente n'arrête jamais les autres : quatre tirages de l'usine finie.
            Group("blocages", () =>
            {
                foreach (uint seed in new uint[] { 2463534242, 12345, 987654321, 777 })
                {
                    var g = FactorySession.Complete(Plant); var seen = new Dictionary<long, int>(); int handing = 0, late = 0, thin = 0, starts = 0; long sale = g.Tick, gap = 0, before = g.state.served;
                    g.state.seed = seed;
                    g.Raised += e =>
                    {
                        if (e.kind == Happening.Started) { starts++; if (g.Active(g.batch) < g.Slots(g.batch) && g.Waiting(g.batch) >= g.Slots(g.batch)) thin++; }
                        if (e.kind == Happening.Sale) { gap = Math.Max(gap, g.Tick - sale); sale = g.Tick; }
                    };
                    for (int i = 0; i < 600 * Hz; i++)
                    {
                        g.Step();
                        if (g.outs.Count > 0 && g.outs[0].phase == CarPhase.Hand && g.outs[0].until == 0) handing++;
                        foreach (var c in g.state.cars) if (c.phase == CarPhase.Sold) { int n = seen[c.id] = (seen.TryGetValue(c.id, out int m) ? m : 0) + 1; late = Math.Max(late, n); }
                    }
                    Ok(handing / Hz < 30, $"tirage {seed} : remise des clés arrêtée {handing / Hz} s en dix minutes");
                    Ok(late < 25 * Hz, $"tirage {seed} : une voiture vendue attend {late / Hz} s sur sa place");
                    Ok(starts > 15 && thin == 0, $"tirage {seed} : {thin} départs presque vides sur {starts}");
                    Ok(gap < 15 * Hz && g.state.served - before > 200, $"tirage {seed} : {g.state.served - before} ventes, {gap / Hz} s au plus sans vente");
                }
            });

            // À pied, personne ne traverse personne : quatre tirages de l'usine finie, une usine neuve, deux usines en pleine croissance.
            Group("croisements", () =>
            {
                long Measure(FactorySession g, int seconds, string what)
                {
                    var seen = new HashSet<string>(); int mixed = 0; long before = g.state.served;
                    for (int i = 0; i < seconds * Hz; i++)
                    {
                        g.Step();
                        var p = g.state.clients.Select(v => (at: g.PlaceClient(v, 1), v)).Where(q => q.at.ok).OrderBy(q => q.at.x).ToArray(); bool touch = false;
                        for (int j = 0; j < p.Length; j++) for (int k = j + 1; k < p.Length && p[k].at.x - p[j].at.x < .45; k++)
                            if (Js.Hypot(p[k].at.x - p[j].at.x, p[k].at.z - p[j].at.z) < .45) { touch = true; seen.Add(p[j].v.phase + " / " + p[k].v.phase); }
                        if (touch) mixed++;
                    }
                    Ok(mixed == 0, $"{what} : deux clients confondus {100.0 * mixed / seconds / Hz:F1} % du temps ({string.Join(", ", seen)})");
                    return g.state.served - before;
                }
                foreach (uint seed in new uint[] { 2463534242, 12345, 987654321, 777 }) { var g = FactorySession.Complete(Plant); g.state.seed = seed; long v = Measure(g, 600, "tirage " + seed); Ok(v > 260, $"tirage {seed} : personne n'est ralenti, {v} ventes"); }
                Measure(New(), 600, "usine neuve");
                foreach (int m in new[] { 2, 3 }) { var g = New(unlimited: true); Play(g, m); Measure(g, 300, "usine à " + m + " min"); }
                // Le car dépose ses clients à travers le trottoir du retour.
                var h = New(unlimited: true); Play(h, 2); h.state.wallet.queue = 50; Measure(h, 300, "car de cinquante");
            });

            // Des travaux finis attendent que le bâtiment se vide : jamais 100 % avant l'ouverture, et on dit ce qu'on attend.
            Group("travaux", () =>
            {
                var g = New(unlimited: true); var said = new HashSet<string>(); int full = 0, mute = 0, early = 0, park = 0; var opened = new HashSet<int>(); g.Raised += e => { if (e.kind == Happening.Opened) opened.Add(e.index); };
                for (int s = 0; s < 360 * Hz; s++)
                {
                    g.Step();
                    if (g.state.parkingAt != 0 && g.ParkingProgress > .99) park++;
                    for (int i = 0; i < g.n; i++)
                    {
                        string word = g.WaitingFor(i);
                        if (!g.Building(i)) { if (word != "") early++; continue; }
                        bool over = g.Tick >= g.state.facilities[i].finishAt;
                        if (g.BuildProgress(i) > .99) full++;
                        if (over && word == "") mute++; if (!over && word != "") early++; if (word != "") said.Add(word);
                    }
                    if (s % Hz == 0) { Buys(g, Buy.Zone, g.state.zones); Buys(g, Buy.Parking, 0); for (int i = 0; i < g.n; i++) Buys(g, Buy.Level, i); }
                }
                Ok(full == 0 && park == 0, $"jauge pleine avant l'ouverture : {full} pas, parc {park}");
                Ok(mute == 0 && early == 0, $"attente sans explication : {mute} pas, expliquée trop tôt : {early}");
                Ok(said.Contains("Derniers clients") && (said.Contains("Dernière voiture") || said.Contains("Voie occupée")), "raisons vues : " + string.Join(", ", said));
                Ok(opened.Count == g.n + 1 && Enumerable.Range(0, g.n).All(i => g.Level(i) == Plant.facilities[i].slots.Length), "chaque niveau redevient achetable jusqu'au dernier");
                var h = FactorySession.Complete(Plant); var f = h.state.facilities[h.batch]; f.level = 4; Buys(h, Buy.Level, h.batch); string last = "";
                for (int i = 0; i < 120 * Hz && f.finishAt != 0; i++) { h.Step(); string word = h.WaitingFor(h.batch); if (word != "") last = word; }
                Ok(f.level == 5 && last == "Fin du tour", "la piste finit son tour : " + last);
            });

            // Un premier achat n'en rend pas d'un coup une dizaine d'autres possibles.
            Group("premiers", () =>
            {
                var g = New();
                int Choices() { int k = 0; for (int i = 0; i < g.n; i++) foreach (var b in new[] { Buy.Level, Buy.Speed, Buy.Fare }) if (g.Offer(b, i).Available) k++; return k + (g.Offer(Buy.Zone, 1).Available ? 1 : 0) + (g.Offer(Buy.Parking, 0).Available ? 1 : 0); }
                int before = Choices(); Buys(g, Buy.Level, 0); int after = Choices();
                Ok(before <= 8 && after <= 5 && after > 0, $"{before} achats possibles au départ, {after} après le premier");
            });

            Group("achats", () =>
            {
                var g = New(); g.state.coins = 1000;
                var q = g.Offer(Buy.Level, 0); long before = g.Coins;
                Ok(g.Purchase(q) && !g.Purchase(q), "un double appui ne paie qu'une fois");
                Ok(g.Coins == before - q.cost, "le prix payé est le prix affiché");
                Ok(g.state.facilities[0].level == 1, "le niveau change à la fin des travaux");
                Run(g, 40); Ok(g.state.facilities[0].level == 2, "les travaux finissent");
                Ok(!g.Offer(Buy.Level, 2).Available && g.Offer(Buy.Level, 2).reason == "Terrain à acheter", "terrain requis");
                Ok(!g.Offer(Buy.Zone, 2).Available, "les terrains se suivent");
                g.state.coins = 0; Ok(g.Offer(Buy.Speed, 0).reason == "Solde insuffisant", "solde insuffisant");
                var old = g.Offer(Buy.Speed, 0); g.state.coins = 1000000;
                Ok(!g.Purchase(old), "un devis refusé reste refusé");
                // Toute l'usine peut être achetée, jusqu'au bout.
                var h = New(unlimited: true); Play(h, 6);
                Ok(h.state.zones == 5 && h.state.parkingLevel == 10, "terrains et parc complets");
                for (int i = 0; i < h.n; i++) Ok(h.Offer(Buy.Level, i).Max && h.Offer(Buy.Speed, i).Max && h.Offer(Buy.Fare, i).Max, h.state.facilities[i].id + " au maximum");
                // Chaque axe améliore le chiffre qu'il annonce.
                for (int i = 0; i < h.n; i++)
                {
                    var p = Plant.facilities[i];
                    for (int l = 1; l < p.slots.Length; l++) Ok(h.Look(i, l + 1, 1, 1).perMinute > h.Look(i, l, 1, 1).perMinute && h.Look(i, l + 1, 1, 1).fare > h.Look(i, l, 1, 1).fare, p.id + " niveau " + l);
                    for (int l = 1; l <= p.speedCosts.Length; l++) Ok(h.Look(i, 3, l + 1, 1).perMinute > h.Look(i, 3, l, 1).perMinute, p.id + " équipe " + l);
                    for (int l = 1; l <= p.fareCosts.Length; l++) Ok(h.Look(i, 1, 1, l + 1).fare > h.Look(i, 1, 1, l).fare, p.id + " qualité " + l);
                }
            });

            Group("reprise", () =>
            {
                var g = New(unlimited: true);
                foreach (double m in new[] { 0, .5, 1, 2, 4, 6 })
                {
                    Play(g, m); Run(g, 7.3);
                    string text = g.Serialize(); FactorySession a = Open(text, true), b = Open(text, true);
                    Run(a, 90); Run(b, 90); Run(g, 90);
                    Ok(a.Serialize() == b.Serialize(), "deux reprises identiques à " + m);
                    Ok(a.Serialize() == g.Serialize(), "la reprise suit la partie d'origine à " + m);
                }
                string saved = g.Serialize();
                void Broken(string what, Action<JsonObject> f)
                {
                    var o = (JsonObject)Json.Parse(saved); f(o);
                    string t = Write(o);
                    Ok(Refused(() => Open(t)), "sauvegarde refusée · " + what);
                }
                Ok_(!Refused(() => Open(Write(Json.Parse(saved)))));
                Broken("solde négatif", x => x["coins"] = -1.0);
                Broken("autre version", x => x["schema"] = 2.0);
                Broken("bâtiment absent", x => { var l = x.List("facilities"); l.RemoveAt(l.Count - 1); });
                Broken("terrain inconnu", x => x["zones"] = 9.0);
                Broken("joyaux", x => x.Object("wallet")["gems"] = 1.5);
                Broken("place double", x => { var c = x.List("cars").Cast<JsonObject>().Where(v => v.Text("phase") == "stock").ToArray(); c[1]["slot"] = c[0]["slot"]; });
            });

            // Une partie enregistrée avant la mise à jour du 30 décembre 2026 s'ouvre et continue.
            Group("ancienne", () =>
            {
                string dir = Environment.CurrentDirectory; while (dir != null && !System.IO.File.Exists(dir + "/tests/partie-du-30-decembre.json")) dir = System.IO.Path.GetDirectoryName(dir);
                string text = System.IO.File.ReadAllText(dir + "/tests/partie-du-30-decembre.json"); var old = FactoryState.Read(text); var g = Open(text);
                Ok(g.state.coins == old.coins && g.state.tick == old.tick && g.state.cars.Count == old.cars.Count, "même partie");
                Ok(g.state.facilities.Zip(old.facilities, (a, b) => a.level == b.level && a.speed == b.speed && a.fare == b.fare).All(x => x), "mêmes niveaux");
                long served = old.served; Run(g, 300);
                Ok(g.state.served > served + 20, $"elle continue : {g.state.served - served} ventes en cinq minutes");
                // Celle du 31 décembre a cinq clients en route vers leur voiture et un bonus en cours.
                string late = System.IO.File.ReadAllText(dir + "/tests/partie-du-31-decembre.json"); var a = FactoryState.Read(late); var h = Open(late, true);
                Ok(h.state.coins == a.coins && h.state.clients.Count == a.clients.Count && h.BoostLeft == a.boostThrough - a.tick, "même partie du 31, bonus compris");
                long sold = a.served; Run(h, 300); Ok(h.state.served > sold + 100, $"elle continue : {h.state.served - sold} ventes en cinq minutes");
            });
            Group("sauvegarde", () =>
            {
                var disk = new MemoryDisk(); FactorySession Load(string t) => Open(t); RevisionStore Fresh() => new RevisionStore("jeu", disk);
                var r = Fresh(); Ok(r.Load(Load) == null, "aucune partie au départ");
                Ok(Refused(() => Fresh().Save("{}")), "écrire avant de lire est interdit");
                var g = New(); r.Save(g.Serialize()); g.state.coins = 777; r.Save(g.Serialize()); g.state.coins = 888; r.Save(g.Serialize());
                Ok(Fresh().Load(Load).Coins == 888, "la révision la plus récente gagne");
                string k = r.Slot(r.active), raw = disk.Get(k); disk.Set(k, raw.Substring(0, raw.Length >> 1));
                r = Fresh(); Ok(r.Load(Load).Coins == 777 && r.Recovered, "écriture coupée : la précédente revient");
                disk.Set(r.Slot(0), "x"); disk.Set(r.Slot(1), "y");
                Ok(Refused(() => Fresh().Load(Load)), "deux fichiers illisibles : on prévient, on n'efface pas");
                Ok(disk.Get(r.Slot(0)) == "x", "fichiers conservés");
                r.Clear(); Ok(Fresh().Load(Load) == null, "réinitialisation");
            });

            Group("absence", () =>
            {
                var start = New(); Run(start, 600);
                const long t0 = 1800000000; double rev = start.OrdinaryIncome;
                start.MarkTime(t0);
                (FactorySession g, long c, long gain) Back(int min) { var g = Open(start.Serialize()); long before = g.Coins, c = g.CreditAbsence(t0 + min * 60); return (g, c, g.Coins - before); }
                Ok(Back(0).c == 0, "0 min : rien");
                foreach (int m in new[] { 29, 30, 120 }) { var r = Back(m); long v = (long)Math.Floor(rev / 60 * m * 60 * .2); Ok(Math.Abs(r.c - v) <= 1 && r.gain == r.c, m + " min : " + r.c + " attendu " + v); }
                Ok(Back(29).g.state.wallet.baseCash == 0 && Back(30).g.state.wallet.baseCash > 0, "écran de retour dès 30 min");
                Ok(Back(480).c == Back(120).c, "plafond de deux heures");
                var past = Back(-60).g; Ok(past.Coins == start.Coins && past.state.lastUtc == t0, "horloge reculée : aucun gain");
                var s = Back(120).g; var w = s.state.wallet; long cash = w.baseCash, had = s.Coins, ticket = w.ticket; w.gems = 100;
                Ok(w.TriplePrice == 50, "×3 à 50 joyaux après deux heures : " + w.TriplePrice);
                Ok(!Wallet.Transact(s, (x, c) => x.Collect(ticket + 1, 2, c), () => true), "ticket périmé refusé");
                Ok(!Wallet.Transact(s, (x, c) => x.Collect(ticket, 3, c), () => false) && s.Coins == had && s.state.wallet.gems == 100, "écriture échouée : rien ne change");
                Ok(Wallet.Transact(s, (x, c) => x.Collect(ticket, 3, c), () => true) && s.Coins == had + 2 * cash && s.state.wallet.gems == 50, "×3 ajoute deux fois la base");
                Ok(!Wallet.Transact(s, (x, c) => x.Collect(ticket, 2, c), () => true), "une seule collecte");
            });

            Group("joyaux", () =>
            {
                var w = new Wallet(); const long t = 20000L * 86400;
                Ok(w.gems == 10 && !w.GiftReady, "dix joyaux au départ");
                for (int i = 0; i < 299; i++) w.PlayedSecond(t + i);
                Ok(!w.GiftReady && w.GiftLeft == 1, "pas avant 300 s");
                w.PlayedSecond(t + 299); Ok(w.GiftReady && w.ClaimGift() && w.gems == 15 && !w.ClaimGift(), "un cadeau par jour");
                for (int i = 0; i < 400; i++) w.PlayedSecond(t - 86400 + i);
                Ok(!w.GiftReady, "horloge reculée");
                for (int i = 0; i < 300; i++) w.PlayedSecond(t + 86400 + i);
                Ok(w.GiftReady, "le lendemain");
                Ok(w.Exchange(0, 50, 100) == null && w.gems == 15, "échange trop cher");
                w.gems = 70; Ok(w.Exchange(1, 50, 100) == 1600 && w.gems == 0, "30 min de revenu contre 70");
            });

            Group("offres", () =>
            {
                var w = new Wallet();
                for (int i = 0; i < 24; i++) w.MapSecond(60, true, true);
                Ok(w.offer == "prime" && w.offerCash == 90, "première prime à 24 s");
                Ok(w.Redeem("prime", w.shownAt + 1, 0) == null && w.Redeem("prime", w.shownAt, 10) == 100 && w.offer == null, "une prime ne se prend qu'une fois");
                for (int i = 24; i < 180; i++) w.MapSecond(60, true, true);
                Ok(w.offer == "coach", "car à 180 s : " + w.offer);
                for (int i = 0; i < 75; i++) w.MapSecond(60, true, true);
                Ok(w.offer == null, "l'offre s'en va seule");
                var q = new Wallet { quiet = true }; for (int i = 0; i < 900; i++) q.MapSecond(60, true, true);
                Ok(q.offer == null, "offres masquées");
                var g = New(); Run(g, 200); g.state.wallet.queue = 50;
                var seen = new HashSet<long>(); for (int i = 0; i < 900 * Hz; i++) { g.Step(); foreach (var v in g.state.clients) if (v.coach) seen.Add(v.id); }
                Ok(seen.Count == 50 && g.CoachAvailable, "cinquante clients descendent, le car repart : " + seen.Count);
            });

            Group("boost", () =>
            {
                var g = New(); g.state.coins = 1000;
                var q = g.QuoteBoost(); Ok(q.price == 350, "35 % du solde"); Ok(g.BuyBoost(q) && !g.BuyBoost(q) && g.Coins == 650, "un seul achat");
                Run(g, 1800); Ok(g.BoostLeft == 0, "trente minutes");
                g.state.coins = 100; Ok(!g.CanBoost(g.QuoteBoost()), "minimum 150");
                // Recommencer l'usine garde ce qui reste du bonus acheté ; la mise en place n'en consomme pas.
                var h = New(); h.state.coins = 1000; h.BuyBoost(h.QuoteBoost()); Run(h, 300); h.state.wallet.gems = 21;
                long left = h.BoostLeft; var r = FactorySession.Restart(Plant, h);
                Ok(left == 1500 * Hz && r.BoostLeft == left && r.state.wallet.gems == 21 && r.Coins == Plant.startingCoins && r.state.served == 0, $"recommencer : {r.BoostLeft / Hz} s de bonus sur {left / Hz}");
                Run(r, 1500); Ok(r.BoostLeft == 0 && FactorySession.Restart(Plant, r).BoostLeft == 0, "il finit à l'heure, et rien n'apparaît sans bonus");
            });

            Group("millesime", () =>
            {
                var g = New(unlimited: true);
                Ok(!g.StartSeason(), "pas avant la fin");
                Play(g, 6); g.state.wallet.gems = 33;
                g.BuyBoost(g.QuoteBoost()); Run(g, 300); long left = g.BoostLeft, v = g.state.served; var said = new List<Happening>(); g.Raised += e => said.Add(e.kind);
                Ok(g.CanStartSeason && g.StartSeason(), "nouveau millésime");
                Ok(left == 1500 * Hz && g.BoostLeft == left, $"bonus gardé : {g.BoostLeft / Hz} s sur {left / Hz}");
                Ok(said.Count == 1 && said[0] == Happening.Season, "la mise en place est silencieuse : " + string.Join(", ", said));
                Ok(g.state.season == 1 && g.state.zones == 1 && g.state.wallet.gems == 33 && g.state.served == v, "joyaux et historique gardés");
                Ok(g.Income(100) == 150, "+50 % de revenu"); Ok(g.Offer(Buy.Zone, 1).cost > Plant.zones[1].cost, "prix relevés");
                Run(g, 300); Open(g.Serialize()); Ok(!FactorySession.Complete(Plant).StartSeason(), "jamais depuis la démonstration");
            });

            Console.WriteLine(failed > 0 ? $"\n{failed} échec(s) sur {done} contrôles." : $"\n{done} contrôles réussis.");
            return failed > 0 ? 1 : 0;
        }

        // Garde-fou du test lui-même, hors compte : la sauvegarde intacte doit s'ouvrir, sinon les refus ne prouvent rien.
        static void Ok_(bool v) { if (!v) { failed++; Console.WriteLine("  ÉCHEC · la sauvegarde intacte ne se rouvre pas"); } }

        internal static string Write(object o)
        {
            var w = new JsonWriter(); Put(w, o); return w.ToString();
        }
        static void Put(JsonWriter w, object o)
        {
            switch (o)
            {
                case JsonObject m: w.Open('{'); foreach (var p in m) { w.Key(p.Key); Put(w, p.Value); } w.Close('}'); break;
                case List<object> l: w.Open('['); foreach (var v in l) Put(w, v); w.Close(']'); break;
                case double d: w.Num(d); break;
                case bool b: w.Bool(b); break;
                default: w.Text(o as string); break;
            }
        }
    }
}
