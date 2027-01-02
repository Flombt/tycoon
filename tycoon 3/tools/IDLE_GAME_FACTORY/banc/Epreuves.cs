using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MobileTycoon.Park;

// Les situations qui ont bloqué les deux premiers jeux, rejouées sur chaque nouveau jeu.
static class Epreuves
{
    // Un plan peut proposer des détours que le moteur ne pose jamais au sol.
    // Les boucles indépendantes sont comptées sans supposer le réseau connexe.
    static void Reseau(ParkSession jeu, HashSet<(int from, int to, int epoch)> routes,
                        HashSet<(int from, int to, int epoch)> terminees,
                        Dictionary<string, double> mesures, Action<bool, string> non)
    {
        var site = jeu.Site;
        int[] Sens(HashSet<(int from, int to, int epoch)> trajets)
        {
            var sens = new int[site.edges.Length];
            foreach (var r in trajets)
            {
                int fin = r.to;
                // Network.Edges remonte le chemin depuis l'arrivée.
                foreach (int i in jeu.Paths.Edges(r.from, r.to, r.epoch))
                {
                    var e = site.edges[i];
                    sens[i] |= e.b == fin ? 1 : 2;
                    fin = e.b == fin ? e.a : e.b;
                    non(!jeu.Walked(i), "un itinéraire utilise un chemin absent du parc final");
                }
                non(fin != r.from, "un itinéraire ne rejoint pas son point de départ dans le graphe");
            }
            return sens;
        }
        void Compter(string etat, Func<int, bool> retenir)
        {
            int[] parent = Enumerable.Range(0, site.nodes.Length).ToArray();
            int Racine(int n) { while (n != parent[n]) n = parent[n]; return n; }
            int chemins = 0, boucles = 0;
            for (int i = 0; i < site.edges.Length; i++)
            {
                if (!retenir(i)) continue;
                chemins++;
                int a = Racine(site.edges[i].a), b = Racine(site.edges[i].b);
                if (a == b) boucles++;
                else parent[b] = a;
            }
            mesures["chemins_" + etat] = chemins;
            mesures["boucles_" + (etat == "termines" ? "terminees" : etat)] = boucles;
        }
        Compter("plan", i => true);
        Compter("ouverts", jeu.Walked);
        var engages = Sens(routes);
        var finis = Sens(terminees);
        Compter("engages", i => engages[i] != 0);
        Compter("termines", i => finis[i] != 0);
        mesures["chemins_deux_sens"] = engages.Count(x => x == 3);
        mesures["chemins_termines_deux_sens"] = finis.Count(x => x == 3);
        // Par arête, conserver l'ouverture puis les deux sens engagés et
        // les deux sens terminés. La relecture reconstruit chaque sous-graphe.
        for (int i = 0; i < site.edges.Length; i++)
            mesures[$"chemin_{i}"] = (jeu.Walked(i) ? 1 : 0) | engages[i] << 1 | finis[i] << 3;
        non(!engages.Any(x => x != 0), "aucun itinéraire de promenade observé");
        non(!finis.Any(x => x != 0) || !terminees.IsSubsetOf(routes), "itinéraires terminés absents ou sans départ observé");
    }

    // Une boucle du graphe peut réunir les passages de plusieurs personnes.
    // Un détour individuel exige les trois arrivées de la même personne.
    sealed class Traversees
    {
        readonly ParkSession jeu;
        readonly Action<bool, string> non;
        readonly long debut;
        readonly float pas;
        readonly List<(Visitor v, int de, int vers, int epoch, long depuis, float avance)> marche = new();
        readonly List<(Visitor v, int service)> sorties = new();
        readonly HashSet<(int from, int to, int epoch)> terminees = new();
        readonly Dictionary<Visitor, Promenade> suivis = new();
        readonly Dictionary<(int halte, int retour), int> passages = new();
        readonly Func<ParkState, ParkState> copie;
        readonly HashSet<string> reprises = new();
        ParkSpec sansPromenade;
        long supplementMax;

        sealed class Promenade
        {
            public int origine, halte, sortie, epoch, retour = -1;
            public long depart, finPause;
        }

        public Traversees(ParkSession jeu, Action<bool, string> non, Func<ParkState, ParkState> copie)
        {
            this.jeu = jeu;
            this.non = non;
            this.copie = copie;
            debut = jeu.Tick;
            pas = jeu.Site.walkSpeed / ParkSession.Hz;
        }

        public void Avant()
        {
            marche.Clear();
            sorties.Clear();
            foreach (var v in jeu.Visitors)
            {
                if (v.phase == Phase.Leave) sorties.Add((v, v.goal));
                // Écarter les trajets commencés pendant le préchauffage.
                if (v.phase == Phase.Walk && v.since > debut)
                    marche.Add((v, v.from, v.to, v.epoch, v.since, v.along));
                if (!v.leaving || v.goal != ParkSession.Stroll) continue;
                non(!v.paid || v.next >= 0 || v.car != -1 || v.wants > 0,
                    "promenade avant la fin du séjour, avec réservation ou hors navette");
                if (reprises.Count < 3 && suivis.TryGetValue(v, out var p))
                    Reprendre(v, v.phase == Phase.Pause ? "halte" : p.finPause == 0 ? "aller" : "retour");
            }
        }

        void Reprendre(Visitor v, string etape)
        {
            if (!reprises.Add(etape)) return;
            sansPromenade ??= Banc.SansPromenade(jeu.Site);
            foreach (var site in new[] { jeu.Site, sansPromenade })
            {
                var test = new ParkSession(site, copie(jeu.State)) { ArrivalsClosed = true };
                var a = test.Visitors.Single(x => x.id == v.id);
                non(a.phase != v.phase || a.goal != v.goal || a.since != v.since || a.until != v.until ||
                    a.from != v.from || a.to != v.to || a.along != v.along || a.epoch != v.epoch || !a.leaving,
                    "état de la promenade perdu à la reprise · " + etape);
                bool halte = false;
                for (int k = 0; k < 15 * 60 * ParkSession.Hz && a.phase != Phase.Shuttle; k++)
                {
                    if (a.phase == Phase.Pause) halte = true;
                    if (!test.OnPath(a) || a.next >= 0 || a.goal >= 0 || !a.leaving)
                    {
                        non(true, "promenade reprise hors chemin ou réservation indue · " + etape);
                        break;
                    }
                    test.Step();
                }
                non(a.phase != Phase.Shuttle || a.from != site.parking.shuttleNode ||
                    (site == jeu.Site && etape == "aller" && !halte),
                    "promenade reprise sans retour à la navette · " + etape);
                Banc.Reservations(test, non);
            }
        }

        public void Apres()
        {
            foreach (var (v, service) in sorties)
            {
                if (v.phase != Phase.Walk || v.goal != ParkSession.Stroll || !v.leaving) continue;
                non(service == jeu.Gate || v.fare <= 0 || jeu.Site.facilities[service].leave != v.from || v.since != jeu.Tick,
                    "promenade sans sortie de service");
                suivis[v] = new Promenade {
                    origine = v.from, halte = v.to, epoch = v.epoch, depart = jeu.Tick,
                    sortie = v.car >= 0 ? jeu.Site.parking.node : jeu.Site.parking.shuttleNode
                };
            }
            // Arrive peut enchaîner immédiatement sur un autre Walk, voire retirer
            // le visiteur du car de la liste. La référence reste celle du départ.
            foreach (var m in marche)
            {
                var v = m.v;
                if (v.phase == Phase.Walk && v.since == m.depuis) continue;
                var ligne = jeu.Paths.Path(m.de, m.vers, m.epoch);
                if (v.from != m.vers || ligne == null || !(m.avance >= 0 && m.avance <= ligne.Length &&
                    ligne.Length - m.avance <= pas + .0001f))
                {
                    non(true, "itinéraire interrompu ou achevé avant le dernier pas");
                    continue;
                }
                terminees.Add((m.de, m.vers, m.epoch));
                if (suivis.TryGetValue(v, out var p)) Arrivee(v, p, m.de, m.vers, m.depuis);
            }
        }

        void Arrivee(Visitor v, Promenade p, int de, int vers, long depuis)
        {
            if (!v.leaving || v.next >= 0 || !v.paid || v.car == ParkSession.Excursion || v.epoch != p.epoch)
            {
                non(true, "promenade détournée ou réservation prise en chemin");
                suivis.Remove(v);
                return;
            }
            if (p.finPause == 0)
            {
                non(de != p.origine || vers != p.halte || depuis != p.depart || v.phase != Phase.Pause ||
                    v.goal != ParkSession.Stroll || v.until <= jeu.Tick, "halte de promenade sautée");
                p.finPause = v.until;
                return;
            }
            if (p.retour < 0)
            {
                non(de != p.halte || depuis != p.finPause || v.phase != Phase.Walk || v.since != jeu.Tick ||
                    v.goal != ParkSession.Depart || v.to != p.sortie, "retour de promenade sans halte ou sans sortie");
                var retour = jeu.Paths.Edges(de, vers, p.epoch).ToArray();
                non(retour.Length != 1 || jeu.Paths.Edges(p.origine, p.halte, p.epoch).Contains(retour[0]) ||
                    jeu.Paths.Edges(vers, p.sortie, p.epoch).Contains(retour[0]),
                    "traversée de la halte absente ou parcourue en demi-tour");
                p.retour = vers;
                return;
            }
            suivis.Remove(v);
            var direct = jeu.Paths.Path(p.origine, p.sortie, p.epoch);
            if (direct == null || de != p.retour || vers != p.sortie ||
                v.phase != (v.car >= 0 ? Phase.Kerb : Phase.Shuttle))
            {
                non(true, "la promenade ne rejoint pas la sortie de son visiteur");
                return;
            }
            // Même intégration en flottants que la marche directe, au pas près.
            // La durée observée comprend la pause, mais pas l'attente de transport.
            long ecart = jeu.Tick - p.depart;
            for (float distance = 0; distance < direct.Length && ecart > 0; distance += pas) ecart--;
            supplementMax = Math.Max(supplementMax, ecart);
            var cle = (p.halte, p.retour);
            passages.TryGetValue(cle, out int compte);
            passages[cle] = compte + 1;
        }

        public void Bilan(HashSet<(int from, int to, int epoch)> routes, Dictionary<string, double> mesures)
        {
            Reseau(jeu, routes, terminees, mesures, non);
            mesures["promenades_terminees"] = passages.Values.Sum();
            mesures["promenades_reprises"] = reprises.Count;
            non(passages.Count > 0 && reprises.Count != 3, "reprise absente à une étape de promenade");
            mesures["promenades_haltes"] = passages.Keys.Select(c => c.halte).Distinct().Count();
            mesures["promenades_supplement_s"] = supplementMax / (double)ParkSession.Hz;
            foreach (var p in passages)
                mesures[$"promenades_halte_{p.Key.halte}_retour_{p.Key.retour}"] = p.Value;
            // Une promenade en cours à la fin des quarante minutes ne vaut ni
            // arrivée ni échec. La vidange du parc vérifie ensuite son retour.
            non(suivis.Keys.Any(v => !jeu.Visitors.Contains(v)), "un promeneur quitte le parc sans terminer son trajet");
            mesures["promenades_en_cours"] = suivis.Count;
        }
    }

    // Même fermeture pour les essais de trente et quarante minutes.
    // Le premier a seulement besoin du temps de vidange ou d'un échec.
    internal static int Fermer(ParkSession plein, int limite)
    {
        bool echec = false;
        int vide = Fermer(plein, limite, null, (faute, _) => echec |= faute);
        return echec ? -1 : vide;
    }

    static int Fermer(ParkSession plein, int limite, Sorties sorties, Action<bool, string> Non)
    {
        // Couper les nouveaux groupes. Les voitures engagées déposent encore leurs occupants
        // et les navettes continuent à reprendre les visiteurs devant le parc.
        plein.ArrivalsClosed = true;
        int voitures = plein.State.nextCar;
        int attendus = plein.State.nextVisitor + plein.State.cars.Sum(c => c.toDrop) + plein.Wallet.queue;
        int vide = 0;
        bool EnCours() => plein.Visitors.Count > 0 || plein.State.cars.Count > 0 ||
            plein.State.coachArrival != 0 || plein.Wallet.queue > 0;
        while (vide < limite && EnCours()) { plein.Step(); sorties?.Relever(plein); vide++; }
        Non(plein.State.nextCar != voitures || plein.State.nextVisitor != attendus, "arrivées après fermeture différentes des déposes engagées");
        Non(EnCours(), $"parc encore occupé après {limite / ParkSession.Hz} s de fermeture · {plein.Visitors.Count} visiteurs dont {plein.Visitors.Count(v => v.car == -1)} de la navette, {plein.State.cars.Count} voitures");
        Banc.Reservations(plein, Non);
        for (int i = 0; i < plein.Site.facilities.Length; i++)
            Non(plein.Waiting(i) != 0 || plein.Active(i) != 0 || plein.Reserved(i) != 0, $"{plein.Site.facilities[i].id} reste engagé après fermeture");
        return vide;
    }

    public static object Tout(ParkSpec s, Func<ParkState, ParkState> copie)
    {
        var defauts = new List<string>();
        var mesures = new Dictionary<string, double>();
        void Non(bool faute, string quoi) { if (faute && !defauts.Contains(quoi)) defauts.Add(quoi); }
        CyclesPendantTravaux(s, Non);

        Navettes(s, copie, Non, mesures);
        var sorties = new Sorties();
        Cycles(s, copie, Non, mesures, sorties);

        // Chaque niveau de chaque installation, sous forte affluence, avec des travaux lancés en plein service.
        var plein = Riche(s);
        int gratuits = 0;
        plein.Changed += e =>
        {
            if (e.Kind != ParkEventKind.Sale || s.facilities[e.Index].fare != 0) return;
            gratuits++;
            Non(e.Coins != 0, $"{s.facilities[e.Index].id} · une visite gratuite rapporte des pièces");
        };
        var foule = new Crowd();
        var itineraires = new HashSet<(int from, int to, int epoch)>();
        var traversees = new Traversees(plein, Non, copie);
        var vu = new Dictionary<int, (long depuis, Phase phase, int but, float ou)>();
        var positions = new Dictionary<int, P3>();
        int servisAvant = 0;
        double saut = 0, sautAcces = 0;
        string ou = "";
        for (int k = 0; k < 40 * 60 * ParkSession.Hz; k++)
        {
            traversees.Avant();
            plein.Step();
            traversees.Apres();
            if (k % (4 * ParkSession.Hz) == 0)
                for (int i = 0; i < s.facilities.Length; i++)
                    foreach (var q in new[] { Upgrade.Level, Upgrade.Zone, Upgrade.Speed, Upgrade.Parking })
                    {
                        var o = plein.Quote(q, q == Upgrade.Zone ? Math.Min(plein.State.zones, s.zones.Length - 1) : i);
                        if (o.Available && (q != Upgrade.Level || (k / (4 * ParkSession.Hz) + i) % 9 == 0)) plein.Buy(o);
                    }
            for (int i = 0; i < s.facilities.Length; i++)
                if (!JaugeValide(plein.BuildProgress(i), plein.State.facilities[i].finishAt != 0))
                    Non(true, $"{s.facilities[i].id} · progression des travaux incohérente avec l'ouverture");
            foule.Step(plein);
            sorties.Relever(plein);
            var vivants = new HashSet<int>();
            foreach (var v in plein.Visitors)
            {
                vivants.Add(v.id);
                if (v.phase == Phase.Walk && v.since == plein.Tick)
                    itineraires.Add((v.from, v.to, v.epoch));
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
            if (k % 30 == 0) Banc.Reservations(plein, Non);
        }
        traversees.Bilan(itineraires, mesures);
        // Toutes les places de tous les niveaux, sans attendre qu'un visiteur passe par la mauvaise.
        float enjambee = plein.MesurerPasParking(out var endroit);
        mesures["pas_max_parking"] = Math.Round(enjambee, 3);
        Non(enjambee > .13f, $"un piéton du parking avance de {enjambee:0.00} m d'une image à l'autre ({endroit})");
        float passage = plein.MesurerMargeParking(out var etroit);
        mesures["passage_etroit_m"] = Math.Round(passage, 3);
        Non(passage < .03f, $"une voiture frôle une place occupée à {passage:0.00} m ({etroit})");
        mesures["pas_max"] = Math.Round(saut, 3);
        Non(saut > .13, $"un visiteur saute de {saut:0.00} m d'une image à l'autre ({ou})");
        Non(sautAcces > .6, $"un passager avance de {sautAcces:0.00} m par pas");
        mesures["pas_max_activite"] = Math.Round(sautAcces, 3);
        mesures["superposes"] = Math.Round(foule.Close / (double)Math.Max(1, foule.Seen), 4);
        mesures["visiteurs"] = plein.Visitors.Count;
        mesures["services_gratuits"] = gratuits;
        Non(s.facilities.Any(f => f.fare == 0) && gratuits == 0, "aucun service gratuit observé");
        Non(plein.State.facilities.Any(f => f.level < s.facilities.First(x => x.id == f.id).levels.Length), "un niveau n'a jamais pu être construit : " +
            string.Join(", ", plein.State.facilities.Where(f => f.level < s.facilities.First(x => x.id == f.id).levels.Length).Select(f => f.id)));
        foreach (var f in plein.State.facilities) Non(f.served == 0, $"{f.id} n'a servi personne en quarante minutes");
        Non(mesures["superposes"] > .035, $"{mesures["superposes"]:P1} des marcheurs se superposent");

        int vide = Fermer(plein, 60 * 60 * ParkSession.Hz, sorties, Non);
        sorties.Bilan(s, Non, mesures);
        mesures["vide_min"] = Math.Round(vide / 60.0 / ParkSession.Hz, 1);
        mesures["visiteurs_restants"] = plein.Visitors.Count;
        mesures["voitures_restantes"] = plein.State.cars.Count;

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
        for (int essai = 1; essai <= s.parking.levels.Length + Tirages; essai++)
        {
            int niveau = Math.Min(essai, s.parking.levels.Length);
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
            long sortieMax = 0;
            int pietonMax = 0;
            for (int k = 0; k < 420 * ParkSession.Hz; k++)
            {
                if (route.State.nextCarAt > route.Tick + 45) route.State.nextCarAt = route.Tick + 45;
                // deux fois, tout le monde veut rentrer en même temps
                if (k == 120 * ParkSession.Hz || k == 300 * ParkSession.Hz) foreach (var v in route.Visitors) if (v.paid) v.wants = 0;
                route.Step();
                if (!JaugeValide(route.ParkingBuildProgress, route.State.parkingAt != 0))
                    Non(true, $"parking N{niveau} · jauge incohérente avec l'ouverture");
                foreach (var c in route.State.cars)
                {
                    if (c.phase == CarPhase.Leaving) parties.Add(c.id);
                    if (c.phase == CarPhase.Parked && c.away == 0 && c.toDrop == 0) sortieMax = Math.Max(sortieMax, route.Tick - c.until);
                }
                if (k % 3 != 0) continue;
                float jeu = route.Clearance(route.Tick * ParkSession.StepSeconds, out string qui);
                marge = Math.Min(marge, jeu);
                Non(jeu < 0, $"parking N{route.State.parkingLevel} : {qui} se touchent à {jeu:0.00} m");
                foreach (var v in route.Visitors)
                {
                    if (v.phase == Phase.Kerb) { attente[v.id] = attente.GetValueOrDefault(v.id) + 3; pietonMax = Math.Max(pietonMax, attente[v.id]); }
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
            bloquee = Math.Max(bloquee, sortieMax);
            plus_longue_attente = Math.Max(plus_longue_attente, pietonMax);
            var prefix = $"parking_depart_N{niveau}_";
            void Record(string champ, double valeur)
            {
                string cle = prefix + champ;
                double secondes = Math.Round(valeur / ParkSession.Hz, 1);
                mesures[cle] = Math.Max(mesures.GetValueOrDefault(cle), secondes);
                if (niveau == s.parking.levels.Length)
                    mesures[$"{prefix}tirage{essai - niveau + 1}_{champ}"] = secondes;
            }
            Record("sortie_s", sortieMax);
            Record("passage_s", pietonMax);
            if (niveau < s.parking.levels.Length) Non(route.State.parkingLevel != niveau + 1, $"parking N{niveau} : les travaux ne se terminent pas");
        }
        mesures["jeu_minimal_m"] = Math.Round(marge, 2);
        mesures["departs_de_voitures"] = passages;
        mesures["attente_au_passage_s"] = Math.Round(plus_longue_attente / (double)ParkSession.Hz, 1);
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
            if (k > 300 * ParkSession.Hz && k < 600 * ParkSession.Hz && k % 12 == 0 && foules.Visitors.Count < 200)
            {
                var nouveau = new Visitor { id = ++foules.State.nextVisitor, from = s.parking.shuttleNode, to = s.facilities[foules.Gate].door, epoch = foules.State.zones, goal = ParkSession.Stroll, phase = Phase.Pause, wants = 3, since = foules.Tick, until = foules.Tick + 1 };
                typeof(Visitor).GetField("born")?.SetValue(nouveau, foules.Tick);
                foules.State.visitors.Add(nouveau);
            }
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
                        foules.Reserved(j) < foules.QueuePlaces(j) && (foules.Takes(j) < 0 || foules.Stock(foules.Takes(j)) >= s.facilities[j].takesCount)) moins =     // une file pleine ou un atelier sans matière ne peut recevoir personne
                        Math.Min(moins, foules.Expected(j));
                Non(moins < int.MaxValue && foules.Expected(v.next) - 1 > moins + 3, $"{s.facilities[v.next].id} reçoit un visiteur alors qu'une activité a moins de monde");
            }
            if (k % 15 == 0) Banc.Reservations(foules, Non);
        }
        mesures["refuses"] = refuses;
        Non(refuses == 0, "l'affluence n'a fait refuser personne : le cas n'est pas éprouvé");
        for (int k = 0; k < 420 * ParkSession.Hz; k++) foules.Step();
        Non(foules.Visitors.Count(v => v.refused && !v.leaving) > 3, "des visiteurs refusés restent à l'accueil");

        Production(s, copie, Non, mesures);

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
        if (!string.IsNullOrWhiteSpace(s.eventName))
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
                string id = full ? "maximum" : "ouverture";
                int seen = 0, served = 0, lastDrop = 0, lastReturn = 0;
                var programme = new Dictionary<int, int>();
                void Sale(ParkEvent e)
                {
                    if (e.Kind != ParkEventKind.Sale) return;
                    var client = sim.Visitors.FirstOrDefault(v => v.id == e.Visitor);
                    if (client == null || client.car != ParkSession.Excursion) return;
                    if (e.Index == sim.Gate) served++;
                    else
                    {
                        Non(!programme.TryGetValue(client.id, out var reste) || client.wants > reste,
                            $"car à {id} · programme prolongé pour le visiteur {client.id} à {s.facilities[e.Index].id}");
                    }
                    programme[client.id] = client.wants;
                }
                sim.Changed += Sale;
                // Un car bloqué ne bouge plus. Un parc plein, lui, le vide lentement : on juge l'arrêt, pas la durée.
                int step = 0, bouge = 0, compte = 0;
                for (; step < 60*60*ParkSession.Hz && step - bouge < 60*12*ParkSession.Hz && !sim.CoachAvailable; step++)
                {
                    sim.Step();
                    if (step + 1 == ParkSession.Hz * 19 || step + 1 == ParkSession.Hz * 43)
                    {
                        var avant = sim.State;
                        var groupe = avant.visitors.Where(v => v.car == ParkSession.Excursion).Select(v => (v.id, v.wants)).ToArray();
                        sim = new ParkSession(s,copie(sim.State));
                        Non(sim.State.seed != avant.seed || sim.State.delivered != avant.delivered || sim.State.returned != avant.returned ||
                            sim.Wallet.queue != avant.wallet.queue || !groupe.SequenceEqual(sim.Visitors
                                .Where(v => v.car == ParkSession.Excursion).Select(v => (v.id, v.wants))),
                            $"car à {id} · tirage, passagers ou programme altérés à la reprise à {(step + 1) / ParkSession.Hz} s");
                        sim.Changed += Sale;
                    }
                    if (sim.State.delivered > seen) lastDrop = step + 1;
                    if (lastReturn == 0 && sim.State.returned == 50) lastReturn = step + 1;
                    seen = Math.Max(seen,sim.State.delivered);
                    if (sim.State.delivered + sim.State.returned != compte) { compte = sim.State.delivered + sim.State.returned; bouge = step; }
                }
                mesures["excursion_" + id + "_s"] = step / (double)ParkSession.Hz;
                mesures["excursion_" + id + "_derniere_descente_s"] = lastDrop / (double)ParkSession.Hz;
                mesures["excursion_" + id + "_dernier_retour_s"] = lastReturn / (double)ParkSession.Hz;
                if (seen != 50 || served != 50 || programme.Count != 50 || sim.State.returned != 50 || !sim.CoachAvailable)
                {
                    var encore = sim.Visitors.Where(v => v.car == ParkSession.Excursion)
                        .Select(v => $"{v.id} {v.phase} vers {(v.goal >= 0 ? s.facilities[v.goal].id : "le quai")}");
                    Non(true, $"car à {id} · {seen} descentes, {served} entrées, {sim.State.returned} retours · {string.Join(", ", encore)}");
                }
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
            if (f.fare == 0)
                Non(!neuf.Quote(Upgrade.Fare, i).Max || neuf.Preview(i, f.levels.Length, 1, f.fareCosts.Length + 1).Fare != 0,
                    $"{f.id} · tarif ou offre payante sur une halte gratuite");
            for (int n = 1; n <= f.fareCosts.Length; n++) Non(f.fare > 0 && neuf.Preview(i, 3, 1, n).Fare >= neuf.Preview(i, 3, 1, n + 1).Fare, $"{f.id} : le cran {n} de qualité ne change rien");
        }

        // Nouvelle saison : le parc repart, la partie reste valide.
        var saison = Riche(s);
        saison.State.visitors.Clear();
        saison.State.cars.Clear();
        foreach (var f in saison.State.facilities) f.level = s.facilities.First(x => x.id == f.id).levels.Length;
        saison.State.zones = s.zones.Length;
        saison = new ParkSession(s, copie(saison.State));
        Prolongations(s, saison, copie, Non, mesures);
        int billetsRestants=0;
        if(saison.HasEvent)
        {
            saison.Wallet.queue=Tycoon.Commerce.GuestWallet.CoachSize;
            for (int k=0;k<160*ParkSession.Hz && saison.UnservedGroup>46;k++) saison.Step();
            billetsRestants=saison.UnservedGroup;
            Non(billetsRestants>=50 || billetsRestants<=0,"car partiellement servi introuvable");
            saison.Wallet.gems=137;
        }
        // Une minute achetée reste une minute jouable, même si le préremplissage
        // de la nouvelle saison simule davantage de temps.
        const int reliquat = 60 * ParkSession.Hz;
        saison.State.coins = 1000;
        saison.State.boostThrough = saison.Tick + reliquat;
        var ancienDevis = saison.QuoteBoost();
        Non(!saison.StartSeason(), "la nouvelle saison ne démarre pas");
        mesures["saison_bonus_pas"] = saison.BoostTicksLeft;
        Non(saison.BoostTicksLeft != reliquat, "le changement de saison altère la durée du bonus");
        if(saison.HasEvent)
            Non(saison.Wallet.gems!=137 || saison.Wallet.queue!=billetsRestants,"solde ou tickets en attente perdus à la nouvelle saison");
        var continuee = saison;
        saison = new ParkSession(s, copie(continuee.State));
        Non(saison.BoostTicksLeft != reliquat, "bonus de la nouvelle saison perdu à la reprise");
        for (int k = 1; k <= reliquat; k++)
        {
            continuee.Step();
            saison.Step();
            Non(continuee.BoostTicksLeft != reliquat - k || saison.BoostTicksLeft != reliquat - k,
                "échéance du bonus décalée en partie continue ou rechargée");
        }
        // Conserver l'objet d'origine et garantir la provision pour isoler le refus
        // du devis. Une recharge seule perdrait la référence et masquerait le défaut.
        continuee.State.coins = 1000;
        Non(continuee.CanBoost(ancienDevis) || continuee.BuyBoost(ancienDevis) || continuee.Coins != 1000,
            "devis de la saison précédente encore utilisable après expiration");
        Non(!continuee.BuyBoost(continuee.QuoteBoost()), "nouveau devis refusé après expiration");
        for (int k = reliquat; k < 240 * ParkSession.Hz; k++) saison.Step();
        Non(saison.State.served < 10, "la nouvelle saison reste vide");
        new ParkSession(s, copie(saison.State));
        return new { defauts, mesures };
    }

    // Chaîne de production : aucun bien ne sort de nulle part ni ne se perd en silence, une file n'attend jamais une matière,
    // un atelier privé de matière ne reçoit personne et repart dès la livraison suivante.
    static void Production(ParkSpec s, Func<ParkState, ParkState> copie, Action<bool, string> non, Dictionary<string, double> mesures)
    {
        if (s.goods.Length == 0) return;
        var j = Riche(s);
        void Ouvrir()
        {
            for (int i = 0; i < s.facilities.Length; i++) { var o = j.Quote(Upgrade.Level, i); if (o.Available && j.State.facilities[i].level < 2) j.Buy(o); }
            if (j.State.zones < s.zones.Length) { var z = j.Quote(Upgrade.Zone, j.State.zones); if (z.Available) j.Buy(z); }
            // Un parc entièrement ouvert ne vit pas avec le parking du premier jour : il grandit avec les quartiers.
            if (j.State.parkingLevel < 1 + 2 * (j.State.zones - 1)) { var p = j.Quote(Upgrade.Parking, 0); if (p.Available) j.Buy(p); }
        }
        var avant = new Dictionary<int, (int but, int suite)>();
        var attendu = (int[])j.State.stocks.Clone();
        var pris = new int[s.goods.Length];
        var ventes = new int[s.facilities.Length];
        int manques = 0, pleins = 0;
        void Vente(ParkEvent e) { if (e.Kind == ParkEventKind.Sale) ventes[e.Index]++; }
        j.Changed += Vente;
        foreach (var v in j.Visitors) avant[v.id] = (v.goal, v.next);
        int duree = 30 * 60 * ParkSession.Hz;
        for (int k = 0; k < duree; k++)
        {
            if (k % 90 == 0) Ouvrir();
            // Panne : la réserve se vide d'un coup, au milieu du service.
            if (k == duree / 3) for (int g = 0; g < s.goods.Length; g++) j.State.stocks[g] = 0;
            var stock = (int[])j.State.stocks.Clone();
            var vendu = (int[])ventes.Clone();
            var place = Enumerable.Range(0, s.goods.Length).Select(j.Room).ToArray();
            j.Step();
            Array.Clear(pris, 0, pris.Length);
            foreach (var v in j.Visitors)
            {
                var a = avant.TryGetValue(v.id, out var x) ? x : (-9, -1);
                int neuf = v.next >= 0 && v.next != a.Item2 ? v.next : v.goal >= 0 && v.goal != a.Item1 && v.goal != a.Item2 && v.goal != j.Gate ? v.goal : -1;
                // refaire deux fois la même activité : un nouveau trajet commence
                if (neuf < 0 && v.goal >= 0 && v.goal == a.Item1 && v.goal != j.Gate && v.phase == Phase.Walk && v.since == j.Tick && v.along == 0) neuf = v.goal;
                if (neuf >= 0 && j.Takes(neuf) >= 0) pris[j.Takes(neuf)] += s.facilities[neuf].takesCount;
                avant[v.id] = (v.goal, v.next);
            }
            for (int g = 0; g < s.goods.Length; g++)
            {
                int fait = 0;
                for (int i = 0; i < s.facilities.Length; i++) if (j.Gives(i) == g) fait += (ventes[i] - vendu[i]) * s.facilities[i].givesCount;
                int plein = Math.Max(place[g], j.Room(g));
                non(j.Stock(g) < 0, $"stock de {s.goods[g].id} négatif");
                non(j.Stock(g) > plein, $"stock de {s.goods[g].id} au-delà de la réserve");
                non(j.Stock(g) > stock[g] - pris[g] + fait, $"du bien {s.goods[g].id} apparaît sans avoir été fabriqué");
                non(j.Stock(g) < Math.Min(plein, stock[g] + fait) - pris[g] - (fait > 0 ? pris[g] : 0), $"du bien {s.goods[g].id} disparaît");
                if (fait > 0 && j.Stock(g) == plein) pleins++;
            }
            for (int i = 0; i < s.facilities.Length; i++) if (j.State.facilities[i].level > 0 && !j.Supplied(i)) manques++;
            if (k == duree / 2)
            {
                var b = new ParkSession(s, copie(j.State));
                non(!b.State.stocks.SequenceEqual(j.State.stocks) || !b.State.made.SequenceEqual(j.State.made), "les stocks changent à la reprise");
            }
        }
        for (int i = 0; i < s.facilities.Length; i++)
            non(j.Takes(i) >= 0 && ventes[i] == 0, $"{s.facilities[i].id} n'a jamais reçu de matière");
        for (int g = 0; g < s.goods.Length; g++) mesures["fabrique_" + s.goods[g].id] = j.Made(g);
        mesures["ateliers_en_attente"] = Math.Round(manques / (double)duree, 2);
        mesures["reserves_pleines"] = pleins;

        // Une partie enregistrée avant la chaîne de production reste lisible.
        var ancienne = copie(j.State);
        ancienne.stocks = null;
        ancienne.made = null;
        var relue = new ParkSession(s, ancienne);
        non(relue.State.stocks.Length != s.goods.Length, "une ancienne sauvegarde perd ses stocks");
        // Un parking ou des chemins redessinés par une mise à jour : la partie s'ouvre avec tout son progrès.
        foreach (bool parking in new[] { true, false })
        {
            var autreCarte = copie(j.State);
            if (parking) foreach (var c in autreCarte.cars) c.stall += 1000000;
            else foreach (var v in autreCarte.visitors) v.from = 1000000;
            if (parking ? autreCarte.cars.Count == 0 : autreCarte.visitors.Count == 0) continue;
            long pieces = autreCarte.coins;
            string batis = string.Join(",", autreCarte.facilities.Select(f => f.level));
            try
            {
                var reprise = new ParkSession(s, autreCarte);
                non(reprise.State.coins != pieces || string.Join(",", reprise.State.facilities.Select(f => f.level)) != batis,
                    "une carte redessinée fait perdre le progrès");
                int venues = reprise.State.nextCar;
                for (int n = 0; n < ParkSession.Hz * 120; n++) reprise.Step();
                non(reprise.State.nextCar == venues, "aucune voiture ne revient après une carte redessinée");
            }
            catch (FormatException e) { non(true, "une carte redessinée refuse la partie : " + e.Message); }
        }
        for (int k = 0; k < 60 * ParkSession.Hz; k++) relue.Step();
    }

    static bool JaugeValide(float progression, bool travaux) =>
        travaux ? progression >= 0 && progression < 1 : progression == 1;

    // Un seul pas après la reprise du dernier client, sans nouvelle arrivée.
    // Trois tirages, sous les deux seuils, entre eux et au-dessus des deux.
    static void Prolongations(ParkSpec s, ParkSession parcVide, Func<ParkState, ParkState> copie,
                              Action<bool, string> non, Dictionary<string, double> mesures)
    {
        foreach (var (role, seuil) in new[] { ("food", .35f), ("rest", .5f) })
        {
            int i = Array.FindIndex(s.facilities, f => f.role == role);
            if (i < 0) continue;
            int essais = 0;
            foreach (uint graine in new uint[] { 1, 25, 40 })
            foreach (bool car in new[] { false, true })
            {
                if (car && !parcVide.HasEvent) continue;
                var etat = copie(parcVide.State);
                var lieu = s.facilities[i];
                etat.tick = Math.Max(etat.tick, 1);
                if (car)
                {
                    etat.coachArrival = 1;
                    etat.delivered = Tycoon.Commerce.GuestWallet.CoachSize;
                    etat.returned = etat.delivered - 1;
                }
                var client = new Visitor { id = ++etat.nextVisitor, phase = Phase.Ride, paid = true, wants = 0,
                    goal = i, slot = 0, level = etat.facilities[i].level, from = lieu.door, to = lieu.door, epoch = etat.zones,
                    car = car ? ParkSession.Excursion : -1, until = etat.tick + 1, fare = lieu.fare };
                etat.visitors.Add(client);
                var jeu = new ParkSession(s, etat) { ArrivalsClosed = true };
                etat.seed = graine;
                bool bonus = jeu.Random() < seuil;
                uint attendu = etat.seed;
                etat.seed = graine;
                int ventes = etat.facilities[i].served;
                jeu.Step();
                non(jeu.Visitors.Count != 1 || client.phase != Phase.Leave || etat.facilities[i].served != ventes + 1 ||
                    client.wants != (bonus && !car ? 1 : 0) || etat.seed != attendu,
                    $"{lieu.id} · vente, prolongation ou tirage incorrect ({(car ? "car" : "individuel")}, graine {graine})");
                essais++;
            }
            mesures[$"prolongations_{role}_essais"] = essais;
        }
    }

    // Une rotation sans voitures ni saturation du parc, puis la suivante en sortie seule.
    // La personne en trop doit rester au quai jusqu'au prochain véhicule, même après la reprise.
    static void Navettes(ParkSpec s, Func<ParkState, ParkState> copie, Action<bool, string> non, Dictionary<string, double> mesures)
    {
        var depart = new ParkSession(s).State;
        depart.cars.Clear();
        depart.visitors.Clear();
        depart.nextCarAt = long.MaxValue;
        for (int niveau = 1; niveau <= s.parking.levels.Length; niveau++)
        {
            var palier = s.parking.levels[niveau - 1];
            int places = palier.shuttleSeats, quai = s.parking.shuttleNode;
            if (places == 0) continue;
            int periode = (int)Math.Round(palier.shuttleSeconds * ParkSession.Hz);
            var etat = copie(depart);
            etat.parkingLevel = niveau;
            etat.tick = Math.Max(etat.tick, periode);
            etat.shuttleAt = etat.tick + 1 - periode;
            // Deliberately test a rotation whose admission cooldown has elapsed.
            // The real cadence and empty opening are checked independently by Flux.
            // Anciennes copies sans arrivée à vide ni délai entre groupes.
            typeof(ParkState).GetField("opening")?.SetValue(etat, false);
            typeof(ParkState).GetField("nextBusArrival")?.SetValue(etat, 1L);
            for (int n = 0; n <= places; n++)
                etat.visitors.Add(new Visitor { id = ++etat.nextVisitor, phase = Phase.Shuttle, goal = ParkSession.Depart,
                    leaving = true, paid = true, car = -1, from = quai, to = quai, epoch = 1, along = n * .62f });
            int dernier = etat.nextVisitor;
            if (niveau < s.parking.levels.Length)
            {
                // Échéance au premier pas de l'arrêt. L'extension doit attendre la navette.
                var attente = new ParkSession(s, copie(etat)) { ArrivalsClosed = true };
                attente.State.parkingAt = attente.Tick + 1;
                attente.Step();
                non(attente.State.parkingLevel != niveau || attente.State.parkingAt == 0 ||
                    !JaugeValide(attente.ParkingBuildProgress, true),
                    $"parking N{niveau} · travaux annoncés terminés avec la navette à quai");
            }
            var trajet = new ParkSession(s, etat);
            int montees = 0, descentes = 0;
            bool reparti = false, revenu = false, repris = false;
            for (int k = 0; k < periode; k++)
            {
                int avant = trajet.Visitors.Count, id = trajet.State.nextVisitor;
                trajet.Step();
                int arrives = trajet.State.nextVisitor - id, retours = avant + arrives - trajet.Visitors.Count;
                descentes += arrives;
                montees += retours;
                bool visible = trajet.Shuttle(trajet.Tick * ParkSession.StepSeconds, out var pose);
                float ecart = pose.At.x - s.parking.shuttleX;
                if (visible && ecart < -.1f) reparti = true;
                if (visible && ecart > .1f && reparti) revenu = true;
                non((arrives > 0 || retours > 0) && (!visible || Math.Abs(ecart) > .001f),
                    $"navette N{niveau} · échange de passagers hors arrêt au pas {k}");
                if (arrives > 0 && !repris) { repris = true; trajet = new ParkSession(s, copie(trajet.State)); }
            }
            mesures[$"navette_N{niveau}_descentes"] = descentes;
            mesures[$"navette_N{niveau}_retours"] = montees;
            non(!reparti || !revenu, $"navette N{niveau} · rotation incomplète");
            // Une navette arrive au moins à moitié pleine et repart pleine quand assez de monde l'attend.
            non(descentes > places || descentes < (places + 1) / 2 || montees != places,
                $"navette N{niveau} · {places} places, {descentes} descentes, {montees} retours");
            non(!trajet.Visitors.Any(v => v.id == dernier && v.phase == Phase.Shuttle),
                $"navette N{niveau} · la personne excédentaire ne patiente pas");
            trajet.ArrivalsClosed = true;
            for (int k = 0; k < periode; k++) trajet.Step();
            non(trajet.State.nextVisitor != dernier + descentes || trajet.Visitors.Any(v => v.id <= dernier),
                $"navette N{niveau} · la fermeture doit maintenir les retours seuls");
        }
    }

    // On prépare seulement la file. Le moteur attribue chaque place, fait marcher les
    // passagers jusqu'à bord et décide du départ, y compris si le groupe est incomplet.
    static void Cycles(ParkSpec s, Func<ParkState, ParkState> copie, Action<bool, string> non, Dictionary<string, double> mesures, Sorties sorties)
    {
        ParkSession modele = null;
        for (int i = 0; i < s.facilities.Length; i++)
        for (int n = 1; n <= s.facilities[i].levels.Length; n++)
        {
            var f = s.facilities[i];
            var palier = f.levels[n - 1];
            bool elevation = palier.places?.Any(p => p?.mode == "elevation") == true;
            bool manege = palier.places?.Any(p => p?.mode == "manege") == true;
            string mode = elevation ? "elevation" : manege ? "manege" : "cycle";
            string cle = $"{mode}_{f.id}_N{n}";
            void Ecart(bool faute, string cause) { if (faute) non(true, $"{f.id} N{n} · {cause}"); }
            if (!f.batch || f.role != "activity")
            {
                Ecart(elevation || manege, "places de groupe sans départ collectif");
                continue;
            }
            if (elevation && palier.places.Any(p => p?.mode != "elevation" || p.ride?.Length != 9))
            {
                Ecart(true, "élévation sans groupe ou trajet aller-retour");
                continue;
            }
            modele ??= new ParkSession(s);
            int file = modele.Preview(i, n, 1, 1).Queue;
            var etat = copie(modele.State);
            etat.cars.Clear();
            etat.visitors.Clear();
            etat.zones = s.zones.Length;
            etat.goal = s.goals?.Length ?? 0;
            etat.facilities[i] = new FacilityState { id = f.id, level = n };
            for (int k = 0; k < file; k++)
                etat.visitors.Add(new Visitor { id = ++etat.nextVisitor, phase = Phase.Queue, ticket = ++etat.ticket,
                    goal = i, from = f.door, to = f.door, epoch = etat.zones, paid = true, wants = 1,
                    since = etat.tick, along = k * ParkSession.Pitch });
            var direct = new ParkSession(s, etat) { ArrivalsClosed = true };
            long caisse = direct.Coins, revenu = etat.earned, ouverture = direct.Tick;
            Ecart(file == 0 || direct.Waiting(i) != direct.QueuePlaces(i), "file non saturée au départ de l'épreuve");
            var acces = new HashSet<int>();
            var assis = new HashSet<int>();
            long derniereAssise = 0;
            ParkSession chargement = null;
            int departs = 0;
            direct.Changed += e => { if (e.Index == i && e.Kind == ParkEventKind.Started) departs++; };
            for (int k = 0; k < 120 * ParkSession.Hz && departs == 0; k++)
            {
                direct.Step();
                chargement?.Step();
                foreach (var v in direct.Visitors)
                {
                    if (v.goal != i) continue;
                    if (v.phase == Phase.Access) acces.Add(v.id);
                    // Si la dernière place est prise, le moteur passe directement d'Access à Ride.
                    if ((v.phase == Phase.Seated || v.phase == Phase.Ride) && assis.Add(v.id))
                    {
                        Ecart(!acces.Contains(v.id), "passager embarqué sans franchir l'accès");
                        derniereAssise = direct.Tick;
                    }
                }
                if (chargement == null && acces.Count > 0 && departs == 0)
                    chargement = new ParkSession(s, copie(etat)) { ArrivalsClosed = true };
            }
            var groupe = direct.Visitors.Where(v => v.goal == i && v.phase == Phase.Ride).ToArray();
            mesures[cle + "_file"] = file;
            mesures[cle + "_places"] = palier.slots;
            mesures[cle + "_passagers"] = groupe.Length;
            if (groupe.Length == 0) { Ecart(true, "aucun départ depuis la file"); continue; }
            var sieges = groupe.ToDictionary(v => v.id, v => v.slot);
            long debut = direct.Tick, duree = (long)MathF.Round(palier.seconds * ParkSession.Hz);
            if (n < f.levels.Length)
            {
                // Même départ, sur une copie où le chantier arrive à échéance pendant le tour.
                var travaux = new ParkSession(s, copie(etat)) { ArrivalsClosed = true };
                var lot = travaux.State.facilities[i];
                lot.finishAt = travaux.Tick + 1;
                travaux.Step();
                Ecart(!lot.draining || lot.level != n || !JaugeValide(travaux.BuildProgress(i), true),
                    "travaux annoncés terminés avant la sortie des passagers");
            }
            long attente = debut - derniereAssise;
            mesures[cle + "_depart_s"] = Math.Round((debut - ouverture) / (double)ParkSession.Hz, 3);
            mesures[cle + "_attente_apres_assise_pas"] = attente;
            // La file réellement dessinée peut être plus courte que le nombre de places.
            int attendus = Math.Min(file, palier.slots);
            Ecart(groupe.Length != attendus,
                $"cycle à saturation · {groupe.Length}/{attendus} attendus pour {palier.slots} places et {file} en file");
            Ecart(attente != (groupe.Length == palier.slots ? 0 : 2 * ParkSession.Hz),
                $"départ {attente} pas après la dernière assise pour {groupe.Length}/{palier.slots} places");
            Ecart(!assis.SetEquals(sieges.Keys) || sieges.Values.Distinct().Count() != groupe.Length ||
                groupe.Any(v => v.walked <= 0) || direct.Active(i) != groupe.Length ||
                direct.Waiting(i) != file - groupe.Length || etat.facilities[i].runUntil != debut + duree,
                "embarquement ou attribution des places incohérents");
            Ecart(chargement == null || chargement.Active(i) != groupe.Length ||
                chargement.State.facilities[i].runUntil != debut + duree ||
                groupe.Any(v => !chargement.Visitors.Any(w => w.id == v.id && w.phase == Phase.Ride &&
                    w.since == debut && w.slot == v.slot)), "départ ou places modifiés après reprise de l'embarquement");

            long tarif = direct.Income(direct.Fare(i, n, 1));
            var ventes = new HashSet<int>();
            var relues = new HashSet<int>();
            void Observer(ParkSession jeu, HashSet<int> recus)
            {
                jeu.Changed += e =>
                {
                    if (e.Kind != ParkEventKind.Sale || e.Index != i) return;
                    if (jeu.Tick > debut + duree && !sieges.ContainsKey(e.Visitor)) return; // groupe suivant
                    Ecart(jeu.Tick != debut + duree || e.Coins != tarif || !sieges.ContainsKey(e.Visitor) ||
                        !recus.Add(e.Visitor), "encaissement anticipé, erroné ou répété");
                };
            }
            void Recette(ParkSession jeu, HashSet<int> recus, int servis)
            {
                Ecart(jeu.State.facilities[i].served != servis || recus.Count != servis ||
                    jeu.Coins - caisse != servis * tarif || jeu.State.earned - revenu != servis * tarif,
                    "recette incohérente avec les passagers débarqués");
            }
            Observer(direct, ventes);
            ParkSession reprise = null;
            float course = elevation ? palier.places[0].ride[4] - palier.places[0].ride[1] : 0;
            var avant = new P3[palier.slots];
            double sommet = 0, ecart = 0, divergence = 0, pas = 0;
            for (long k = 0; k <= duree; k++)
            {
                // Reprendre à mi-parcours et comparer jusqu'à la libération des places.
                if (k == duree / 2)
                {
                    reprise = new ParkSession(s, copie(direct.State)) { ArrivalsClosed = true };
                    Observer(reprise, relues);
                }
                // Loi du mouvement calculée indépendamment du moteur, depuis les repères du modèle.
                double hauteur = elevation ? course * Math.Pow(Math.Sin(Math.PI * k / duree), 2) : 0;
                Phase phase = k == duree ? Phase.Leave : Phase.Ride;
                foreach (var v in groupe)
                {
                    int place = sieges[v.id];
                    var ici = direct.Where(v).At;
                    if (k > 0) pas = Math.Max(pas, (ici - avant[place]).Length);
                    avant[place] = ici;
                    if (elevation)
                    {
                        var r = palier.places[place].ride;
                        var delta = ici - f.Origin - new P3(r[0], r[1], r[2]);
                        sommet = Math.Max(sommet, delta.y);
                        ecart = Math.Max(ecart, (delta - new P3(0, (float)hauteur, 0)).Length);
                    }
                    Ecart(v.phase != phase || v.slot != place || v.since != debut || v.until != debut + duree ||
                        (k < duree && Math.Abs(direct.RideProgress(v) - k / (double)duree) > .0001),
                        "départ ou retour désynchronisé");
                    if (reprise == null) continue;
                    var autre = reprise.Visitors.FirstOrDefault(x => x.id == v.id);
                    Ecart(autre == null || autre.goal != i || autre.phase != phase || autre.slot != place ||
                        autre.since != debut || autre.until != debut + duree, "passager ou horaire perdu à la reprise");
                    if (autre != null) divergence = Math.Max(divergence, (ici - reprise.Where(autre).At).Length);
                }
                int servis = k == duree ? groupe.Length : 0;
                Recette(direct, ventes, servis);
                if (reprise != null) Recette(reprise, relues, servis);
                // La même vente ne doit pas repartir si l'on sauvegarde à l'instant du paiement.
                if (k == duree)
                {
                    reprise = new ParkSession(s, copie(reprise.State)) { ArrivalsClosed = true };
                    Observer(reprise, relues);
                    sorties.Relever(reprise);
                    // Compter les places réellement embarquées, même en cas de
                    // file courte ou de séparation verticale de plus d'un mètre.
                    int paires = groupe.Length * (groupe.Length - 1) / 2;
                    Ecart(sorties.PairesInitiales(i, n) < paires, "mesure des sorties incomplète au débarquement");
                }
                direct.Step();
                reprise?.Step();
            }
            Recette(direct, ventes, groupe.Length);
            Recette(reprise, relues, groupe.Length);
            Ecart(departs != 1 || pas > .6, $"{departs} départs et déplacement maximal de {pas:0.000} m par pas");
            Ecart(divergence > .001, "saut de position à la reprise");
            if (elevation)
            {
                Ecart(course <= 0 || sommet <= 0 || ecart > .011, "montée, sommet ou retour au quai incohérent avec les places");
                mesures[cle + "_course_m"] = Math.Round(sommet, 3);
                mesures[cle + "_ecart_m"] = Math.Round(ecart, 5);
            }
            mesures[cle + "_pas_max_m"] = Math.Round(pas, 5);
            mesures[cle + "_ecart_reprise_m"] = Math.Round(divergence, 5);
            mesures[cle + "_ventes_reprise"] = relues.Count;
            bool EnSortie() => reprise.Visitors.Any(v => v.goal == i && v.phase == Phase.Leave && sieges.ContainsKey(v.id));
            int attenteMax = 0, pasSortie = 0;
            for (int k = 0; k < 120 * ParkSession.Hz && EnSortie(); k++)
            {
                pasSortie = k + 1;
                // Recharger en pleine évacuation, y compris les rangées qui attendent.
                // La mesure conserve l'instant précédent, sans recompter le pas sauvegardé.
                bool recharger = k == ParkSession.Hz / 2;
                if (recharger)
                {
                    reprise = new ParkSession(s, copie(reprise.State)) { ArrivalsClosed = true };
                    Observer(reprise, relues);
                    mesures[cle + "_reprise_sortie_pas"] = reprise.Tick - debut - duree;
                }
                foreach (var v in reprise.Visitors)
                {
                    if (v.goal != i || v.phase != Phase.Leave || !sieges.ContainsKey(v.id)) continue;
                    var autre = direct.Visitors.FirstOrDefault(x => x.id == v.id);
                    var pose = reprise.Where(v);
                    Ecart(autre == null || autre.phase != v.phase || autre.slot != v.slot ||
                        (pose.At - direct.Where(autre).At).Length > .001f, "sortie désynchronisée après la reprise");
                    if (v.along != 0) continue;
                    attenteMax = Math.Max(attenteMax, k + 1);
                    Ecart(pose.Moving, "marche sur place avant de quitter le rang");
                }
                sorties.Relever(reprise, recharger);
                direct.Step();
                reprise.Step();
            }
            sorties.Relever(reprise); // dernier segment, au raccord avec la promenade
            mesures[cle + "_sortie_pas"] = pasSortie;
            mesures[cle + "_decalage_sortie_s"] = Math.Round(attenteMax / (double)ParkSession.Hz, 3);
            Ecart(EnSortie(), "passager encore sur le trajet de sortie après deux minutes");
        }
    }

    // Crowd compte les marcheurs sur le réseau. Ici, on observe le trajet intérieur
    // dès la fin du tour, en file saturée puis au fil des départs de la partie complète.
    sealed class Sorties
    {
        const float Seuil = .34f; // même entraxe et même séparation verticale que Crowd.Step
        const double Rayon2 = (double)Seuil * Seuil;

        // Sous l'hypothèse d'un déplacement linéaire entre deux poses simulées,
        // le mouvement relatif au cours d'un pas est a + t (b - a). Couper d'abord
        // par la limite de séparation verticale, puis par le disque horizontal.
        // On obtient un seul intervalle, même si les deux poses sont hors du seuil.
        static (double minimum2, double pas) Balayer(P3 a, P3 b)
        {
            double debut = 0, fin = 1, dy = (double)b.y - a.y;
            if (dy == 0)
            {
                if (Math.Abs(a.y) > 1) return (double.PositiveInfinity, 0);
            }
            else
            {
                double u = (-1d - a.y) / dy, v = (1d - a.y) / dy;
                debut = Math.Max(0, Math.Min(u, v));
                fin = Math.Min(1, Math.Max(u, v));
                if (debut > fin) return (double.PositiveInfinity, 0);
            }
            double x = a.x, z = a.z, dx = (double)b.x - x, dz = (double)b.z - z;
            double vitesse2 = dx * dx + dz * dz;
            if (vitesse2 == 0)
            {
                double fixe = x * x + z * z;
                return (fixe, fixe < Rayon2 ? fin - debut : 0);
            }
            double centre = -(x * dx + z * dz) / vitesse2;
            double t = Math.Clamp(centre, debut, fin);
            double ex = x + t * dx, ez = z + t * dz, minimum2 = ex * ex + ez * ez;
            if (minimum2 >= Rayon2) return (minimum2, 0);
            // La distance à la droite donne la demi-longueur de la corde.
            double aire = x * dz - z * dx;
            double demi = Math.Sqrt(Math.Max(0, Rayon2 - aire * aire / vitesse2) / vitesse2);
            return (minimum2, Math.Max(0, Math.Min(fin, centre + demi) - Math.Max(debut, centre - demi)));
        }

        sealed class Mesure
        {
            public float min = float.PositiveInfinity;
            public int paires, duree, siegeA, siegeB;
            public double minimum2 = double.PositiveInfinity, continu;
            public int initiales, segments, entrePas, placeA, placeB;

            public bool Durable(int limite) => duree >= limite || continu >= limite;

            static bool Proches(P3 d) => Math.Abs(d.y) <= 1 && (double)d.x * d.x + (double)d.z * d.z < Rayon2;

            // Une série n'est prolongée que si les deux passagers étaient encore
            // sous le seuil à la jonction. La première pose n'a pas de pas antérieur.
            public (int pas, double temps) Ajouter(P3 avant, P3 ici, bool debut, bool fin,
                (int pas, double temps) serie, int a, int b)
            {
                if (debut) initiales++;
                bool sousSeuil = false;
                if (!fin && MathF.Abs(ici.y) <= 1)
                {
                    float distance = MathF.Sqrt(ici.x * ici.x + ici.z * ici.z);
                    paires++;
                    min = MathF.Min(min, distance);
                    sousSeuil = distance < Seuil;
                }
                int suite = sousSeuil ? (debut ? 1 : serie.pas + 1) : 0;
                if (suite > duree) { duree = suite; siegeA = a; siegeB = b; }
                double temps = 0;
                if (!debut)
                {
                    var intervalle = Balayer(avant, ici);
                    segments++;
                    minimum2 = Math.Min(minimum2, intervalle.minimum2);
                    if (intervalle.pas > 0)
                    {
                        temps = serie.temps + intervalle.pas;
                        if (temps > continu) { continu = temps; placeA = a; placeB = b; }
                        if (!Proches(avant) && !Proches(ici)) entrePas++;
                    }
                }
                return (suite, !fin && Proches(ici) ? temps : 0);
            }
        }

        readonly Dictionary<(int but, int niveau), Mesure> parNiveau = new();
        readonly List<(int id, int but, int niveau, int siege, P3 avant, P3 ici, bool debut, bool fin)> presents = new();
        Dictionary<int, (int but, int niveau, int siege, P3 ici)> anciens = new(), suivants = new();
        Dictionary<(int, int), (int pas, double temps)> avant = new(), maintenant = new();
        ParkSession precedente;
        long tick;
        int interruptions;

        public int PairesInitiales(int but, int niveau) =>
            parNiveau.TryGetValue((but, niveau), out var m) ? m.initiales : 0;

        public void Relever(ParkSession jeu, bool recharge = false)
        {
            (avant, maintenant) = (maintenant, avant);
            (anciens, suivants) = (suivants, anciens);
            maintenant.Clear();
            suivants.Clear();
            if (jeu != precedente && !recharge) { avant.Clear(); anciens.Clear(); }
            else if (jeu.Tick != tick + 1)
            {
                interruptions++;
                avant.Clear();
                anciens.Clear();
            }
            precedente = jeu;
            tick = jeu.Tick;
            presents.Clear();
            foreach (var v in jeu.Visitors)
            {
                bool sortant = v.phase == Phase.Leave && jeu.IsCyclicRide(v.goal);
                if (!sortant && anciens.Count == 0) continue;
                bool connu = anciens.Remove(v.id, out var dernier);
                if (!connu && !sortant) continue;
                // Au premier pas de promenade, v.goal et v.slot ont déjà changé.
                int but = connu ? dernier.but : v.goal, niveau = connu ? dernier.niveau : v.level;
                int siege = connu ? dernier.siege : v.slot + 1;
                var ici = jeu.Where(v).At;
                if (sortant)
                {
                    if (v.goal != but || v.level != niveau || v.slot + 1 != siege) interruptions++;
                    suivants.Add(v.id, (but, niveau, siege, ici));
                }
                var cle = (but, niveau);
                if (!parNiveau.TryGetValue(cle, out var m)) parNiveau[cle] = m = new Mesure();
                foreach (var autre in presents)
                {
                    if (autre.but != but || autre.niveau != niveau) continue;
                    bool debut = !connu || autre.debut, fin = !sortant || autre.fin;
                    if (debut && fin) continue; // aucun intervalle commun
                    var paire = autre.id < v.id ? (autre.id, v.id) : (v.id, autre.id);
                    var serie = m.Ajouter(dernier.ici - autre.avant, ici - autre.ici, debut, fin,
                        avant.GetValueOrDefault(paire), autre.siege, siege);
                    if (serie.pas > 0 || serie.temps > 0) maintenant[paire] = serie;
                }
                presents.Add((v.id, but, niveau, siege, dernier.ici, ici, !connu, !sortant));
            }
            interruptions += anciens.Count;
        }

        static void Temoins(Action<bool, string> non)
        {
            // Les deux échantillons dépassent 34 cm, mais pas le milieu du pas.
            var gauche = new P3(-.04f, 0, .339f);
            var droite = new P3(.04f, 0, .339f);
            var m = new Mesure();
            m.Ajouter(gauche, droite, false, false, default, 1, 2);
            non(m.entrePas != 1 || m.duree != 0 || Math.Abs(Math.Sqrt(m.minimum2) - .339) > 1e-6 ||
                m.continu < .65 || m.continu > .66, "croisement entre deux pas de sortie non mesuré");
            var tangente = new P3(Seuil, 0, 0);
            non(Balayer(tangente, tangente).pas != 0 ||
                Balayer(new P3(0, -2, 0), new P3(0, 2, 0)).pas != .5 ||
                Balayer(new P3(0, 2, 0), new P3(0, 2, 0)).pas != 0,
                "entraxe ou séparation verticale des sortants mal bornés");
            // Deux demi-pas, une interruption réelle, puis la fin sur la promenade.
            var loin = new P3(2 * Seuil, 0, 0);
            m = new Mesure();
            var suite = m.Ajouter(loin, default, false, false, default, 1, 2);
            suite = m.Ajouter(default, loin, false, false, suite, 1, 2);
            suite = m.Ajouter(loin, default, false, false, suite, 1, 2);
            m.Ajouter(default, default, false, true, suite, 1, 2);
            non(m.duree != 1 || m.continu != 1.5, "durée cumulée à tort ou dernier pas de sortie oublié");
            m = new Mesure();
            suite = m.Ajouter(default, default, true, false, default, 1, 2);
            for (int k = 1; k < 14; k++) suite = m.Ajouter(default, default, false, false, suite, 1, 2);
            non(m.Durable(15), "rapprochement trop court refusé au quatorzième pas");
            suite = m.Ajouter(default, default, false, false, suite, 1, 2);
            non(!m.Durable(15) || m.continu != 14, "limite historique de quinze pas perdue");
            m.Ajouter(default, default, false, true, suite, 1, 2);
            non(!m.Durable(15) || m.continu != 15, "quinze pas continus non mesurés");
        }

        public void Bilan(ParkSpec s, Action<bool, string> non, Dictionary<string, double> mesures)
        {
            Temoins(non);
            mesures["sorties_interruptions"] = interruptions;
            non(interruptions != 0, "sortie interrompue entre deux pas ou au rechargement");
            // Tolérer un croisement bref, pas deux personnes qui avancent ensemble
            // sous le seuil sur toute la distance séparant deux rangs de la file.
            int durable = (int)Math.Ceiling(ParkSession.Pitch / s.walkSpeed * ParkSession.Hz);
            mesures["sorties_limite_s"] = durable / (double)ParkSession.Hz;
            foreach (var (cle, m) in parNiveau)
            {
                string id = s.facilities[cle.but].id, prefixe = $"sortie_{id}_N{cle.niveau}";
                double secondes = m.duree / (double)ParkSession.Hz;
                mesures[prefixe + "_paires_pas"] = m.paires;
                if (m.paires > 0) mesures[prefixe + "_entraxe_min_m"] = Math.Round(m.min, 4);
                mesures[prefixe + "_superposition_s"] = Math.Round(secondes, 3);
                mesures[prefixe + "_segments"] = m.segments;
                mesures[prefixe + "_croisements_entre_pas"] = m.entrePas;
                if (double.IsFinite(m.minimum2)) mesures[prefixe + "_entraxe_continu_m"] = Math.Round(Math.Sqrt(m.minimum2), 5);
                mesures[prefixe + "_continu_s"] = Math.Round(m.continu / ParkSession.Hz, 6);
                mesures[prefixe + "_marge_continue_s"] = Math.Round((durable - m.continu) / ParkSession.Hz, 6);
                non(m.initiales > 0 && m.segments == 0, $"{id} N{cle.niveau} · aucun segment de sortie observé");
                if (!m.Durable(durable)) continue;
                if (m.continu >= durable)
                    non(true, $"{id} N{cle.niveau} · en sortie, places {m.placeA} et {m.placeB} à moins de {Seuil:0.00} m pendant {m.continu / ParkSession.Hz:0.000} s en continu");
                else
                    non(true, $"{id} N{cle.niveau} · en sortie, places {m.siegeA} et {m.siegeB} à moins de {Seuil:0.00} m pendant {secondes:0.00} s au pas");
            }
        }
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

}
