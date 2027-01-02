// Portage de tests/rules.js : les mêmes contrôles, dans le même ordre.
using System;
using System.Collections.Generic;
using System.Linq;
using Thock;

static class Rules
{
    static int ok, ko;
    static void Check(string name, bool cond, object info = null) { if (cond) ok++; else { ko++; Console.WriteLine("ÉCHEC  " + name + (info == null ? "" : "  → " + info)); } }
    static Session Fresh(Action<State> over = null) { var st = Session.Fresh(7); over?.Invoke(st); return new Session(st); }
    static void Run(Session s, double sec) { for (int i = 0; i < sec * Site.HZ; i++) s.Step(); }
    sealed class Flat : IRandom { public double Next() => .99; public uint State => 1; }

    public static int Run()
    {
        // tracé
        Check("huit machines dans l’ordre du tapis", Session.stationAt.Select((d, i) => i == 0 || d > Session.stationAt[i - 1] + Site.EXIT_GAP).All(x => x));
        Check("la sortie finale reste sur le tapis", Session.stationAt[7] + Site.EXIT_GAP < Session.route.length);
        for (int i = 0; i < 8; i++) { var s = Site.STATIONS[i]; var p = Session.route.At(Session.stationAt[i]); Check("machine " + s.id + " sur une ligne droite", Math.Abs(p.x - s.x) < .1 && Math.Abs(Math.Sin(Session.route.Yaw(Session.stationAt[i]))) < .01); }

        // première minute
        { var s = Fresh(); double first = 0; for (int t = 0; t < 60 * Site.HZ && first == 0; t++) { s.Step(); if (s.state.run > 0) first = (double)t / Site.HZ; } Check("première vente en moins de 5 s", first > 0 && first < 5, first); }

        { var s = Fresh(); var q = s.Quote("station", 0); double r = s.Rate; Check("un achat est possible dès le départ", q.available && !s.Quote("station", 1).available); Check("il augmente les recettes et vide le solde", s.Buy(q) && s.Rate > r && s.state.coins == 0); }
        { var s = Fresh(o => o.run = Site.PRESTIGE.need); s.Prestige(); Check("une génération repart sans pièces", s.state.coins == 0); }

        // usine au maximum : quatre tirages, aucune ligne ne s'arrête
        for (int g = 1; g <= 4; g++)
        {
            var st = Session.Fresh((uint)(g * 977)); for (int i = 0; i < 8; i++) st.stations[i] = 400; st.cadence = Site.CADENCE.max; st.model = 5; st.halls = 3; var s = new Session(st); Run(s, 90);
            var sold = new int[3]; var last = new int[3]; int gap = 0; s.Drain(); for (int t = 0; t < 180 * Site.HZ; t++) { s.Step(); foreach (var e in s.Drain()) if (e.type == "sell") { int h = e.item.hall; if (last[h] > 0) gap = Math.Max(gap, t - last[h]); last[h] = t; sold[h]++; } }
            Check("trois lignes régulières au maximum, tirage " + g, sold.Min() > 0 && sold.Max() - sold.Min() <= 2 && (double)gap / Site.HZ < s.Period * 1.5, string.Join(",", sold) + " ; écart " + (double)gap / Site.HZ);
        }

        // débit réel = débit affiché
        foreach (Action<State> over in new Action<State>[] { _ => { }, o => { o.stations = new[] { 30, 20, 10, 5, 0, 0, 0, 0 }; o.cadence = 9; o.model = 2; o.halls = 2; }, o => { o.stations = new[] { 60, 50, 40, 30, 20, 10, 5, 2 }; o.cadence = 14; o.model = 5; o.halls = 3; } })
        {
            var s = Fresh(over); s.state.drone = 1e9; s.rng = new Flat();
            Run(s, 60); double a = s.state.coins; Run(s, 120);
            double real = (s.state.coins - a) / 120; Check("débit mesuré ≈ affiché", Math.Abs(real / s.Rate - 1) < .03, real + " / " + s.Rate);
            var same = s.items.Where(i => i.hall == 0 && i.landed).Select(i => i.s).OrderBy(x => x).ToArray(); double gap = 99; for (int i = 1; i < same.Length; i++) gap = Math.Min(gap, same[i] - same[i - 1]);
            Check("claviers jamais superposés", gap > 4.2, gap);
        }

        // achats
        { var s = Fresh(o => o.coins = 160); var q = s.Quote("station", 1); double left = 160 - Site.STATIONS[1].open; Check("achat", s.Buy(q) && s.state.coins == left); Check("double appui sans second débit", !s.Buy(q) && s.state.coins == left); }
        { var s = Fresh(o => o.coins = 59); Check("refus au centime près", !s.Buy(s.Quote("station", 1)) && s.state.coins == 59); }
        { var s = Fresh(o => o.coins = 1e9); Check("ordre des machines", !s.Quote("station", 3).available); var q = s.Quote("station", 0, 0); s.Buy(q); Check("achat maximum jamais à découvert", s.state.coins >= 0 && !s.Quote("station", 0).available, s.state.coins); }
        { var s = Fresh(o => o.coins = 1e30); while (s.Buy(s.Quote("model"))) { } while (s.Buy(s.Quote("halls"))) { } while (s.Buy(s.Quote("cadence"))) { } Check("plafonds", s.state.model == 5 && s.state.halls == 3 && s.state.cadence == Site.CADENCE.max); }
        { var s = Fresh(o => o.coins = 1e6); Run(s, 3); s.Buy(s.Quote("station", 1)); Run(s, 1); s.Buy(s.Quote("station", 2)); Run(s, 8); Check("la sortie rejoint la nouvelle machine", s.exit == s.ExitTarget()); }
        { var s = Fresh(); s.items.Clear(); var it = new Item { model = 0, parts = 1 }; s.state.stations[1] = 5; Check("pièce non posée = non payée", Math.Floor(s.ItemValue(it)) == 5, s.ItemValue(it)); }

        // frappe
        { var s = Fresh(); string w = s.Word; foreach (char c in w) s.Press(c); Check("mot terminé", s.state.stats.words == 1 && s.state.typed == 0 && s.Word != w); }
        { var s = Fresh(); s.Press('9'); Check("faute sans pénalité", s.state.typed == 0 && s.state.run > 0); }
        { var s = Fresh(); for (int i = 0; i < 130; i++) s.Press('\0'); Check("frénésie prête puis unique", s.StartFrenzy() && !s.StartFrenzy()); Run(s, 13); Check("frénésie finie", s.frenzy == 0); Check("combo retombé", s.combo == 0); }

        // dorés et drone
        { var s = Fresh(); s.Spawn(0); s.items[0].gold = true; int id = s.items[0].id; Check("doré une seule fois", s.CatchGold(id) && !s.CatchGold(id) && s.state.gems == 11); }
        { var s = Fresh(); Run(s, 51); Check("drone arrivé", s.droneLeft > 0); Check("drone ouvert une fois", s.OpenDrone() && !s.OpenDrone()); }

        // coffrets
        { var s = Fresh(o => o.gems = 9); Check("coffret refusé", s.OpenCrate() == null && s.state.gems == 9); }
        {
            var s = Fresh(o => o.gems = 2e5); var seen = new int[5]; int drought = 0, worst = 0;
            for (int i = 0; i < 20000; i++) { int r = s.OpenCrate().kit.r; seen[r]++; drought = r >= 3 ? 0 : drought + 1; worst = Math.Max(worst, drought); }
            Check("garantie légendaire", worst < Site.CRATE.pity, worst); Check("mythique proche de 1,5 %", Math.Abs(seen[4] / 2e4 - .015) < .004, string.Join(",", seen)); Check("somme des chances", Math.Abs(Site.RARITY.Sum(r => r.odds) - 1) < 1e-9);
        }

        // retour
        foreach (var (min, off) in new[] { (0, false), (29, false), (30, true), (60, true), (120, true), (480, true) })
        {
            var s = Fresh(o => o.seen = 1e12); var r = s.ReturnFrom(1e12 + min * 6e4); double exp = Math.Floor(s.Rate * 60 * Math.Min(min, 120) * .2);
            Check("retour " + min + " min", min > 0 ? r.@base == exp && r.triple != null == off : r == null); Check("retour non répété", s.ReturnFrom(1e12 + min * 6e4) == null);
        }
        { var s = Fresh(o => o.seen = 1e12); Check("horloge reculée", s.ReturnFrom(1e12 - 9e6) == null && s.state.seen == 1e12); }
        { var s = Fresh(o => { o.coins = 0; o.seen = 1e12; o.gems = 50; }); var r = s.ReturnFrom(1e12 + 72e5); Check("×3 une fois", s.TakeTriple() && !s.TakeTriple() && s.state.gems == 0 && s.state.coins == r.@base * 3); }

        // objectifs et génération
        { var s = Fresh(); Check("objectif non atteint", !s.Claim(0)); for (int i = 0; i < 30; i++) s.Press('\0'); Check("objectif une fois", s.Claim(0) && !s.Claim(0)); foreach (var g in Site.GOALS) Check("mesure " + g.metric, s.Metric(g.metric) >= 0); }
        { var s = Fresh(o => { o.run = Site.PRESTIGE.need; o.gems = 33; o.coins = 5; }); s.state.kits["miel"] = 2; int g = s.PlatesReady; Check("génération", g > 0 && s.Prestige() && s.state.plates == g && s.state.gems == 33 && s.state.kits["miel"] == 2 && s.state.stations[0] == 1 && s.state.coins == 0 && !s.Prestige()); }

        // bonus en cours, premier choix, étiquettes
        { var s = Fresh(o => { o.run = Site.PRESTIGE.need * 10; o.plates = 10; o.charge = 40; }); s.frenzy = 7.5; double b = s.PlateBonusNext; int n = s.PlatesReady; s.Prestige(); Check("la frénésie passe dans la nouvelle usine", s.frenzy == 7.5 && s.state.charge == 40, s.frenzy + " " + s.state.charge); Check("bonus annoncé = bonus obtenu", s.PlateBonus == b && s.state.plates == 10 + n, b); }
        { var s = Fresh(o => o.charge = 100); s.StartFrenzy(); Run(s, 4); double left = s.frenzy; var r = Session.Open(s.Serialize()); Check("la frénésie survit à la fermeture", left > 7 && r.frenzy == left, left + " " + r.frenzy); }
        { string body = Fresh().Serialize(); Check("ancienne sauvegarde sans frénésie", body.Contains(",\"frenzy\":0") && Session.Open(body.Replace(",\"frenzy\":0", "")).frenzy == 0); Check("durée de frénésie bornée", Session.Open(body.Replace("\"frenzy\":0", "\"frenzy\":1e9")).frenzy == Site.FRENZY.seconds); }
        { var s = Fresh(); int All() => Enumerable.Range(0, 8).Select(i => s.Quote("station", i)).Concat(new[] { s.Quote("model"), s.Quote("cadence"), s.Quote("halls") }).Count(q => q.available); int a = All(); s.Buy(s.Quote("station", 0)); Check("premier achat : un seul choix, puis rien de déverrouillé en bloc", a == 1 && All() == 0, a + " " + All()); }
        {
            var busy = new List<(double, double, double, double)> { (300, 10, 474, 60) }; double x = 280, y = 20, u = 100, v = 200; bool r = Num.Settle(ref x, ref y, 100, 50, 486, 549, busy), f = Num.Settle(ref u, ref v, 100, 50, 486, 549, busy); Check("étiquette écartée des compteurs au plus près", r && f && x == 280 && y == 66 && u == 100 && v == 200, x + " " + y);
            x = y = 0; u = v = 5; Check("étiquette sans place", !Num.Settle(ref x, ref y, 100, 50, 120, 60, new List<(double, double, double, double)>()) && !Num.Settle(ref u, ref v, 100, 40, 130, 60, new List<(double, double, double, double)> { (0, 0, 130, 60) }));
        }

        // partie neuve prête et vide, première vente, premier choix gagnant, arrivées sans arrêt
        {
            var s = new Session(Session.Fresh(7)); Check("partie neuve : rien sur le tapis, jauge vide, aucune recette", s.items.Count == 0 && s.halls[0] == 0 && s.state.total == 0 && s.state.active == 0, s.items.Count + " " + s.halls[0]);
            double land = 0; int sold = 0; for (int t = 1; t <= 180 * Site.HZ; t++) { s.Step(); foreach (var e in s.Drain()) { if (e.type == "part" && land == 0) land = (double)t / Site.HZ; if (e.type == "sell") sold++; } }
            Check("premier boîtier posé entre 1 et 5 s", land > 1 && land < 5, land); Check("ventes avant trois minutes sans achat ni frappe", sold > 20, sold);
            double Paid(int id) { var a = new Session(Session.Fresh(7)); bool done = false; for (int t = 0; t < 180 * Site.HZ; t++) { a.Step(); if (!done) { var q = a.Quote("station", id); if (q.available) { a.Buy(q); done = true; } } } return a.state.total; }
            Check("à trois minutes, chaque premier achat rapporte plus que rien", Paid(0) > s.state.total * 1.5 && Paid(1) > s.state.total * 1.5, s.state.total + " " + Paid(0) + " " + Paid(1));
        }
        { var s = Fresh(o => { o.active = 12; o.coins = 40; }); Check("une partie déjà commencée reprend telle quelle", s.halls[0] == 0.99 && s.state.coins == 40, s.halls[0]); }
        foreach (var (n, cad, halls) in new[] { (1, 0, 1), (3, 4, 1), (8, 14, 3) })
        {
            var s = Fresh(o => { o.cadence = cad; o.halls = halls; for (int i = 0; i < n; i++) o.stations[i] = 1; }); int last = 0, gap = 0; double old = 0;
            for (int t = 1; t <= 1800 * Site.HZ; t++) { s.Step(); foreach (var e in s.Drain()) { if (e.type == "spawn") { gap = Math.Max(gap, t - last); last = t; } if (e.type == "sell") old = Math.Max(old, e.item.age); } }
            Check("trente minutes sans arrêt des arrivées, " + n + " machine(s)", Math.Max(gap, 1800 * Site.HZ - last) / (double)Site.HZ < 5 && old < 45, gap + " " + old);
        }

        // sauvegarde
        {
            var b = new MemoryBox(); var st = new RevisionStore(b, "x"); Check("aucune partie", st.Load(Session.Open) == null);
            var s = Fresh(o => o.coins = 111); st.Save(s.Serialize()); s.state.coins = 222; st.Save(s.Serialize());
            Check("dernière révision", new RevisionStore(b, "x").Load(Session.Open).state.coins == 222);
            b.m["thock.x.b"] = b.m["thock.x.b"].Substring(0, b.m["thock.x.b"].Length - 9); var r = new RevisionStore(b, "x"); Check("copie de secours", r.Load(Session.Open).state.coins == 111 && r.recovered);
            var other = new RevisionStore(b, "x"); other.Load(Session.Open); other.Save(s.Serialize()); Check("autre onglet jamais écrasé", r.Save(s.Serialize()) == false);
        }

        // textes
        Check("nombres", Num.Coins(1234567) == "1,23 M" && Num.Coins(100) == "100" && Num.Coins(12345) == "12\u202f345" && Num.Coins(200e6) == "200 M" && Num.Coins(10e6) == "10 M", Num.Coins(1234567) + " " + Num.Coins(200e6) + " " + Num.Coins(10e6));
        Check("mots en lettres simples", Site.WORDS.All(w => w.All(c => c >= 'A' && c <= 'Z')));
        int web = ok + ko;

        // propres au portage : fichiers sur le disque, reprise complète d'une partie, sauvegarde venue du web
        {
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "thock-" + Guid.NewGuid().ToString("N"));
            try
            {
                var s = Fresh(o => { o.coins = 1.5e16; o.giftDay = "2026-12-30"; o.kits["miel"] = 3; o.goals.Add(4); o.stats.keys = 12; o.drone = 12.345678901234; });
                var st = new RevisionStore(new FileBox(dir), "partie"); st.Load(Session.Open); st.Save(s.Serialize()); st.Save(s.Serialize());
                var back = new RevisionStore(new FileBox(dir), "partie").Load(Session.Open);
                Check("disque : partie identique", back.Serialize() == s.Serialize(), back.Serialize());
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "thock.partie.b.sav"), new byte[] { 255, 254, 10, 7 });
                Check("disque : fichier abîmé ignoré", new RevisionStore(new FileBox(dir), "partie").Load(Session.Open).state.coins == 1.5e16);
            }
            finally { if (System.IO.Directory.Exists(dir)) System.IO.Directory.Delete(dir, true); }
        }
        Check("arrondis comme en JavaScript", Num.Fixed(0.25, 1) == "0.3" && Num.Fixed(0.35, 1) == "0.3" && Num.Fixed(1.005, 2) == "1.00" && Num.Fixed(2.5, 0) == "3" && Num.Decimal(12, 1) == "12" && Num.Decimal(5.5) == "5,5");
        // Le fil du jeu n'attend jamais un son : le kit choisi et l'achat sont calculés exprès en 0,4 s chacun
        {
            int now = 0, most = 0, made = 0; var gate = new object(); var watch = new System.Diagnostics.Stopwatch(); double Took(Action run) { watch.Restart(); run(); return watch.Elapsed.TotalMilliseconds; } void Sleep(int ms) => System.Threading.Thread.Sleep(ms);
            Sound.Slow = n => { lock (gate) { made++; most = Math.Max(most, ++now); } Sleep(n == "kit 0" || n == "achat" ? 400 : 3); lock (gate) now--; };
            var buffer = new float[1024]; Sound a = null; for (int i = 0; i < 6; i++) { a = new Sound(new Prefs(), 48000); a.SetKit("creme"); a.Start(); a.Warm(); }      // six sorties audio à la suite
            Sleep(100); double key = Took(() => a.Key(false, false, 0)); Check("une touche n’attend pas son bruit", key < 50 && a.played == 0, key.ToString("0") + " ms");
            Sleep(400); a.Pump(false); Check("le bruit en retard est joué dès qu’il est prêt", a.played == 1, a.played); double buy = Took(() => a.Play("achat")); Check("un achat n’attend pas son bruit", buy < 50, buy.ToString("0") + " ms");
            for (int i = 0; i < 40; i++) a.mixer.Render(buffer, 2); a.Pump(false); Check("un son demandé trop tôt est oublié ensuite", a.played == 1, a.played);
            var limit = DateTime.UtcNow.AddSeconds(8); while (made < Synth.SOUNDS.Length + Site.KITS.Length && DateTime.UtcNow < limit) Sleep(20); Sleep(100);
            Check("un seul fil calcule les sons, une seule fois", most == 1 && made == Synth.SOUNDS.Length + Site.KITS.Length, most + " à la fois, " + made + " calculs"); int p = a.played; a.Play("achat"); a.Key(false, false, 0); Check("tous les sons sont prêts ensuite", a.played == p + 2);
            Sound.Slow = null;
        }
        Console.WriteLine(ok + " contrôles réussis, " + ko + " échec(s) (" + web + " du web, " + (ok + ko - web) + " propres au portage)");
        return ko > 0 ? 1 : 0;
    }
}
