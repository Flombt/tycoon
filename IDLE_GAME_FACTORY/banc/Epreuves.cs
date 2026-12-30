using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MobileTycoon.Park;

// Les situations qui ont bloqué les deux premiers jeux, rejouées sur chaque nouveau jeu.
static class Epreuves
{
    public static object Tout(ParkSpec s, Func<ParkState, ParkState> copie)
    {
        var defauts = new List<string>();
        var mesures = new Dictionary<string, double>();
        void Non(bool faute, string quoi) { if (faute && !defauts.Contains(quoi)) defauts.Add(quoi); }
        CyclesPendantTravaux(s, Non);

        // Chaque niveau de chaque installation, sous forte affluence, avec des travaux lancés en plein service.
        var plein = Riche(s);
        var foule = new Crowd();
        var vu = new Dictionary<int, (long depuis, Phase phase, int but, float ou)>();
        var positions = new Dictionary<int, P3>();
        int servisAvant = 0;
        double saut = 0, sautAcces = 0;
        string ou = "";
        for (int k = 0; k < 40 * 60 * ParkSession.Hz; k++)
        {
            plein.Step();
            if (k % (4 * ParkSession.Hz) == 0)
                for (int i = 0; i < s.facilities.Length; i++)
                    foreach (var q in new[] { Upgrade.Level, Upgrade.Zone, Upgrade.Speed, Upgrade.Parking })
                    {
                        var o = plein.Quote(q, q == Upgrade.Zone ? Math.Min(plein.State.zones, s.zones.Length - 1) : i);
                        if (o.Available && (q != Upgrade.Level || (k / (4 * ParkSession.Hz) + i) % 9 == 0)) plein.Buy(o);
                    }
            foule.Step(plein);
            var vivants = new HashSet<int>();
            foreach (var v in plein.Visitors)
            {
                vivants.Add(v.id);
                var ici = plein.Where(v).At;
                if (positions.TryGetValue(v.id, out var hier))
                {
                    double d = (ici - hier).Length;
                    // le pas qui termine une glissade appartient encore à la glissade
                    if (v.phase == Phase.Ride || vu.TryGetValue(v.id, out var av) && av.phase == Phase.Ride) sautAcces = Math.Max(sautAcces, d);
                    else if (d > saut) { saut = d; ou = $"{v.phase} {(v.goal >= 0 ? s.facilities[v.goal].id : "")}"; }
                }
                positions[v.id] = ici;
                if (!vu.TryGetValue(v.id, out var m) || m.phase != v.phase || m.but != v.goal || v.phase == Phase.Walk && v.along > m.ou + .5f || v.phase == Phase.Queue && v.along < m.ou - .3f)
                    vu[v.id] = (plein.Tick, v.phase, v.goal, v.along);
                else if (plein.Tick - m.depuis > 300 * ParkSession.Hz)
                    Non(true, $"un visiteur reste figé ({v.phase}) à {(v.goal >= 0 ? s.facilities[v.goal].id : "la promenade")}");
            }
            if (k % 900 == 0) foreach (int id in positions.Keys.Where(x => !vivants.Contains(x)).ToList()) { positions.Remove(id); vu.Remove(id); }
            if (k % (120 * ParkSession.Hz) == 0 && k > 0) { Non(plein.State.served == servisAvant, "plus aucun visiteur servi pendant deux minutes"); servisAvant = plein.State.served; }
            if (k % 30 == 0) Reservations(plein, Non);
        }
        mesures["pas_max"] = Math.Round(saut, 3);
        Non(saut > .13, $"un visiteur saute de {saut:0.00} m d'une image à l'autre ({ou})");
        Non(sautAcces > .6, $"un passager avance de {sautAcces:0.00} m par pas");
        mesures["pas_max_activite"] = Math.Round(sautAcces, 3);
        mesures["superposes"] = Math.Round(foule.Close / (double)Math.Max(1, foule.Seen), 4);
        mesures["visiteurs"] = plein.Visitors.Count;
        Non(plein.State.facilities.Any(f => f.level < s.facilities.First(x => x.id == f.id).levels.Length), "un niveau n'a jamais pu être construit : " +
            string.Join(", ", plein.State.facilities.Where(f => f.level < s.facilities.First(x => x.id == f.id).levels.Length).Select(f => f.id)));
        foreach (var f in plein.State.facilities) Non(f.served == 0, $"{f.id} n'a servi personne en quarante minutes");
        Non(mesures["superposes"] > .035, $"{mesures["superposes"]:P1} des marcheurs se superposent");

        // Le parc se vide quand plus personne n'arrive : personne ne reste prisonnier.
        plein.State.nextCarAt = long.MaxValue / 2;
        var sans = plein;
        int vide = 0;
        for (int k = 0; k < 60 * 60 * ParkSession.Hz && sans.Visitors.Count > 0; k++) { vide = k; sans.State.nextCarAt = long.MaxValue / 2; sans.Step(); if (sans.Visitors.Count > 0 && sans.Visitors.All(v => v.car < 0) && k > 15 * 60 * ParkSession.Hz) break; }
        mesures["vide_min"] = Math.Round(vide / 60.0 / ParkSession.Hz, 1);
        Non(sans.Visitors.Any(v => v.car >= 0), "des visiteurs ne retrouvent pas la sortie, même après une heure");

        // Sauvegarde au milieu de n'importe quoi : la partie rechargée suit exactement la même route.
        var a = Riche(s);
        for (int t = 0; t < 6; t++)
        {
            for (int k = 0; k < 97 * ParkSession.Hz + t * 11; k++)
            {
                a.Step();
                if (k % 200 == 0) for (int i = 0; i < s.facilities.Length; i++) { var o = a.Quote(Upgrade.Level, i); if (o.Available) a.Buy(o); }
                if (k % 900 == 0) { var o = a.Quote(Upgrade.Zone, Math.Min(a.State.zones, s.zones.Length - 1)); if (o.Available) a.Buy(o); }
            }
            var b = new ParkSession(s, copie(a.State));
            var c = new ParkSession(s, copie(a.State));
            for (int k = 0; k < 60 * ParkSession.Hz; k++) { b.Step(); c.Step(); }
            Non(b.Coins != c.Coins || b.Visitors.Count != c.Visitors.Count, "deux reprises de la même sauvegarde divergent");
            for (int k = 0; k < 60 * ParkSession.Hz; k++) a.Step();
            Non(a.Coins != b.Coins || a.State.served != b.State.served, "la partie rechargée diverge de la partie continue");
        }

        // Le parc grandit avec ce qui est construit : à chaque instant, chacun marche sur un chemin déjà au sol,
        // et un chemin ouvert le reste. L'ordre des achats change à chaque passage.
        for (int ordre = 0; ordre < 3; ordre++)
        {
            var pas = Riche(s);
            var hasard = new Random(ordre * 31 + 7);
            var ouverts = new bool[s.edges.Length];
            int depart = Enumerable.Range(0, s.edges.Length).Count(pas.Walked);
            if (ordre == 0) mesures["chemins_au_depart"] = Math.Round(depart / (double)s.edges.Length, 2);
            for (int k = 0; k < 420 * ParkSession.Hz; k++)
            {
                if (k % 90 == 0)
                {
                    var choix = Enumerable.Range(0, s.facilities.Length).Where(i => !pas.Raised(i)).Select(i => pas.Quote(Upgrade.Level, i)).Where(o => o.Available).ToList();
                    var terrain = pas.State.zones < s.zones.Length ? pas.Quote(Upgrade.Zone, pas.State.zones) : default;
                    if (terrain.Available && (choix.Count == 0 || hasard.Next(4) == 0)) pas.Buy(terrain);
                    else if (choix.Count > 0) pas.Buy(choix[hasard.Next(choix.Count)]);
                }
                pas.Step();
                if (k % 20 != 0) continue;
                for (int e = 0; e < ouverts.Length; e++) { Non(ouverts[e] && !pas.Walked(e), "un chemin déjà ouvert disparaît"); ouverts[e] = pas.Walked(e); }
                foreach (var v in pas.Visitors) Non(!pas.OnPath(v), "un visiteur marche hors des chemins ouverts");
            }
        }

        // Circulation : aux dix niveaux du parking, parc plein, rien ne se touche jamais. Voitures, navette, piétons, façades.
        double marge = 9;
        int passages = 0, plus_longue_attente = 0;
        long bloquee = 0;
        // Un seul tirage au hasard peut être chanceux : le dernier niveau, le plus chargé, en reçoit trois de plus.
        const int Tirages = 3;
        var dernier = new List<long>();
        for (int essai = 1; essai <= s.parking.levels.Length + Tirages; essai++)
        {
            int niveau = Math.Min(essai, s.parking.levels.Length);
            long pire = 0;
            var route = Riche(s);
            route.State.visitors.Clear();
            route.State.cars.Clear();
            route.State.zones = s.zones.Length;
            foreach (var f in route.State.facilities) f.level = s.facilities.First(x => x.id == f.id).levels.Length;
            route.State.parkingLevel = niveau;
            if (essai > niveau) route.State.seed = (uint)(7919 * (essai - niveau) + 13);
            route = new ParkSession(s, copie(route.State));
            // la fin du chantier tombe en pleine circulation
            if (niveau < s.parking.levels.Length) route.State.parkingAt = 200 * ParkSession.Hz + route.Tick;
            var attente = new Dictionary<int, int>();
            var parties = new HashSet<int>();
            for (int k = 0; k < 420 * ParkSession.Hz; k++)
            {
                if (route.State.nextCarAt > route.Tick + 45) route.State.nextCarAt = route.Tick + 45;
                // deux fois, tout le monde veut rentrer en même temps
                if (k == 120 * ParkSession.Hz || k == 300 * ParkSession.Hz) foreach (var v in route.Visitors) if (v.paid) v.wants = 0;
                route.Step();
                foreach (var c in route.State.cars)
                {
                    if (c.phase == CarPhase.Leaving) parties.Add(c.id);
                    if (c.phase == CarPhase.Parked && c.away == 0 && c.toDrop == 0) pire = Math.Max(pire, route.Tick - c.until);
                }
                if (k % 3 != 0) continue;
                float jeu = route.Clearance(route.Tick * ParkSession.StepSeconds, out string qui);
                marge = Math.Min(marge, jeu);
                Non(jeu < 0, $"parking N{route.State.parkingLevel} : {qui} se touchent à {jeu:0.00} m");
                foreach (var v in route.Visitors)
                {
                    if (v.phase == Phase.Kerb) { attente[v.id] = attente.GetValueOrDefault(v.id) + 3; plus_longue_attente = Math.Max(plus_longue_attente, attente[v.id]); }
                    if (v.phase != Phase.Walk && v.phase != Phase.Kerb && v.phase != Phase.Pause && v.phase != Phase.Shuttle) continue;
                    P3 lieu = route.Where(v).At;
                    for (int i = 0; i < s.facilities.Length; i++)
                    {
                        var f = s.facilities[i];
                        if (i == route.Gate || !route.Raised(i)) continue;
                        Non(MathF.Abs(lieu.x - f.x) < f.width * .5f && MathF.Abs(lieu.z - f.z) < f.depth * .5f - .3f, $"un visiteur traverse {f.id}");
                    }
                }
            }
            passages += parties.Count;
            if (niveau == s.parking.levels.Length) dernier.Add(pire);
            if (essai == niveau) bloquee = Math.Max(bloquee, pire);
            if (niveau < s.parking.levels.Length) Non(route.State.parkingLevel != niveau + 1, $"parking N{niveau} : les travaux ne se terminent pas");
        }
        mesures["jeu_minimal_m"] = Math.Round(marge, 2);
        mesures["departs_de_voitures"] = passages;
        mesures["attente_au_passage_s"] = Math.Round(plus_longue_attente / (double)ParkSession.Hz, 1);
        bloquee = Math.Max(bloquee, dernier.Max());
        mesures["attente_pour_sortir_s"] = Math.Round(bloquee / (double)ParkSession.Hz, 1);
        Non(bloquee > 60 * ParkSession.Hz, $"une voiture prête à partir attend {bloquee / ParkSession.Hz} s");
        Non(plus_longue_attente > 60 * ParkSession.Hz, $"un visiteur attend {plus_longue_attente / ParkSession.Hz} s au passage piéton");

        // Une file pleine remplit chaque manège collectif d'un seul départ, au premier et au dernier niveau.
        for (int i = 0; i < s.facilities.Length; i++)
        {
            if (!Riche(s).IsCyclicRide(i)) continue;
            foreach (int n in new[] { 1, s.facilities[i].levels.Length })
            {
                var etat = Riche(s).State;
                etat.visitors.Clear();
                etat.cars.Clear();
                etat.zones = s.zones.Length;
                etat.nextCarAt = long.MaxValue;
                etat.facilities[i].level = n;
                int file = Math.Min(s.facilities[i].levels[n - 1].slots, Riche(s).Preview(i, n, 1, 1).Queue), porte = s.facilities[i].door;
                for (int q = 1; q <= file; q++)
                    etat.visitors.Add(new Visitor { id = q, ticket = q, goal = i, slot = -1, phase = Phase.Queue, from = porte, to = porte, epoch = s.zones.Length, level = n, paid = true, wants = 1, since = etat.tick });
                etat.nextVisitor = file;
                etat.ticket = file;
                var tour = new ParkSession(s, copie(etat));
                for (int k = 0; k < 90 * ParkSession.Hz && tour.State.facilities[i].runUntil == 0; k++) tour.Step();
                Non(tour.Active(i) < file || tour.State.facilities[i].runUntil == 0, $"{s.facilities[i].id} N{n} part avec {tour.Active(i)} personnes devant une file de {file}");
            }
        }

        // Règle de la personne : au guichet, chacun reçoit l'activité ouverte où il y a le moins de monde, et sa place est réservée avant le billet.
        var foules = Riche(s);
        for (int i = 0; i < s.facilities.Length; i++) { var o = foules.Quote(Upgrade.Level, i); if (o.Available) foules.Buy(o); }
        var promis = new Dictionary<int, int>();
        int attribues = 0, refuses = 0;
        var partis = new HashSet<int>();
        for (int k = 0; k < 900 * ParkSession.Hz; k++)
        {
            // grosse affluence pendant le deuxième tiers : le guichet doit refuser proprement
            if (k > 300 * ParkSession.Hz && k < 600 * ParkSession.Hz && k % 12 == 0 && foules.Visitors.Count < 200) foules.State.visitors.Add(new Visitor { id = ++foules.State.nextVisitor, from = s.parking.shuttleNode, to = s.facilities[foules.Gate].door, epoch = foules.State.zones, goal = ParkSession.Stroll, phase = Phase.Pause, wants = 3, since = foules.Tick, until = foules.Tick + 1 });
            foules.Step();
            foreach (var v in foules.Visitors)
            {
                int hier = promis.TryGetValue(v.id, out int x) ? x : -1;
                promis[v.id] = v.next;
                if (v.refused && v.leaving && partis.Add(v.id)) refuses++;
                if (v.next < 0 || v.next == hier || s.facilities[v.next].role != "activity") continue;
                attribues++;
                int moins = int.MaxValue;
                for (int j = 0; j < s.facilities.Length; j++)
                    if (s.facilities[j].role == "activity" && foules.State.facilities[j].level > 0 && string.IsNullOrEmpty(s.facilities[j].requires) &&
                        foules.Reserved(j) < foules.QueuePlaces(j)) moins =     // une file pleine ne peut recevoir personne
                        Math.Min(moins, foules.Expected(j));
                Non(moins < int.MaxValue && foules.Expected(v.next) - 1 > moins + 3, $"{s.facilities[v.next].id} reçoit un visiteur alors qu'une activité a moins de monde");
            }
            if (k % 15 == 0) Reservations(foules, Non);
        }
        mesures["refuses"] = refuses;
        Non(refuses == 0, "l'affluence n'a fait refuser personne : le cas n'est pas éprouvé");
        for (int k = 0; k < 420 * ParkSession.Hz; k++) foules.Step();
        Non(foules.Visitors.Count(v => v.refused && !v.leaving) > 3, "des visiteurs refusés restent à l'accueil");

        // Gains ×2 : un seul paiement au prix affiché, recettes doublées, durée finie.
        var double_ = new ParkSession(s);
        double_.State.coins = 1000;
        var devis = double_.QuoteBoost();
        double_.State.coins += 500;
        Non(devis.Price != 350 || !double_.BuyBoost(devis) || double_.Coins != 1150 || double_.BuyBoost(devis), "le bonus ne respecte pas son devis");
        double_ = new ParkSession(s, copie(double_.State));
        Non(double_.BoostTicksLeft != ParkSession.BoostTicks, "le bonus ne survit pas à la reprise");
        var jumeau = new ParkSession(s, copie(double_.State));
        jumeau.State.boostThrough = 0;
        long avecBonus = -double_.State.earned, sansBonus = -jumeau.State.earned;
        for (int k = 0; k < 120 * ParkSession.Hz; k++) { double_.Step(); jumeau.Step(); }
        avecBonus += double_.State.earned; sansBonus += jumeau.State.earned;
        Non(sansBonus == 0 || avecBonus != 2 * sansBonus, $"le bonus rapporte {avecBonus} au lieu de {2 * sansBonus}");
        Non(double_.IncomePerMinute != jumeau.IncomePerMinute, "le bonus gonfle le revenu de référence des absences");
        double_.State.boostThrough = double_.Tick;
        Non(double_.BoostTicksLeft != 0, "le bonus ne s'arrête pas");

        // Départ et fin de partie, navette verrouillée puis en service, relecture en plein débarquement.
        if (s.eventName != null)
        {
            foreach (bool full in new[] { false, true })
            {
                var sim = full ? ParkSession.Complete(s) : new ParkSession(s);
                long cash = sim.Coins;
                var w = sim.Wallet;
                for (int t = 0; t < 24; t++) w.MapSecond(sim.StandardMinute,sim.CoachAvailable,true);
                Non(w.offer != Tycoon.Commerce.VisitOffer.Flight || w.offerCash < 1, "événement thématique absent");
                var offer = w.shownAt;
                Non(!w.Redeem(Tycoon.Commerce.VisitOffer.Flight,offer,ref cash) ||
                    w.Redeem(Tycoon.Commerce.VisitOffer.Flight,offer,ref cash),"prime de visite non unique");
                for (int t = 24; t < 180; t++) w.MapSecond(sim.StandardMinute,sim.CoachAvailable,true);
                Non(!w.Redeem(Tycoon.Commerce.VisitOffer.Coach,w.shownAt,ref cash), "excursion refusée");
                sim.Apply(w,cash);
                int seen = 0, served = 0;
                void Sale(ParkEvent e)
                {
                    if (e.Kind == ParkEventKind.Sale && e.Index == sim.Gate &&
                        sim.Visitors.Any(v => v.id == e.Visitor && v.car == ParkSession.Excursion)) served++;
                }
                sim.Changed += Sale;
                // Un car bloqué ne bouge plus. Un parc plein, lui, le vide lentement : on juge l'arrêt, pas la durée.
                int step = 0, bouge = 0, compte = 0;
                for (; step < 60*60*ParkSession.Hz && step - bouge < 60*12*ParkSession.Hz && !sim.CoachAvailable; step++)
                {
                    sim.Step();
                    if (step == ParkSession.Hz * 19 || step == ParkSession.Hz * 43)
                    {
                        sim = new ParkSession(s,copie(sim.State));
                        sim.Changed += Sale;
                    }
                    seen = Math.Max(seen,sim.State.delivered);
                    if (sim.State.delivered + sim.State.returned != compte) { compte = sim.State.delivered + sim.State.returned; bouge = step; }
                }
                string id = full ? "maximum" : "ouverture";
                mesures["excursion_" + id + "_s"] = step / (double)ParkSession.Hz;
                Non(seen != 50 || served != 50 || sim.State.returned != 50 || !sim.CoachAvailable,
                    $"car à {id} · {seen} descentes, {served} entrées, {sim.State.returned} retours");
                w = sim.Wallet;
                w.RememberReturn(600,3600);
                Non(w.TriplePrice != 25 || w.Collect(w.ticket,3,ref cash),"×3 sans provision");
                Non(!w.DeliverVerified("gems_25","commande") || w.DeliverVerified("gems_25","commande"),"achat en double");
                long before = cash;
                Non(!w.Collect(w.ticket,3,ref cash) || cash - before != 1200 || w.Collect(w.ticket,2,ref cash),"retour payé deux fois");
                sim = new ParkSession(s,copie(sim.State));
                Non(sim.Wallet.gems != Tycoon.Commerce.GuestWallet.Welcome || sim.Wallet.DeliverVerified("gems_25","commande"), "relecture de la boutique");
            }
        }

        // Fichiers : coupure pendant l'écriture, fichier tronqué, contenu altéré.
        string dossier = Path.Combine(Path.GetTempPath(), "banc-" + Guid.NewGuid().ToString("N"));
        try
        {
            using (var r = new RevisionStore(dossier)) { r.Load<string>(x => x); r.Save("un"); r.Save("deux"); r.Save("trois"); }
            string recent = Path.Combine(dossier, "parc-a.sav");
            using (var r = new RevisionStore(dossier)) Non(r.Load<string>(x => x) != "trois", "la sauvegarde la plus récente n'est pas relue");
            File.WriteAllBytes(recent, File.ReadAllBytes(recent).Take(20).ToArray());
            using (var r = new RevisionStore(dossier)) Non(r.Load<string>(x => x) != "deux" || !r.Recovered, "une sauvegarde tronquée fait perdre la précédente");
        }
        finally { if (Directory.Exists(dossier)) Directory.Delete(dossier, true); }

        // Chaque amélioration change un chiffre que le joueur voit.
        var neuf = new ParkSession(s);
        for (int i = 0; i < s.facilities.Length; i++)
        {
            var f = s.facilities[i];
            for (int n = 1; n < f.levels.Length; n++) Non(Pareil(neuf.Preview(i, n, 1, 1), neuf.Preview(i, n + 1, 1, 1)), $"{f.id} niveau {n + 1} ne change rien");
            for (int n = 1; n <= f.speedCosts.Length; n++) Non(neuf.Preview(i, 3, n, 1).PerMinute >= neuf.Preview(i, 3, n + 1, 1).PerMinute, $"{f.id} : le cran {n} du personnel ne change rien");
            for (int n = 1; n <= f.fareCosts.Length; n++) Non(f.fare > 0 && neuf.Preview(i, 3, 1, n).Fare >= neuf.Preview(i, 3, 1, n + 1).Fare, $"{f.id} : le cran {n} de qualité ne change rien");
        }

        // Nouvelle saison : le parc repart, la partie reste valide.
        var saison = Riche(s);
        saison.State.visitors.Clear();
        saison.State.cars.Clear();
        foreach (var f in saison.State.facilities) f.level = s.facilities.First(x => x.id == f.id).levels.Length;
        saison.State.zones = s.zones.Length;
        saison = new ParkSession(s, copie(saison.State));
        int billetsRestants=0;
        if(saison.HasEvent)
        {
            saison.Wallet.queue=Tycoon.Commerce.GuestWallet.CoachSize;
            for (int k=0;k<160*ParkSession.Hz && saison.UnservedGroup>46;k++) saison.Step();
            billetsRestants=saison.UnservedGroup;
            Non(billetsRestants>=50 || billetsRestants<=0,"car partiellement servi introuvable");
            saison.Wallet.gems=137;
        }
        Non(!saison.StartSeason(), "la nouvelle saison ne démarre pas");
        if(saison.HasEvent)
            Non(saison.Wallet.gems!=137 || saison.Wallet.queue!=billetsRestants,"solde ou tickets en attente perdus à la nouvelle saison");
        saison=new ParkSession(s,copie(saison.State));
        for (int k = 0; k < 240 * ParkSession.Hz; k++) saison.Step();
        Non(saison.State.served < 10, "la nouvelle saison reste vide");
        new ParkSession(s, copie(saison.State));
        return new { defauts, mesures };
    }

    static void CyclesPendantTravaux(ParkSpec site, Action<bool, string> non)
    {
        const int maintenant = 200, assise = 190, finTravaux = 210;
        for (int i = 0; i < site.facilities.Length; i++)
        {
            var manège = site.facilities[i];
            if (!manège.batch || manège.role != "activity" || manège.levels.Length < 2 || manège.levels[0].slots < 2)
                continue;
            var état = new ParkState
            {
                site = site.id, tick = maintenant, zones = site.zones.Length,
                nextCarAt = long.MaxValue, nextVisitor = 1,
                facilities = Array.ConvertAll(site.facilities, f => new FacilityState { id = f.id, level = f.openLevel })
            };
            var étatManège = état.facilities[i];
            étatManège.level = 1;
            étatManège.finishAt = finTravaux;
            var visiteur = new Visitor
            {
                id = 1, goal = i, slot = 0, level = 1, phase = Phase.Seated,
                since = assise, from = manège.door, to = manège.door, epoch = 1, paid = true, wants = 1
            };
            état.visitors.Add(visiteur);
            var parc = new ParkSession(site, état);
            long départ = assise + 2 * ParkSession.Hz;
            while (parc.Tick < départ && visiteur.phase == Phase.Seated)
                parc.Step();
            non(visiteur.phase != Phase.Ride || visiteur.since != départ || !parc.Building(i),
                $"{manège.id} : un chantier modifie le départ partiel");
        }
    }

    static bool Pareil(ParkSession.Figures a, ParkSession.Figures b) => a.Slots == b.Slots && a.Queue == b.Queue && a.PerMinute == b.PerMinute && a.Fare == b.Fare;

    static ParkSession Riche(ParkSpec s)
    {
        var j = new ParkSession(s);
        j.State.coins = 4_000_000_000_000;
        return j;
    }

    // Les compteurs de places doivent toujours correspondre à des visiteurs vivants.
    static void Reservations(ParkSession j, Action<bool, string> non)
    {
        for (int i = 0; i < j.Site.facilities.Length; i++)
        {
            int marche = 0, dedans = 0;
            foreach (var v in j.Visitors)
            {
                if (v.next == i) marche++;
                non(v.paid && v.goal == j.Gate && v.phase == Phase.Leave && v.next < 0, "un billet est vendu sans place réservée");
                non(v.refused && v.paid, "un visiteur refusé a payé");
                if (v.goal != i) continue;
                if (v.phase == Phase.Walk || v.phase == Phase.Queue) marche++;
                if (v.phase == Phase.Access || v.phase == Phase.Seated || v.phase == Phase.Ride) dedans++;
            }
            non(marche != j.Reserved(i), $"{j.Site.facilities[i].id} : réservation non libérée");
            non(dedans != j.Active(i), $"{j.Site.facilities[i].id} : place occupée par personne");
            non(j.Reserved(i) > Math.Max(1, j.QueuePlaces(i)), $"{j.Site.facilities[i].id} : file au-delà de sa capacité");
        }
    }
}
