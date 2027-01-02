// Port de tests/rules.js : épreuves du moteur, sans image. Chacune cherche une panne précise.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Trone.Tests
{
    public static class Rules
    {
        const int HZ = Session.HZ;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static SiteSpec SITE => Site.Courant;
        static State Copy(State s) => Json.Copy(s);
        static Session Run(Session j, double s) { for (double k = Js.Round(s * HZ); k > 0; k--) j.Step(); return j; }
        static Session Riche() { var j = new Session(SITE); j.unlimited = true; return j; }
        static void Doit(bool ok, string quoi) { if (!ok) throw new Exception(quoi); }
        static string F(double v, int n) => v.ToString("F" + n, Inv);

        // Achète tout au fil de l'eau et surveille chaque image : ni saut, ni pièce perdue, ni superposition, ni blocage.
        static string Surveiller(Session j, int secondes, bool acheter)
        {
            var avant = new Dictionary<int, (double x, double y, double z, string cle)>(); var bouge = new Dictionary<int, (string cle, int t)>(); var vans = new Dictionary<int, Pose>();
            double saut = 0, tapis = 9, camions = 99; string ou = "";
            for (int t = 0; t < secondes * HZ; t++)
            {
                if (acheter && t % (3 * HZ) == 0) { var o = Economy.Offres(j).FindAll(x => x.Available); if (o.Count > 0) j.Buy(o[(int)(t / 90.0 * 7 % o.Count)]); }
                j.Step();
                int now = j.state.zones - 1;
                foreach (var it in j.state.items)
                {
                    var w = j.Where(it); string cle = it.phase + ":" + it.at;
                    Doit(double.IsFinite(w.x + w.y + w.z), "position absurde");
                    if (avant.TryGetValue(it.id, out var a))
                    {
                        double d = Js.Hypot(w.x - a.x, w.z - a.z, (w.y - a.y) * 0.5);
                        if (d > saut) { saut = d; ou = $"{a.cle} → {cle}"; }
                    }
                    avant[it.id] = (w.x, w.y, w.z, cle);
                    if (!bouge.TryGetValue(it.id, out var b) || b.cle != cle) bouge[it.id] = (cle, t); else if (it.Phase != Phase.Stock && t - b.t > 90 * HZ) Doit(false, $"pièce bloquée en {cle}");
                }
                if (t % 5 == 0)
                {
                    var l = j.belt.Where(i => i.epoch == now).Select(i => i.along).OrderBy(x => x).ToList();
                    for (int k = 1; k < l.Count; k++) tapis = Math.Min(tapis, l[k] - l[k - 1]);
                    var c = j.state.vans.Select(j.VanPose).ToList();
                    for (int a = 0; a < c.Count; a++) for (int b = a + 1; b < c.Count; b++) camions = Math.Min(camions, Js.Hypot(c[a].x - c[b].x, c[a].z - c[b].z));
                }
                foreach (var v in j.state.vans) { var p = j.VanPose(v); if (vans.TryGetValue(v.id, out var a)) Doit(Js.Hypot(p.x - a.x, p.z - a.z) < 0.6, "camion téléporté en phase " + v.phase); vans[v.id] = p; }
            }
            Doit(saut < 0.75, $"saut de {F(saut, 2)} m ({ou})");
            Doit(tapis > 1.0, $"deux pièces à {F(tapis, 2)} m sur le tapis");
            Doit(camions > 2.9, $"deux camions à {F(camions, 2)} m");
            return $"saut max {F(saut, 2)} m, tapis ≥ {F(tapis, 2)} m, camions ≥ {F(camions, 2)} m";
        }

        static string Reprise()
        {
            var j = Riche();
            for (int k = 0; k < 24; k++)
            {
                var o = Economy.Offres(j).FindAll(x => x.Available); if (o.Count > 0) j.Buy(o[k * 5 % o.Count]);
                Run(j, 7.37);
                var b = Run(new Session(SITE, Copy(j.state), true), 20); var a = Run(new Session(SITE, Copy(j.state), true), 20);
                Run(j, 20);
                Doit(Json.Write(a.state) == Json.Write(b.state) && Json.Write(j.state) == Json.Write(b.state), "reprise différente au tour " + k);
            }
            return null;
        }
        static string Coupee()
        {
            var m = new Memoire(); var s = new RevisionStore(m, "x"); var j = new Session(SITE); Session Ouvrir(State d) => new Session(SITE, d);
            s.Save(j.state); Run(j, 5); int tick = j.Tick; s.Save(j.state); Run(j, 5); s.Save(j.state);
            string k = m.m.Keys.First(x => RevisionStore.Decode(m.m[x], out _) == 3);
            m.Set(k, m.Get(k).Substring(0, m.Get(k).Length - 40));
            var r = new RevisionStore(m, "x"); var p = r.Load(Ouvrir);
            Doit(p != null && p.Tick == tick && r.Recovered, "révision précédente perdue");
            foreach (var c in m.m.Keys.ToArray()) m.Set(c, "abîmé");
            var z = new RevisionStore(m, "x"); Doit(z.Load(Ouvrir) == null && z.Recovered && m.m.Keys.Any(c => c.EndsWith(".illisible")), "fichier illisible non mis de côté");
            return null;
        }
        static string Trafiquee()
        {
            var j = Run(Riche(), 30);
            var faux = new Action<State>[] { s => s.coins = -5, s => s.coins = 1.5, s => s.zones = 9, s => s.facilities[0].level = 12, s => s.items[0].phase = 44, s => s.items.Add(s.items[0]), s => s.schema = 2, s => s.wallet.gems = -1 };
            for (int k = 0; k < faux.Length; k++)
            {
                var s = Copy(j.state); faux[k](s); bool ok = false;
                try { new Session(SITE, s); } catch (IncompatibleException) { ok = true; }
                Doit(ok, "falsification acceptée " + k);
            }
            // Propre à la version C# : un texte à qui il manque un champ, ou qui porte un nombre à virgule dans un compteur, est refusé aussi.
            foreach (var (a, b) in new[] { ("\"tick\":", "\"tack\":"), ("\"zones\":1", "\"zones\":1.5"), ("\"schema\":1,", "") })
            {
                bool ok = false; try { Json.Read<State>(Json.Write(j.state).Replace(a, b)); } catch (IncompatibleException) { ok = true; }
                Doit(ok, "texte falsifié accepté " + a);
            }
            return null;
        }
        static string Absences()
        {
            var l = new List<string>();
            foreach (int min in new[] { 0, 29, 30, 60, 90, 120, 480 })
            {
                var j = Run(new Session(SITE), 90); double avant = j.Coins; j.CreditAbsence(1e6);
                double c = j.CreditAbsence(1e6 + min * 60); var w = j.state.wallet; double attendu = Math.Floor(j.IncomePerMinute * Math.Min(120, min) * 0.2);
                Doit(Math.Abs(c - attendu) <= 1 && j.Coins == avant + c, $"absence {min} : {c}");
                Doit((w.baseCash > 0) == (min >= 30), $"fiche de retour à {min} min");
                if (w.baseCash > 0) { int t = w.ticket; double q = j.Coins; Doit(Wallet.Collect(j.state, t, 2) && j.Coins == q + c && !Wallet.Collect(j.state, t, 2), "retour doublé deux fois"); }
                Doit(j.CreditAbsence(1e6 + min * 60) == 0 && j.CreditAbsence(5) == 0, "crédit rejoué"); l.Add($"{min} min → {Json.Number(c)}");
            }
            return string.Join(", ", l);
        }
        static string Joyaux()
        {
            var j = Run(new Session(SITE), 90); var w = j.state.wallet; double utc = 86400.0 * 20000 + 50;
            Doit(w.gems == 10 && !Wallet.Echanger(j.state, 0, 30), "échange sans joyaux");
            for (int k = 0; k < 299; k++) Wallet.PlayedSecond(w, utc + k);
            Doit(!Wallet.GiftReady(w), "cadeau trop tôt"); Wallet.PlayedSecond(w, utc + 300);
            Doit(Wallet.ClaimGift(w) && !Wallet.ClaimGift(w) && w.gems == 15, "cadeau");
            w.gems = 25; double c = j.Coins; Doit(Wallet.Echanger(j.state, 0, 30) && j.Coins == c + 300 && w.gems == 0, "échange");
            for (int k = 0; k < 24; k++) Wallet.MapSecond(w, 40, true);
            Doit(w.offer == "prime", "prime absente"); int t = w.shownAt; double p = w.offerCash, d = j.Coins;
            Doit(Wallet.Redeem(j.state, "prime", t) && !Wallet.Redeem(j.state, "prime", t) && j.Coins == d + p, "prime versée deux fois");
            int n = 0; while (w.offer != "group" && n++ < 400) Wallet.MapSecond(w, 40, true);
            Doit(Wallet.Redeem(j.state, "group", w.shownAt) && w.queue == 50, "commande du festival");
            int vu = 0, livres = 0; bool deux = true; j.On((k, x) => { if (k == "sale" && x.van.kind != 0) { livres++; deux = deux && x.coins % 2 == 0; } });
            for (int k = 0; k < 900 * HZ; k++) { j.Step(); if (j.state.vans.Exists(v => v.kind != 0)) vu++; else if (vu > 0) break; }
            Doit(vu > 0 && j.GroupFree, "camion du festival jamais reparti"); Doit(livres == 50 && deux, $"commande du festival : {livres} cuvettes payées double sur 50"); Doit(vu <= 480 * HZ, $"camion du festival resté {F(vu / (double)HZ, 0)} s");
            var g = j.QuoteBoost(); j.state.coins = g.price; var g2 = j.QuoteBoost(); Doit(!j.BuyBoost(g) && j.BuyBoost(g2) && !j.BuyBoost(g2) && j.BoostLeft == 1800 * HZ, "gains doublés");
            return $"festival : {livres} cuvettes en {F(vu / (double)HZ, 0)} s";
        }
        static string Saison()
        {
            var j = Session.Complete(SITE); j.showcase = false; j.unlimited = false; j.state.wallet.gems = 77; j.state.boostThrough = j.Tick + 900 * HZ; int bruit = 0; j.On((k, _) => { if (k != "season") bruit++; });
            Doit(j.StartSeason() && j.state.season == 1 && j.state.wallet.gems == 77 && j.state.zones == 1 && j.Coins == SITE.startingCoins, "saison");
            Doit(j.Income(100) == 150 && !j.StartSeason(), "bonus de saison");
            Doit(j.BoostLeft == 900 * HZ, $"gains doublés : {F(j.BoostLeft / (double)HZ, 0)} s gardées sur 900"); Doit(j.state.items.Count == 0 && j.state.vans.Count == 0 && bruit == 0, $"réouverture : {j.state.items.Count} pièces, {bruit} bruits");
            var n = Session.Recommencer(j); Doit(n.BoostLeft == 900 * HZ && n.state.wallet.gems == 77 && n.state.season == 0 && n.Coins == SITE.startingCoins, "nouveau départ"); Run(j, 60); new Session(SITE, Copy(j.state));
            return null;
        }
        static string Acheter()
        {
            var l = new List<string>();
            double Mesure(Session j) { Run(j, 150); return j.IncomePerMinute; }
            for (int i = 0; i < SITE.facilities.Length; i++)
            {
                var f = SITE.facilities[i]; var j = Riche(); while (j.state.zones <= f.zone) j.state.zones++;
                if (f.zone > 0) continue;                                      // halls suivants : jugés par les sept joueurs
                double a = Mesure(new Session(SITE, Copy(j.state), true)); var q = j.QuoteOf(Kind.Level, i);
                j.Buy(q); double b = Mesure(j); l.Add($"{f.id} {F(a, 0)}→{F(b, 0)}"); Doit(b >= a * 0.93, $"{f.id} : {F(a, 0)} → {F(b, 0)}");
            }
            return string.Join(", ", l);
        }

        static string Reliee()
        {
            var j = new Session(SITE); int n = 0; Action<string, Signal> oreille = (k, _) => { if (k == "sale") n++; }; j.On(oreille); j.On(oreille); double avant = j.state.served; Run(j, 60); double ventes = j.state.served - avant;
            Doit(ventes > 0 && n == ventes, $"{n} sons pour {ventes} ventes"); return $"{ventes} ventes, {n} sons";
        }
        static string Reglages()
        {
            var l = new List<string>(); string B(bool b) => b ? "true" : "false";
            foreach (string t in new[] { "{\"musique\":10,\"effets\":\"fort\",\"calme\":true,\"offres\":false}", "{\"musique\":900,\"effets\":-5,\"grand\":1,\"particules\":false,\"inconnu\":[1,{\"a\":null}]}", "{\"calme\":true", "null", "[1,2]", "{\"musique\":12.6,\"illimite\":true}" })
            { var p = Prefs.Relire(t); l.Add($"{p.musique} {p.effets} {B(p.calme)} {B(p.grand)} {B(p.particules)} {B(p.illimite)} {B(p.offres)}"); }
            Doit(l[0] == "10 70 true false true false false", "un seul réglage abîmé : " + l[0]); Doit(l[1] == "100 0 false false false false true", "valeurs hors bornes : " + l[1]); Doit(l[2] == l[3] && l[3] == l[4] && l[4] == "40 70 false false true false true", "texte illisible : " + l[2]);
            var relu = new Prefs { musique = 0, calme = true, offres = false }; Doit(Json.Write(Prefs.Relire(Json.Write(relu))) == Json.Write(relu), "réglages relus autrement"); return l[5];
        }
        // Un camion entier entre les compteurs et la barre du bas, à la vue de départ.
        static bool DansLaVue(Pose p, double w, double H)
        {
            var cam = new CameraRig(); cam.Taille(w, H, 1); cam.Recentrer(); cam.Avancer(1);
            foreach (double a in new[] { -2.5, 2.5 }) foreach (int c in new[] { -1, 1 }) foreach (double h in new[] { 0, 2.6 })
            {
                var (x, y) = cam.Ecran(p.x + p.dx * a - p.dz * c, h, p.z + p.dz * a + p.dx * c);
                if (x < 0 || x > w || y < Cadrage.HAUT || y > H - Cadrage.BAS) return false;
            }
            return true;
        }
        static string Neuve()
        {
            var j = new Session(SITE); var entier = new int[3]; var servi = new int[SITE.facilities.Length]; var debuts = new List<int>(); var vus = new HashSet<int>(); int vente = 0;
            Doit(j.state.items.Count == 0 && j.state.vans.Count == 0 && j.Tick == 0, $"{j.state.items.Count} pièces et {j.state.vans.Count} camions déjà là"); j.On((k, _) => { if (k == "sale" && vente == 0) vente = j.Tick; });
            for (int t = 1; t <= 1200 * HZ; t++)
            {
                j.Step(); foreach (var v in j.state.vans) if (vus.Add(v.id)) debuts.Add(t);
                if (t <= 30 * HZ) for (int i = 0; i < 3; i++) if (entier[i] == 0 && j.state.vans.Exists(v => DansLaVue(j.VanPose(v), ECRANS[i][0], ECRANS[i][1]))) entier[i] = t;
                for (int i = 0; i < servi.Length; i++) if (servi[i] == 0 && j.state.facilities[i].served > 0) servi[i] = t;
            }
            string E() => string.Join(", ", entier.Select(t => F(t / (double)HZ, 1)));
            Doit(entier.All(t => t > 0 && t < 5 * HZ), "camion entier à l’écran : " + E() + " s"); Doit(vente > 0 && vente < 180 * HZ, $"première vente à {F(vente / (double)HZ, 0)} s");
            for (int i = 0; i < servi.Length; i++) Doit(SITE.facilities[i].openLevel == 0 || servi[i] > 0 && servi[i] < 180 * HZ, $"{SITE.facilities[i].id} : rien avant {F(servi[i] / (double)HZ, 0)} s");
            var e = debuts.Skip(1).Select((t, i) => t - debuts[i]).ToList(); int ecart = e.Max() - e.Min(); Doit(ecart >= 5 * HZ, $"arrivées trop régulières, {F(ecart / (double)HZ, 1)} s d'écart");
            return $"camion à {E()} s, première vente à {F(vente / (double)HZ, 0)} s, {debuts.Count} arrivées espacées de {F(e.Min() / (double)HZ, 0)} à {F(e.Max() / (double)HZ, 0)} s";
        }
        static string PremierAchat()
        {
            (double g, double m) Suite(bool achat)
            {
                var j = new Session(SITE); if (achat) Doit(j.Buy(j.QuoteOf(Kind.Level, Array.FindIndex(SITE.facilities, f => f.id == "emaillage"))), "premier achat refusé");
                Run(j, 180); double g = j.state.earned; Run(j, 120); return (g, (j.state.earned - g) / 2);
            }
            var a = Suite(false); var b = Suite(true); Doit(b.g > a.g && b.m > a.m, $"avec : {b.g} puis {b.m}, sans : {a.g} puis {a.m}");
            return $"sans achat {Json.Number(a.g)} pièces puis {Json.Number(Js.Round(a.m))}/min, avec {Json.Number(b.g)} puis {Json.Number(Js.Round(b.m))}/min";
        }
        static string Trente()
        {
            var l = new List<string>();
            foreach (var (nom, n, quai, zones, graine) in new (string, int, int, int, uint)[] { ("1", 1, 1, 1, 11), ("2", 2, 3, 1, 11), ("3", 3, 5, 2, 11), ("5", 5, 8, 3, 11), ("max", 5, 10, 3, 11), ("max bis", 5, 10, 3, 9182), ("petite usine, grand quai", 1, 9, 1, 77) })
            {
                var site = SITE.Copy(); var d = Session.Fresh(site); d.zones = zones; d.parking = quai; d.seed = graine; d.goal = site.goals.Length;
                for (int i = 0; i < d.facilities.Length; i++) { var spec = site.facilities[i]; if (spec.zone < zones) { var f = d.facilities[i]; f.level = Math.Max(n, spec.openLevel); f.speed = f.fare = n; } }
                var j = new Session(site, d, true); var vus = new Dictionary<int, int>(); var ventes = new Dictionary<int, int>(); int sejour = 0, sans = 0, depuis = 0, departs = 0, bouge = 0; bool dit = false;
                j.On((k, x) =>
                {
                    if (k == "sale") ventes[x.van.id] = (ventes.TryGetValue(x.van.id, out int q) ? q : 0) + 1;
                    if (k == "departure") { departs++; if (!dit) Doit(x.van.got > 0, $"niveau {nom} : camion reparti vide"); Doit(x.van.coming == 0 && (ventes.TryGetValue(x.van.id, out int q) ? q : 0) == x.van.got, $"niveau {nom} : camion parti avant sa dernière cuvette"); }
                });
                for (int t = 1; t <= 1800 * HZ; t++)
                {
                    if (nom == "3" && t == 900 * HZ) Doit(j.Buy(j.QuoteOf(Kind.Parking)), "quai non agrandi");
                    j.Step(); bool arrivee = false, route = false;
                    foreach (var v in j.state.vans)
                    {
                        if (!vus.ContainsKey(v.id)) { vus[v.id] = 0; arrivee = true; }
                        if (v.Phase == VanPhase.Dock || v.Phase == VanPhase.Ready) { if (vus[v.id] == 0) vus[v.id] = t; sejour = Math.Max(sejour, t - vus[v.id]); } else route = true;
                    }
                    if (arrivee || j.state.vans.Count >= j.Dock().bays) depuis = t; if (t > 120 * HZ) sans = Math.Max(sans, t - depuis); if (j.state.parkingAt != 0 && route) bouge++;
                }
                string S(int t) => F(t / (double)HZ, 0);
                Doit(sans <= 45 * HZ, $"niveau {nom} : {S(sans)} s sans arrivée malgré une porte libre"); Doit(sejour <= 210 * HZ, $"niveau {nom} : camion {S(sejour)} s à quai"); if (nom == "3") Doit(bouge > 0, "les travaux du quai arrêtent les camions");
                // Plus d'argile : les camions emportent ce qui reste, puis tout le monde s'en va.
                dit = true; site.trafic.ouverture = 1e9; int fin = 0;
                while (fin < 1800 * HZ && (j.state.items.Count > 0 || j.state.vans.Count > 0)) { if (j.state.items.Count == 0) j.state.nextVanAt = j.Tick + 900000; j.Step(); fin++; }
                Doit(fin <= 900 * HZ, $"niveau {nom} : encore {j.state.items.Count} pièces et {j.state.vans.Count} camions");
                l.Add($"{nom} : {departs} départs, attente {S(sans)} s, à quai {S(sejour)} s, vidée en {S(fin)} s");
            }
            return string.Join(" ; ", l);
        }
        static string Sejours()
        {
            var j = Run(Riche(), 400); j.state.parking = 6; Run(j, 90); var s = Copy(j.state); var a = s.vans.Select(v => v.stay).ToList(); var T = SITE.trafic;
            Doit(a.Count > 1 && a.Distinct().Count() == a.Count && a.All(x => x >= T.sejourMin * HZ && x <= T.sejourMax * HZ), "séjours : " + string.Join(", ", a));
            Doit(new Session(SITE, s).state.vans.Select(v => v.stay).SequenceEqual(a), "séjour perdu");
            var vieux = Json.Read<State>(System.Text.RegularExpressions.Regex.Replace(Json.Write(j.state), ",\"stay\":\\d+", "")); var k = new Session(SITE, vieux); Doit(k.state.vans.All(v => v.stay == T.sejourMin * HZ), "ancienne partie sans séjour");
            var ids = k.state.vans.Select(v => v.id).ToList(); Run(k, 300); Doit(!k.state.vans.Exists(v => ids.Contains(v.id)), "camion d’une ancienne partie resté à quai");
            var c = Yard.Bays; for (int i = 1; i < c.Length; i++) Doit(Math.Abs(c[i - 1] - c[i] - 3.4) < 1e-9, "portes du quai dispersées"); return string.Join(", ", a.Select(x => F(x / (double)HZ, 0))) + " s";
        }
        static string FilePleine()
        {
            var l = new List<string>();
            foreach (string id in new[] { "four", "essai" }) foreach (int niveau in new[] { 1, 5 })
            {
                var j = Riche(); int i = Array.FindIndex(SITE.facilities, x => x.id == id); j.state.zones = 2; var f = j.state.facilities[i]; f.level = niveau; Run(j, 20);
                int compte = -1, monte = -1; j.On((k, d) => { if (k == "cycle" && d.index == i) { if (compte < 0) f.runUntil = 1000000000; else if (monte < 0) monte = j.slotsOf[i].Count(x => x != null); } });
                int n = 0; while (j.lines[i].Count < j.QueuePlaces(i) && n++ < 900 * HZ) j.Step();
                Doit(f.runUntil == 1000000000 && j.lines[i].Count == j.QueuePlaces(i), $"{id} niveau {niveau} : file jamais pleine");
                compte = Math.Min(j.Slots(i), j.lines[i].Count); f.runUntil = j.Tick; n = 0; while (monte < 0 && n++ < 60 * HZ) j.Step();
                Doit(monte >= compte, $"{id} niveau {niveau} : part avec {monte} pour {compte}"); l.Add($"{id} {niveau} : {monte}/{j.Slots(i)}");
            }
            return string.Join(", ", l);
        }
        static string Maximum()
        {
            var l = new List<string>();
            foreach (long g in new long[] { 7, 1234, 98765, 20261230 })
            {
                long graine = g; var j = new Session(SITE, null, true); double Alea() => (graine = graine * 16807 % 2147483647) / 2147483647.0;
                for (int n = 0; n < 3600 * HZ; n++) { j.Step(); if (n % 15 != 0) continue; var o = Economy.Offres(j).FindAll(x => x.Available); if (o.Count > 0) j.Buy(o[(int)Math.Floor(Alea() * o.Count)]); else if (Economy.Offres(j).TrueForAll(x => x.Max)) break; }
                Doit(Economy.Offres(j).TrueForAll(x => x.Max), "maximum jamais atteint"); Run(j, 300);      // le tapis allongé se remplit en trois minutes environ
                int vente = j.Tick, trou = 0, pret = 0, file = 0, departs = 0, vides = 0; double avant = j.state.served; var entree = new Dictionary<int, (int ou, int t)>();
                j.On((k, d) =>
                {
                    if (k == "sale") { trou = Math.Max(trou, j.Tick - vente); vente = j.Tick; }
                    if (k == "cycle") { departs++; int m = j.slotsOf[d.index].Count(x => x != null), q = j.lines[d.index].Count; if (q == j.QueuePlaces(d.index) && m < j.Slots(d.index) / 2.0) vides++; }
                });
                for (int k = 0; k < 600 * HZ; k++)
                {
                    j.Step(); foreach (var v in j.state.vans) if (v.Phase == VanPhase.Ready) pret = Math.Max(pret, j.Tick - v.since);
                    for (int i = 0; i < j.lines.Length; i++) foreach (var it in j.lines[i]) { if (!entree.TryGetValue(it.id, out var e) || e.ou != i) entree[it.id] = e = (i, j.Tick); file = Math.Max(file, j.Tick - e.t); }
                }
                l.Add($"{F((j.state.served - avant) / 10, 1)}/min, {departs} départs, file {F(file / (double)HZ, 0)} s");
                Doit(trou <= 10 * HZ, $"aucune livraison pendant {F(trou / (double)HZ, 0)} s"); Doit(pret <= 30 * HZ, $"camion prêt retenu {F(pret / (double)HZ, 0)} s");
                Doit(file <= 60 * HZ, $"pièce en file {F(file / (double)HZ, 0)} s"); Doit(vides == 0, $"{vides} départs presque vides devant une file pleine");
            }
            return string.Join(" ; ", l);
        }

        static readonly double[][] ECRANS = { new[] { 486, 864, 263.5 }, new double[] { 390, 844, 257 }, new double[] { 360, 640, 195 } };        // largeur, hauteur, haut de la fiche la plus grande
        static string F1(double v, int n) => v.ToString("F" + n, System.Globalization.CultureInfo.InvariantCulture);
        static string Montrer()
        {
            var F = SITE.facilities; var l = new List<string>();
            foreach (var e in ECRANS)
            {
                double marge = 99, ppm = 99, w = e[0], H = e[1], haut = e[2]; var cam = new CameraRig(); cam.Taille(w, H, 1);
                void Voir(string nom, Emprise b, double ox, double oz)
                {
                    cam.Cadrer(b, ox, oz, haut); cam.Avancer(1); var (x, y) = cam.Ecran(ox, 0, oz); double p = cam.ppm;
                    double m = Math.Min(Math.Min(y - b.y1 * p - Cadrage.HAUT, haut - (y - b.y0 * p)), Math.Min(x + b.x0 * p, w - (x + b.x1 * p))); Doit(m >= 0, $"{nom} dépasse de {F1(-m, 0)} px en {w} × {H}"); marge = Math.Min(marge, m); ppm = Math.Min(ppm, p);
                }
                foreach (var f in F) { var fr = Frame.Of(f); for (int n = 0; n <= 5; n++) Voir($"{f.id} {n}", Cadrage.Atelier(f, fr, n, n < 5), fr.x, fr.z); }
                for (int n = 1; n <= 6; n++) Voir($"quai {n}", Cadrage.Quai(n), 0, 0);
                cam.Recentrer(); cam.Avancer(1);
                foreach (var f in F) { if (f.openLevel == 0) continue; var fr = Frame.Of(f); var b = Cadrage.Atelier(f, fr, 1, false); double x = cam.Ecran(fr.x, 0, fr.z).x; Doit(x + b.x0 * cam.ppm >= 0 && x + b.x1 * cam.ppm <= w, $"{f.id} coupé au départ en {w} × {H}"); }
                l.Add($"{w} × {H} : {F1(marge, 1)} px, {F1(ppm, 1)} px par m");
            }
            return string.Join(" ; ", l);
        }
        static string Poser()
        {
            long g = 5; int poses = 0, omis = 0; double r() => (g = g * 16807 % 2147483647) / 2147483647.0;
            for (int t = 0; t < 900; t++)
            {
                double w = ECRANS[t % 3][0], H = ECRANS[t % 3][1]; var l = new List<Cadran>(); var o = new List<Cadre> { new Cadre { x = w - 64, y = H - 150, w = 48, h = 48 }, new Cadre { x = w - 190, y = 90, w = 180, h = 62 } }; int n = 1 + (int)(r() * 14);
                if (t % 2 != 0) o.Add(new Cadre { x = r() * 60, y = 120 + r() * 300, w = 260, h = 54 }); if (t % 5 == 0) o.Add(new Cadre { x = 0, y = H * 0.45, w = w, h = H, plein = true });
                for (int k = 0; k < n; k++) l.Add(new Cadran { x = r() * w, y = r() * (H - Cadrage.BAS), r = 9 + r() * 12 });
                var q = Cadrage.Placer(l, w, H, o); poses += q.Count; omis += l.Count - q.Count;
                for (int i = 0; i < q.Count; i++)
                {
                    var a = q[i]; Doit(a.x >= a.r && a.x <= w - a.r && a.y - a.r >= Cadrage.HAUT - 1e-9 && a.y + a.r <= H - Cadrage.BAS + 1e-9, "cadran sous une barre"); foreach (var b in o) Doit(!(a.x + a.r > b.x && a.x - a.r < b.x + b.w && a.y + a.r > b.y && a.y - a.r < b.y + b.h), "cadran sous un bouton");
                    for (int k = 0; k < i; k++) Doit(Js.Hypot(a.x - q[k].x, a.y - q[k].y) >= a.r + q[k].r, "cadrans superposés");
                }
            }
            return $"{poses} posés, {omis} omis";
        }

        // ------------------------------------------------------------------ gestes, cabines, cadrans, fourgon
        static double[] Vec(Geste g, int n, double t, bool c) { var p = Gestes.Pose(g, n, t, c); return new[] { p.g0, p.g1, p.d0, p.d1, p.penche * 2, p.tourne, p.tete, p.pas }; }
        static double Course(double[][] l) { double m = 0; for (int a = 0; a < l.Length; a += 8) for (int b = 0; b < l.Length; b += 8) for (int k = 0; k < 8; k++) m = Math.Max(m, Math.Abs(l[a][k] - l[b][k])); return m; }
        static string Bouger()
        {
            const int N = 240; var noms = new HashSet<Geste>(); double plat = 9, copie = 0, calme = 0;
            for (int i = 0; i < SITE.facilities.Length; i++)
            {
                var spec = SITE.facilities[i]; if (spec.role == "gate") continue; noms.Add(Gestes.Metier(spec, true)); int places = spec.hidden ? 2 : spec.levels[4].slots;
                foreach (bool actif in new[] { true, false })
                {
                    var g = Gestes.Metier(spec, actif); double[][] Film(int k, bool c) { var o = new double[N][]; for (int q = 0; q < N; q++) o[q] = Vec(g, spec.hidden ? i + k * 2 : i * 7 + k, 50 + q / 10.0, c); return o; } double[][] avant = null;
                    for (int k = 0; k < places; k++)
                    {
                        var vif = Film(k, false); double a = Course(vif), b = Course(Film(k, true)); Doit(a > 0.15, $"{spec.id} {k} figé : {F1(a, 2)}"); plat = Math.Min(plat, a); calme = Math.Max(calme, b / a); Doit(b < a * 0.6, $"{spec.id} {k} : mouvements réduits {F1(b, 2)} contre {F1(a, 2)}");
                        if (k > 0) { int meme = 0; for (int q = 0; q < N; q++) { double e = 0; for (int v = 0; v < 8; v++) e += (vif[q][v] - avant[q][v]) * (vif[q][v] - avant[q][v]); if (Math.Sqrt(e) < 0.12) meme++; } copie = Math.Max(copie, meme / (double)N); Doit(meme < 0.1 * N, $"{spec.id} {k} et {k - 1} : même posture"); }
                        avant = vif;
                    }
                }
            }
            Doit(noms.Count == 12, noms.Count + " gestes de métier"); return $"{noms.Count} gestes de métier, course ≥ {F1(plat, 2)}, voisins semblables {F1(copie * 100, 0)} % du temps au plus, mouvements réduits ≤ {F1(calme * 100, 0)} %";
        }
        static string Cabines()
        {
            var l = new List<string>();
            for (int n = 1; n <= 5; n++)
            {
                var d = Session.Fresh(SITE); d.zones = 2; d.parking = 6; for (int i = 0; i < d.facilities.Length; i++) if (SITE.facilities[i].zone < 2) { d.facilities[i].level = n; d.facilities[i].speed = 1 + n % 5; }
                var j = new Session(SITE, d, true); int e = j.Index("essai"), ferme = 0, essais = 0, ouvert = 0;
                for (int t = 0; t < 400 * HZ; t++) { j.Step(); foreach (var it in j.slotsOf[e]) { if (it == null) continue; double k = Gestes.Store(it, j.Tick, false); if (it.Phase != Phase.Work) { Doit(k == 0, $"palier {n} : store baissé devant une cuvette qui passe"); ouvert++; } else { essais++; if (k == 1) ferme++; } } }
                Doit(essais > 0 && ouvert > 0 && ferme / (double)essais > 0.75, $"palier {n} : store fermé {F1(ferme * 100.0 / essais, 0)} % de l'essai"); l.Add(F1(ferme * 100.0 / essais, 0) + " %");
            }
            foreach (var g in Geo.Grid) { Doit(Gestes.Large / 2 < 1.2 - 0.3, "le store touche la personne voisine"); Doit(Gestes.Haut - Gestes.Bas > 2.2 && g[0] < 9 && g[1] < 9, "store trop court"); } return "fermé " + string.Join(", ", l) + " de l’essai";
        }
        static string Degager()
        {
            const double tete = 1.5; double pire = 99; int n = 0; double[] R = CameraRig.R, U = CameraRig.U;
            for (int s = 0; s < 3; s++) foreach (double z in new[] { 1, 1.6, 2.6 })
            {
                double w = ECRANS[s][0], H = ECRANS[s][1], ppm = Js.Clamp(Math.Min(w / 31.5, H / 42), 10, 26) * z, k = Math.Max(0.65, Math.Min(1.25, z)); (double x, double y) Ecr(double x, double y, double q) => ((x * R[0] + q * R[2]) * ppm, (x * U[0] + y * U[1] + q * U[2]) * ppm);
                foreach (var spec in SITE.facilities)
                {
                    var fr = Frame.Of(spec); bool large = spec.lane == "L" || spec.lane == "R";
                    for (int p = 0; p <= 5; p++)
                    {
                        var gens = new List<Pt>(); if (p < 5) foreach (double e in new[] { -1.1, 1.1 }) gens.Add(fr.World(e, p > 0 ? 8 : 2.6));
                        if (p > 0 && spec.role != "gate") { if (spec.hidden) foreach (double e in new[] { -1.5, 1.5 }) gens.Add(fr.World(e, 1.75)); else for (int q = 0; q < spec.levels[p - 1].slots; q++) { var g = Geo.Grid[q]; gens.Add(large ? fr.World(g[0], g[1] + 1.2) : fr.World(g[0] + Math.Sign(g[0]) * 1.22, g[1])); } }
                        var cadrans = new List<((double u, double y, double w) o, double r)>(); if (p < 5) cadrans.Add((Cadrage.Chantier(spec, p), 17 * k)); if (p > 0 && spec.batch) cadrans.Add((Cadrage.Cycle(spec, p), 14 * k));
                        foreach (var (o, r) in cadrans)
                        {
                            var q = fr.World(o.u, o.w); var c = Ecr(q.x, o.y, q.z);
                            foreach (var g in gens) { var a = Ecr(g.x, 0, g.z); var h = Ecr(g.x, tete, g.z); double d = Js.Hypot(Math.Max(0, Math.Abs(c.x - a.x) - 0.34 * ppm), Math.Max(0, Math.Max(a.y - c.y, c.y - h.y))) - r; n++; pire = Math.Min(pire, d); Doit(d >= 0, $"{spec.id} {p} : cadran sur la personne de {F1(-d, 1)} px en {w} × {H}, zoom {z}"); }
                        }
                    }
                }
            }
            return $"{n} cas, {F1(pire, 1)} px au plus près";
        }
        static string Fourgon()
        {
            var j = new Session(SITE, null, true); long g = 9; double r() => (g = g * 16807 % 2147483647) / 2147483647.0; j.state.zones = 3; j.state.parking = 10; j.state.goal = SITE.goals.Length; foreach (var f in j.state.facilities) f.level = f.speed = f.fare = 5; for (int t = 0; t < 400 * HZ; t++) j.Step();
            var v = new Visite(false); bool la = false; int fin = 0, visites = 0, attente = 0, arret = 0; Pose? avant = null; double pres = 99, saut = 0; string etait = "";
            for (int t = 0; t < 2400 * HZ; t++)
            {
                if (t >= fin) { la = !la; fin = t + (int)Js.Round((la ? 20 + r() * 55 : 90 + r() * 60) * HZ); } j.Step(); var o = j.state.vans.ConvertAll(x => j.VanPose(x)); v.Avancer(1.0 / HZ, la, (x, z) => o.TrueForAll(q => Js.Hypot(q.x - x, q.z - z) > 4)); var p = v.Ou();
                if (p is Pose b) { foreach (var q in o) pres = Math.Min(pres, Js.Hypot(q.x - b.x, q.z - b.z)); if (avant is Pose a) saut = Math.Max(saut, Js.Hypot(b.x - a.x, b.z - a.z)); else Doit(b.z < -70, "le fourgon apparaît sur la carte"); } else if (avant is Pose a) Doit(a.z < -70, "le fourgon disparaît sur la carte");
                if (v.etat == "la" && etait == "vient") visites++; attente = p is Pose b2 && avant is Pose a2 && b2.x == a2.x && b2.z == a2.z && v.etat != "la" ? attente + 1 : 0; arret = Math.Max(arret, attente); etait = v.etat; avant = p;
            }
            Doit(visites > 8, visites + " visites"); Doit(saut < 0.6, $"saut de {F1(saut, 2)} m"); Doit(pres > 2.9, $"fourgon à {F1(pres, 1)} m d'un camion"); Doit(arret < 20 * HZ, "fourgon arrêté " + arret / HZ + " s"); Doit(new Visite(true).Ou().Value.z == -4.4, "offre reprise sans fourgon"); return $"{visites} visites, {F1(pres, 1)} m au plus près, arrêt de {F1(arret / (double)HZ, 1)} s au plus";
        }

        static readonly (string nom, Func<string> f)[] epreuves =
        {
            ("tout acheter, image par image", () => { var j = Riche(); string r = Surveiller(j, 620, true); Doit(Economy.Offres(j).TrueForAll(o => o.Max), "achats incomplets"); return r; }),
            ("usine terminée, trois minutes", () => Surveiller(Session.Complete(SITE), 180, false)),
            ("reprise identique à tout instant", Reprise),
            ("sauvegarde coupée ou abîmée", Coupee),
            ("sauvegarde trafiquée refusée", Trafiquee),
            ("absences 0 à 480 minutes", Absences),
            ("joyaux, cadeau, offres, prime", Joyaux),
            ("nouvelle saison", Saison),
            ("une partie reliée deux fois ne s’entend qu’une fois", Reliee),
            ("réglages abîmés : chacun revient seul à l’origine", Reglages),
            ("partie neuve : prête et vide, puis un camion entier à l’écran en moins de 5 secondes", Neuve),
            ("premier achat proposé : gagnant trois minutes plus tard", PremierAchat),
            ("trente minutes à chaque niveau : les camions arrivent, chargent et repartent", Trente),
            ("séjour des camions : tiré à l’arrivée, gardé par la sauvegarde, donné aux anciennes parties", Sejours),
            ("file pleine : le départ groupé emmène tout le monde", FilePleine),
            ("maximum, quatre histoires : rien ne bloque rien", Maximum),
            ("acheter ne fait jamais baisser la recette", Acheter),
            ("personne n’est figé : chaque métier a son geste, deux voisins ne se copient pas, « Mouvements réduits » calme tout", Bouger),
            ("banc d’essai : le store est baissé pendant l’essai, levé à l’entrée et à la sortie, jusqu’au dernier palier", Cabines),
            ("aucun cadran devant une personne au travail", Degager),
            ("le fourgon du plombier vient par la route, se gare, repart, sans toucher un camion", Fourgon),
            ("une fiche montre tout son sujet, hauteur comprise", Montrer),
            ("les cadrans ne se touchent pas et ne passent sous aucun bouton", Poser),
        };
        public static bool Eprouver()
        {
            int ko = 0;
            foreach (var (nom, f) in epreuves)
                try { string r = f(); Console.WriteLine($"ok   {nom}{(r != null ? " · " + r : "")}"); }
                catch (Exception e) { ko++; Console.WriteLine($"KO   {nom} · {e.Message}"); }
            Console.WriteLine(ko > 0 ? $"{ko} épreuve(s) en échec" : "Toutes les épreuves passent");
            return ko == 0;
        }
    }
}
