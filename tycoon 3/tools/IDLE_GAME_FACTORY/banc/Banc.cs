using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using MobileTycoon.Park;

// Banc d'équilibrage : le même moteur que le jeu, sans Unity. Il fixe les prix en jouant, puis vérifie avec d'autres joueurs.
static class Banc
{
    static readonly JsonSerializerOptions Json = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true, IgnoreReadOnlyFields = true };
    static ParkSpec Lire(string f) => JsonSerializer.Deserialize<ParkSpec>(File.ReadAllText(f), Json);
    static string Ecrire(object o) => JsonSerializer.Serialize(o, new JsonSerializerOptions { IncludeFields = true });
    static ParkState Copie(ParkState s) => JsonSerializer.Deserialize<ParkState>(JsonSerializer.Serialize(s, Json), Json);

#if !ECONOMIE_SEULE
    // Retirer l'option sur une copie de la carte sans demander ses nouveaux
    // champs aux anciens moteurs avec lesquels le banc doit encore compiler.
    internal static ParkSpec SansPromenade(ParkSpec site)
    {
        var plan = JsonSerializer.SerializeToNode(site, Json).AsObject();
        plan.Remove("strollEvery");
        plan.Remove("strollExtraSeconds");
        foreach (var n in plan["nodes"].AsArray()) n.AsObject().Remove("rejoinPlusOne");
        return plan.Deserialize<ParkSpec>(Json);
    }
#endif

    static int Main(string[] a)
    {
        Console.OutputEncoding = Console.OutputEncoding.CodePage == 65001 ? Console.OutputEncoding : new System.Text.UTF8Encoding(false);
#if ECONOMIE_SEULE
        if (a[0] == "eprouver" || a[0] == "circuler" || a[0] == "cycle-visiteurs")
        {
            Console.Error.WriteLine("Paquet figé en mode économie seule. Les épreuves nécessitent le moteur associé au banc.");
            return 2;
        }
#elif PAQUET_FIGE
        if (a[0] == "circuler" || a[0] == "cycle-visiteurs")
        {
            Console.Error.WriteLine("Paquet figé. Le cycle actuel des familles exige le moteur du socle.");
            return 2;
        }
#endif
        var site = Lire(a[1]);
        object sortie = a[0] switch
        {
            "tarifer" => Tarifer(site, double.Parse(a[2]), double.Parse(a[3]), a.Length > 4 ? double.Parse(a[4]) : 1),
            "jouer" => Jouer(site, double.Parse(a[2])),
            "achats" => Achats(site),
            "minute" => PremiereMinute(site),
            "occuper" => Occuper(site, prechauffage: a.Length > 2 ? int.Parse(a[2]) : 600,
                mesure: a.Length > 3 ? int.Parse(a[3]) : 480),
            "charge" => Occuper(site, true),
#if !ECONOMIE_SEULE
            "eprouver" => Epreuves.Tout(site, Copie),
#if !PAQUET_FIGE
            "circuler" => Flux.Tout(site, Copie, a.Length > 2 && a[2] == "complet"),
            "cycle-visiteurs" => Flux.CycleCourt(site, Copie),
#endif
#endif
            _ => throw new ArgumentException(a[0])
        };
        Console.Out.Write(Ecrire(sortie));
        return 0;
    }

    // ------------------------------------------------------------------ prix
    readonly struct Achat { public readonly Upgrade Quoi; public readonly int Index, Cran; public readonly double Rang; public Achat(Upgrade q, int i, int c, double r) { Quoi = q; Index = i; Cran = c; Rang = r; } }

    // Ordre de progression : une zone s'ouvre quand la précédente a deux niveaux de recul, les crans se glissent entre les paliers.
    static List<Achat> Ordre(ParkSpec s)
    {
        var l = new List<Achat>();
        const double Zone = 2;
        for (int i = 0; i < s.facilities.Length; i++)
        {
            var f = s.facilities[i];
            double fin = .02 * i, entree = f.role == "entrance" ? .15 : 0;
            for (int n = f.openLevel; n < f.levels.Length; n++) l.Add(new Achat(Upgrade.Level, i, n, f.zone * Zone + n + fin - entree));
            double pas = (f.levels.Length - 1.0) / Math.Max(1, f.speedCosts.Length);
            for (int n = 0; n < f.speedCosts.Length; n++) l.Add(new Achat(Upgrade.Speed, i, n, f.zone * Zone + .55 + n * pas + fin));
            if (f.fare > 0)
                for (int n = 0; n < f.fareCosts.Length; n++) l.Add(new Achat(Upgrade.Fare, i, n, f.zone * Zone + .8 + n * pas + fin));
        }
        for (int z = 1; z < s.zones.Length; z++) l.Add(new Achat(Upgrade.Zone, z, z, z * Zone - .02));
        double dernier = (s.zones.Length - 1) * Zone + 3;
        for (int n = 1; n < s.parking.levels.Length; n++) l.Add(new Achat(Upgrade.Parking, 0, n, .9 + (dernier - .9) * (n - 1) / Math.Max(1, s.parking.levels.Length - 1)));
        l.Sort((x, y) => x.Rang.CompareTo(y.Rang));
        return l;
    }

    // Le parc d'un joueur ordinaire au moment où son parking atteint ce niveau. Un cran de plus : tout est acheté.
    internal static void Vieillir(ParkSpec s, ParkState etat, int niveau)
    {
        etat.visitors.Clear();
        etat.cars.Clear();
        foreach (var a in Ordre(s))
        {
            if (a.Quoi == Upgrade.Parking && a.Cran >= niveau) break;
            if (a.Quoi == Upgrade.Level) etat.facilities[a.Index].level = a.Cran + 1;
            else if (a.Quoi == Upgrade.Speed) etat.facilities[a.Index].speed = a.Cran + 2;
            else if (a.Quoi == Upgrade.Fare) etat.facilities[a.Index].fare = a.Cran + 2;
            else if (a.Quoi == Upgrade.Zone) etat.zones = a.Index + 1;
            else etat.parkingLevel = a.Cran + 1;
        }
        foreach (var f in etat.facilities) { f.lanes = Array.Empty<long>(); f.boardAt = f.runUntil = f.finishAt = f.readyAt = 0; f.draining = false; }
        etat.parkingAt = 0;
        // La navette vient de repartir : une mesure ne commence pas au milieu d'un arrêt.
        etat.shuttleAt = etat.tick - 20 * ParkSession.Hz;
    }

    internal static ParkSession Ouvrir(this ParkSpec site) => site.OpenForVisitors();

    static int Rond(double v)
    {
        if (v < 20) return Math.Max(1, (int)v);
        double pas = v < 100 ? 5 : Math.Pow(10, Math.Floor(Math.Log10(v)) - 1) * (v / Math.Pow(10, Math.Floor(Math.Log10(v))) >= 5 ? 5 : 1);
        return (int)Math.Min(2_000_000_000, Math.Floor(v / pas) * pas);
    }

    static void Poser(ParkSpec s, Achat a, int prix)
    {
        if (a.Quoi == Upgrade.Level) s.facilities[a.Index].levels[a.Cran].cost = prix;
        else if (a.Quoi == Upgrade.Speed) s.facilities[a.Index].speedCosts[a.Cran] = prix;
        else if (a.Quoi == Upgrade.Fare) s.facilities[a.Index].fareCosts[a.Cran] = prix;
        else if (a.Quoi == Upgrade.Zone) s.zones[a.Index].cost = prix;
        else s.parking.levels[a.Cran].cost = prix;
    }

    static int Precedent(ParkSpec s, Achat a)
    {
        var f = s.facilities[a.Quoi == Upgrade.Level || a.Quoi == Upgrade.Speed || a.Quoi == Upgrade.Fare ? a.Index : 0];
        switch (a.Quoi)
        {
            case Upgrade.Level: return a.Cran > 0 ? f.levels[a.Cran - 1].cost : 0;
            case Upgrade.Speed: return a.Cran > 0 ? f.speedCosts[a.Cran - 1] : 0;
            case Upgrade.Fare: return a.Cran > 0 ? f.fareCosts[a.Cran - 1] : 0;
            case Upgrade.Zone: return s.zones[a.Index - 1].cost;
            default: return s.parking.levels[a.Cran - 1].cost;
        }
    }

    // Le joueur de référence achète dans l'ordre. Chaque prix est ce qu'il a gagné pendant l'attente voulue.
    static object Tarifer(ParkSpec s, double heures, double courbe, double elan)
    {
        // elan < 1 : les vingt premiers achats laissent des pièces d'avance. Sans lui, ils suivent le portefeuille de départ
        // et un joueur qui les prend dans un autre ordre attend trop longtemps avec un seul manège ouvert.
        const int Debuts = 20;
        double Part(int k) => (k == 0 ? .45 : .97) * (k < Debuts ? elan + (1 - elan) * k / Debuts : 1);
        var ordre = Ordre(s);
        int n = ordre.Count;
        double[] poids = Enumerable.Range(0, n).Select(k => Math.Pow((k + 1.0) / n, courbe)).ToArray();
        const double Debut = 7;
        double ampleur = Math.Max(1, (heures * 3600 - Debut * n) / poids.Sum());
        s.startingCoins = Math.Max(60, s.facilities.Where(f => f.openLevel > 0).Sum(f => (long)f.fare) * 9);
        var jeu = new ParkSession(s);
        var journal = new List<object>();
        long ouverture = jeu.Tick, dernier = ouverture;
        for (int k = 0; k < n; k++)
        {
            var a = ordre[k];
            double attente = Debut + ampleur * poids[k];
            int tarif = a.Quoi == Upgrade.Zone ? 60 * a.Index : a.Quoi == Upgrade.Parking ? 12 * a.Cran : Math.Max(1, s.facilities[a.Index].fare);
            double plancher = Math.Max(Precedent(s, a) * 1.18, tarif * 3);
            long limite = jeu.Tick + (long)(attente * 6 * ParkSession.Hz) + 600 * ParkSession.Hz;
            for (; ; )
            {
                bool libre = (a.Quoi != Upgrade.Level && a.Quoi != Upgrade.Speed && a.Quoi != Upgrade.Fare) || !jeu.Building(a.Index);
                if (a.Quoi == Upgrade.Parking) libre = jeu.State.parkingAt == 0;
                bool amorce = k == 0;
                if (libre && (amorce || jeu.Tick - dernier >= attente * ParkSession.Hz) && Rond(jeu.Coins * Part(k)) >= plancher) break;
                if (jeu.Tick > limite) throw new InvalidOperationException($"Économie bloquée : {a.Quoi} {(a.Index < s.facilities.Length ? s.facilities[a.Index].id : "")} cran {a.Cran}, {jeu.Coins} pièces, {jeu.IncomePerMinute:0}/min");
                if (s.goals != null && jeu.State.goal < s.goals.Length) s.goals[jeu.State.goal].reward = Rond(Math.Max(10, jeu.IncomePerMinute / 60 * 18));
                jeu.Step();
            }
            int prix = Rond(jeu.Coins * Part(k));
            Poser(s, a, prix);
            if (a.Quoi == Upgrade.Zone) s.zones[a.Index].needOpen = Math.Min(s.zones[a.Index].needOpen, jeu.OpenCount);
            var offre = jeu.Quote(a.Quoi, a.Index);
            if (!jeu.Buy(offre)) throw new InvalidOperationException($"Achat refusé : {a.Quoi} {a.Index} cran {a.Cran} : {offre.Reason}");
            journal.Add(new { t = Minutes(jeu.Tick - ouverture), quoi = a.Quoi.ToString(), qui = a.Index, cran = a.Cran, prix, revenu = Math.Round(jeu.IncomePerMinute) });
            dernier = jeu.Tick;
        }
        return new
        {
            depart = s.startingCoins,
            installations = s.facilities.ToDictionary(f => f.id, f => new { niveaux = f.levels.Select(l => l.cost).ToArray(), vitesse = f.speedCosts, tarif = f.fareCosts }),
            parking = s.parking.levels.Select(l => l.cost).ToArray(),
            zones = s.zones.Select(z => z.cost).ToArray(),
            ouvertures = s.zones.Select(z => z.needOpen).ToArray(),
            objectifs = s.goals,
            duree = Math.Round((dernier - ouverture) / (3600.0 * ParkSession.Hz), 2),
            journal
        };
    }

    // ------------------------------------------------------------------ profils
    static double Minutes(long ticks) => Math.Round(ticks / (60.0 * ParkSession.Hz), 2);
    static double Secondes(long ticks) => Math.Round(ticks / (double)ParkSession.Hz, 3);

    static string Cible(ParkSpec site, ParkOffer offre) => offre.Kind switch
    {
        Upgrade.Zone => site.zones[offre.Index].id,
        Upgrade.Parking => "parking",
        _ => site.facilities[offre.Index].id
    };

    sealed class Bilan
    {
        public string profil;
        public double premier = -1, fin = -1, secheresse, secheresse10, revenuFin, revenu10, pic, note, gainAbsence;
        public int achats, achats3, perdus, complet, visiteursMax, chevauchements, marche;
        public double[] zones;
        public Dictionary<string, double> usage = new Dictionary<string, double>();
        public object sondageOccupation;
        public List<string> erreurs = new List<string>();
        public double secheresseA;
        public List<double[]> courbe = new List<double[]>();
        public double pas_s, entreAchatsMax_s, saisonPossible_min = -1;
        public int absences;
        public long tempsHorsJeu_s;
        public object premierAchat, attenteMax, attenteMax10, dernierAchat, etatFinal;
    }

    static readonly (string nom, float pas)[] Joueurs = { ("actif", 2), ("rentable", 2), ("batisseur", 3), ("obstine", 3), ("distrait", 40), ("maladroit", 8), ("absent", 3) };

    // Un paquet doté de la méthode d'instance reste prioritaire. Sur l'ancien
    // lecteur reconnu, la garde était dans ParkPanorama.Open et non dans ParkSpec.
    static ParkSession OpenForVisitors(this ParkSpec site)
    {
#if ECONOMIE_SEULE && OUVERTURE_PANORAMA
        if (site.warmSeconds > 0 && site.warmSeconds <= 180)
            return ParkSession.OpenForVisitors(site);
#endif
        return new ParkSession(site);
    }

    static int Achats(ParkSpec s)
    {
        var profil = Joueurs.Single(j => j.nom == "actif");
        var ouverture = Copie(s.OpenForVisitors().State);
        return Partie(s, ouverture, profil.nom, profil.pas, 180.0 / 3600, court: true).achats3;
    }

    static object Jouer(ParkSpec s, double heuresMax)
    {
        var ouverture = s.OpenForVisitors().State;
        var bilans = new Bilan[Joueurs.Length];
        Parallel.For(0, Joueurs.Length, i => bilans[i] = Partie(s, Copie(ouverture), Joueurs[i].nom, Joueurs[i].pas, heuresMax));
        return bilans;
    }

    // Même règle au cours des épreuves et du diagnostic des archives.
    internal static void Reservations(ParkSession j, Action<bool, string> non)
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

    // Parc au maximum, dix minutes pour se remplir puis huit de mesure.
    static object Occuper(ParkSpec s, bool diagnostic = false, int prechauffage = 600, int mesure = 480)
    {
        if (prechauffage <= 0 || mesure <= 0 || (diagnostic && (prechauffage != 600 || mesure != 480)))
            throw new ArgumentException("Durée de sondage invalide");
        var etat = new ParkSession(s).State;
        etat.visitors.Clear();
        etat.cars.Clear();
        etat.zones = s.zones.Length;
        etat.parkingLevel = s.parking.levels.Length;
        for (int i = 0; i < etat.facilities.Length; i++)
        {
            var f = etat.facilities[i];
            f.level = s.facilities[i].levels.Length;
            f.speed = s.facilities[i].speedCosts.Length + 1;
            f.fare = s.facilities[i].fareCosts.Length + 1;
            f.lanes = Array.Empty<long>();
        }
        var j = new ParkSession(s, etat);
        for (int k = 0; k < prechauffage * ParkSession.Hz; k++) j.Step();
        if (!diagnostic) return Occupation(j, mesure);

        // Aucune fermeture artificielle, aucune jauge reconstruite. Ne garder
        // que les mesures directement accessibles sur ce moteur.
        var anomalies = new HashSet<string>();
        int releves = 0, pic = 0, attente = 0, reservations = 0;
        var avant = j.State.facilities.Select(f => f.served).ToArray();
        void Observer()
        {
            releves++;
            pic = Math.Max(pic, j.Visitors.Count);
            attente = Math.Max(attente, j.Visitors.Count(v => v.phase == Phase.Queue));
            int total = 0;
            for (int i = 0; i < s.facilities.Length; i++) total += j.Reserved(i);
            reservations = Math.Max(reservations, total);
            Reservations(j, (ko, message) => { if (ko) anomalies.Add(message); });
        }
        var occupation = Occupation(j, 480, Observer);
        var services = Enumerable.Range(0, avant.Length).ToDictionary(
            i => s.facilities[i].id, i => j.State.facilities[i].served - avant[i]);
        return new
        {
            charge_partielle = true, defauts = anomalies.OrderBy(x => x, StringComparer.Ordinal).ToArray(),
            mesures = new { charge_partielle = true, prechauffage_s = 600, duree_s = 480,
                releves, visiteurs_pic = pic, file_pic = attente, reservations_pic = reservations,
                occupation, services }
        };
    }

    static Dictionary<string, double> Occupation(ParkSession j, int secondes, Action observer = null)
    {
        int n = j.Site.facilities.Length, releves = 0;
        var occupe = new double[n];
        double marche = 0, file = 0;
        var manque = new double[n];      // part du temps où un atelier attend sa matière
        for (int k = 0; k < secondes * ParkSession.Hz; k++)
        {
            j.Step();
            if (k % (2 * ParkSession.Hz) != 0) continue;
            releves++;
            observer?.Invoke();
            for (int i = 0; i < n; i++) { occupe[i] += j.Active(i) / (double)Math.Max(1, j.Slots(i)); if (!j.Supplied(i)) manque[i]++; }
            marche += j.Visitors.Count(v => v.phase == Phase.Walk) / (double)Math.Max(1, j.Visitors.Count);
            file += j.Visitors.Count(v => v.phase == Phase.Queue) / (double)Math.Max(1, j.Visitors.Count);
        }
        var u = new Dictionary<string, double> { ["_marche"] = Math.Round(marche / releves, 2), ["_file"] = Math.Round(file / releves, 2) };
        for (int i = 0; i < n; i++) if (j.State.facilities[i].level > 0) { u[j.Site.facilities[i].id] = Math.Round(occupe[i] / releves, 2); if (j.Takes(i) >= 0) u["_manque_" + j.Site.facilities[i].id] = Math.Round(manque[i] / releves, 2); }
        return u;
    }

    // Même fenêtre que l'usage arrondi, sans avancer le moteur une seconde fois.
    // Une présence peut chevaucher une borne et un service finir entre deux relevés.
    static void MesurerOccupation(ParkSession j, Bilan b)
    {
        const int stabilisation = 600, duree = 480;
        for (int k = 0; k < stabilisation * ParkSession.Hz; k++) j.Step();
        int avant = j.State.served, releves = 0, somme = 0;
        var debut = j.State.facilities.Select(f => f.served).ToArray();
        var places = Enumerable.Range(0, debut.Length).Select(i => j.Slots(i)).ToArray();
        var actifs = new int[debut.Length];
        void Observer()
        {
            releves++;
            // Total indépendant des compteurs par installation, comme dans Reservations.
            somme += j.Visitors.Count(v => v.phase == Phase.Access || v.phase == Phase.Seated || v.phase == Phase.Ride);
            for (int i = 0; i < actifs.Length; i++)
            {
                actifs[i] += j.Active(i);
                if (places[i] != j.Slots(i)) places[i] = 0; // capacité variable, moyenne non comparable
            }
        }
        b.usage = Occupation(j, duree, Observer);
        b.sondageOccupation = new
        {
            prechauffage_s = stabilisation, duree_s = duree, releves,
            services = j.State.served - avant, somme_actifs = somme,
            installations = Enumerable.Range(0, debut.Length).ToDictionary(i => j.Site.facilities[i].id,
                i => new { places = places[i], services = j.State.facilities[i].served - debut[i], somme_actifs = actifs[i] })
        };
    }

    static IEnumerable<ParkOffer> Offres(ParkSession j)
    {
        for (int i = 0; i < j.Site.facilities.Length; i++)
        {
            yield return j.Quote(Upgrade.Level, i);
            yield return j.Quote(Upgrade.Speed, i);
            yield return j.Quote(Upgrade.Fare, i);
        }
        for (int z = 1; z < j.Site.zones.Length; z++) yield return j.Quote(Upgrade.Zone, z);
        yield return j.Quote(Upgrade.Parking, 0);
    }

    // Le même état que le lecteur réel, avec ses prix et ses objectifs. Un seul
    // achat par variante. Le gain de ventes est indépendant des récompenses.
    static object PremiereMinute(ParkSpec site)
    {
        var depart = site.OpenForVisitors();
        long ouverture = depart.Tick, fin = ouverture + 60 * ParkSession.Hz;
        var offres = Offres(depart).Where(o => o.Available).ToArray();
        var paiements = new long[site.facilities.Length];
        depart.Changed += e =>
        {
            if (e.Kind == ParkEventKind.Sale && e.Coins > 0 && paiements[e.Index] == 0)
                paiements[e.Index] = depart.Tick - ouverture;
        };
        double premiere = -1;
        while (offres.Length == 0 && depart.Tick < fin)
        {
            depart.Step();
            if (premiere < 0 && depart.State.earned > 0) premiere = Secondes(depart.Tick - ouverture);
            offres = Offres(depart).Where(o => o.Available).ToArray();
        }
        var defauts = new List<string>();
        if (offres.Length == 0) defauts.Add("aucun achat abordable pendant la première minute");
        // Mesurer aussi la période après travaux, sur le même parcours sans autre achat.
        var reference = new Dictionary<int, (long recettes, long solde)>();
        (object minute, object suite) Mesurer(ParkOffer? choix)
        {
            var j = new ParkSession(site, Copie(depart.State));
            long avant = j.Coins, recompenses = 0;
            var premieres = (long[])paiements.Clone();
            double vente = premiere;
            j.Changed += e => {
                if (e.Kind == ParkEventKind.Goal) recompenses += e.Coins;
                if (e.Kind == ParkEventKind.Sale && e.Coins > 0 && premieres[e.Index] == 0)
                    premieres[e.Index] = j.Tick - ouverture;
            };
            if (choix.HasValue)
            {
                var offre = choix.Value;
                if (!j.Buy(offre) || avant - j.Coins != offre.Cost || j.Buy(offre))
                    defauts.Add($"débit incorrect ou double achat · {Cible(site, offre)} {offre.Kind}");
            }
            long debit = avant - j.Coins;
            int n = site.facilities.Length;
            var enCours = new int[n];
            var pic = new int[n];
            var files = new long[n];
            var travaux = new long[n];
            var reprise = new int[n];
            Array.Fill(reprise, -1);
            object Releve(int secondes)
            {
                while (j.Tick < ouverture + secondes * ParkSession.Hz)
                {
                    for (int i = 0; i < n; i++)
                        if (j.Building(i)) travaux[i]++;
                    j.Step();
                    if (vente < 0 && j.State.earned > 0) vente = Secondes(j.Tick - ouverture);
                    Array.Clear(enCours, 0, n);
                    foreach (var v in j.Visitors)
                    {
                        if (v.phase == Phase.Queue) files[v.goal]++;
                        if (v.phase == Phase.Ride) pic[v.goal] = Math.Max(pic[v.goal], ++enCours[v.goal]);
                    }
                    for (int i = 0; i < n; i++)
                        if (reprise[i] < 0 && travaux[i] != 0 && !j.Building(i))
                            reprise[i] = j.State.facilities[i].served;
                }
                if (j.Coins != avant - debit + j.State.earned - depart.State.earned + recompenses)
                    defauts.Add($"écart entre le solde et les recettes à {secondes} s");
                if (!choix.HasValue)
                {
                    reference[secondes] = (j.State.earned, j.Coins);
                    if (vente < 0 && secondes == 60) defauts.Add("aucune recette en une minute sans achat");
                }
                return new
                {
                    cible = choix.HasValue ? Cible(site, choix.Value) : null,
                    type = choix?.Kind.ToString(), prix = choix?.Cost ?? 0, debit,
                    niveauAvant = choix?.Level,
                    niveauApres = choix.HasValue ? (int?)j.Quote(choix.Value.Kind, choix.Value.Index).Level : null,
                    premiereRecette_s = vente, recettes = j.State.earned, ventes = j.State.served,
                    primesDepuisChoix = recompenses, solde = j.Coins, ecartRecettes = j.State.earned - reference[secondes].recettes,
                    ecartSolde = j.Coins - reference[secondes].solde, secondesPersonnesEnFileDepuisChoix = Secondes(files.Sum()),
                    installations = Enumerable.Range(0, n).Where(i => j.Raised(i))
                        .ToDictionary(i => site.facilities[i].id, i => new {
                            premiereVente_s = premieres[i] == 0 ? (double?)null : Secondes(premieres[i]),
                            places = j.Slots(i), picEnServiceDepuisChoix = pic[i], ventes = j.State.facilities[i].served,
                            chantier = j.Building(i), tarif = j.Now(i).Fare, debitTheoriqueParMin = j.Now(i).PerMinute,
                            travaux_s = Secondes(travaux[i]), secondesPersonnesEnFileDepuisChoix = Secondes(files[i]),
                            ventesApresTravaux = reprise[i] < 0 ? (int?)null : j.State.facilities[i].served - reprise[i]
                        })
                };
            }
            return (Releve(60), Releve(180));
        }
        var temoin = Mesurer(null);
        var variantes = offres.OrderBy(o => o.Cost).Select(o => Mesurer(o)).ToArray();
        return new { duree_s = 60, amorce_s = Secondes(ouverture), pas_par_seconde = ParkSession.Hz, decision_s = Secondes(depart.Tick - ouverture), soldeAvant = depart.Coins,
            recettesAvant = depart.State.earned, sansAchat = temoin.minute, choix = variantes.Select(v => v.minute),
            suite = new { duree_s = 180, sansAchat = temoin.suite, choix = variantes.Select(v => v.suite) }, defauts };
    }

    static double Gain(ParkSession j, ParkOffer o)
    {
        if (o.Kind == Upgrade.Zone || o.Kind == Upgrade.Parking) return j.IncomePerMinute * .3;
        var f = j.State.facilities[o.Index];
        var a = j.Preview(o.Index, f.level, f.speed, f.fare);
        var b = j.Preview(o.Index, f.level + (o.Kind == Upgrade.Level ? 1 : 0), f.speed + (o.Kind == Upgrade.Speed ? 1 : 0), f.fare + (o.Kind == Upgrade.Fare ? 1 : 0));
        double vendus = j.SalesPerMinute(o.Index), sature = vendus > .7 * a.PerMinute ? 1 : .15;
        return vendus * (b.Fare - a.Fare) + Math.Max(0, b.PerMinute - a.PerMinute) * b.Fare * sature + (f.level == 0 ? b.Fare * Math.Min(b.PerMinute, 8) : 0);
    }

    static Bilan Partie(ParkSpec s, ParkState debut, string profil, float pas, double heuresMax, bool court = false)
    {
        var b = new Bilan { profil = profil, pas_s = pas, zones = Enumerable.Repeat(-1.0, s.zones.Length).ToArray() };
        var j = new ParkSession(s, debut);
        var foule = new Crowd();
        var hasard = new Random(7);
        long horloge = 1_000_000, sec = 0, secMax10 = 0, secMax = 0;
        int pasTicks = (int)(pas * ParkSession.Hz);
        b.zones[0] = 0;
        long t0 = j.Tick;
        long dernierAchat = t0;
        object origineAttente = null;
        long Depuis() => j.Tick - t0;
        long max = (long)(heuresMax * 3600 * ParkSession.Hz);
        while (Depuis() < max)
        {
            j.Step();
            // Le préremplissage n'est ni du temps de jeu, ni une partie d'une absence.
            if (Depuis() % 3 == 0 && Depuis() % (1800 * ParkSession.Hz) < 300 * ParkSession.Hz) foule.Step(j);
            if (Depuis() % ParkSession.Hz == 0)
            {
                b.visiteursMax = Math.Max(b.visiteursMax, j.Visitors.Count);
                if (b.saisonPossible_min < 0 && j.CanStartSeason) b.saisonPossible_min = Minutes(Depuis());
                bool possible = Offres(j).Any(o => o.Available);
                sec = possible ? 0 : sec + 1;
                if (sec == 1)
                {
                    var proche = Offres(j).Where(o => !o.Max)
                        .OrderBy(o => o.Reason == "Solde insuffisant" ? 0 : 1).ThenBy(o => o.Cost).FirstOrDefault();
                    origineAttente = new { debut_s = Secondes(Depuis()), raison = proche.Reason,
                        cible = proche.Reason == null ? null : Cible(s, proche), prix = proche.Cost, solde = j.Coins,
                        revenu_min = Math.Round(j.IncomePerMinute), enFile = j.Visitors.Count(v => v.phase == Phase.Queue) };
                }
                if (sec > secMax) { secMax = sec; b.secheresseA = Minutes(Depuis()); b.attenteMax = origineAttente; }
                if (Depuis() <= 600 * ParkSession.Hz && sec > secMax10)
                {
                    secMax10 = sec;
                    b.attenteMax10 = origineAttente;
                }
                b.pic = Math.Max(b.pic, j.IncomePerMinute);
                if (Depuis() % (300 * ParkSession.Hz) == 0) b.courbe.Add(new[] { Minutes(Depuis()), Math.Round(j.IncomePerMinute), j.Coins, j.Visitors.Count });
            }
            if (Depuis() == 600 * ParkSession.Hz) b.revenu10 = j.IncomePerMinute;
            if (profil == "absent" && Depuis() % (240 * ParkSession.Hz) == 0)
            {
                // quatre minutes de jeu, puis une heure et demie dehors : la partie passe par une vraie sauvegarde
                j.MarkTime(horloge);
                double revenu = j.IncomePerMinute;
                j = new ParkSession(s, Copie(j.State));
                horloge += 5400;
                b.absences++;
                b.tempsHorsJeu_s += 5400;
                long credit = j.CreditAbsence(horloge), encore = j.CreditAbsence(horloge), recule = j.CreditAbsence(horloge - 9999);
                if (encore != 0 || recule != 0) b.erreurs.Add("absence créditée deux fois");
                b.gainAbsence = Math.Max(b.gainAbsence, revenu > 0 ? credit / revenu : 0);
            }
            if (Depuis() % pasTicks != 0) continue;
            var choix = Choisir(j, profil, hasard);
            for (int t = 0; choix.HasValue && t < 6; t++)
            {
                long avant = j.Coins;
                if (j.Buy(choix.Value))
                {
                    var offre = choix.Value;
                    b.dernierAchat = new { instant_s = Secondes(Depuis()), cible = Cible(s, offre), type = offre.Kind.ToString(),
                        niveauAvant = offre.Level, prix = offre.Cost, avant, apres = j.Coins };
                    b.premierAchat ??= b.dernierAchat;
                    if (b.achats > 0) b.entreAchatsMax_s = Math.Max(b.entreAchatsMax_s, Secondes(j.Tick - dernierAchat));
                    dernierAchat = j.Tick;
                    b.achats++;
                    if (Depuis() < 180 * ParkSession.Hz) b.achats3++;
                    if (b.premier < 0) b.premier = Secondes(Depuis());
                    if (choix.Value.Kind == Upgrade.Zone) b.zones[choix.Value.Index] = Minutes(Depuis());
                    if (avant - j.Coins != choix.Value.Cost) b.erreurs.Add("prix affiché différent du prix payé");
                    if (j.Buy(choix.Value)) b.erreurs.Add("un double toucher a acheté deux fois");
                }
                if (profil == "distrait" || profil == "maladroit") break;
                choix = Choisir(j, profil, hasard);
            }
            if (Offres(j).All(o => o.Max)) { b.fin = Depuis() / (60.0 * ParkSession.Hz); break; }
        }
        b.etatFinal = new { tempsActif_s = Secondes(Depuis()), zones = j.State.zones, parking = j.State.parkingLevel,
            ouverts = j.OpenCount, ventes = j.State.served, recettes = j.State.earned, solde = j.Coins,
            perdus = j.State.lost, complet = j.State.full, objectifs = j.State.goal, tousAchats = b.fin >= 0 };
        if (court) return b;
        // l'usage réel de chaque bâtiment, parc complet : le temps d'abord que les visiteurs atteignent la dernière zone
        MesurerOccupation(j, b);
        b.revenuFin = Math.Round(j.IncomePerMinute);
        b.secheresse = secMax; b.secheresse10 = secMax10; b.perdus = j.State.lost; b.complet = j.State.full;
        b.note = Math.Round(1 + j.State.rating * 4, 2); // même échelle que la fiche et le journal Unity
        b.chevauchements = foule.Close; b.marche = foule.Seen;
        return b;
    }

    static ParkOffer? Choisir(ParkSession j, string profil, Random hasard)
    {
        var o = Offres(j).Where(x => x.Available).ToList();
        if (o.Count == 0) return null;
        switch (profil)
        {
            case "rentable":
            {
                // il attend l'amélioration la plus rentable si elle arrive dans la minute
                var tout = Offres(j).Where(x => x.Available || x.Reason == "Solde insuffisant").OrderBy(x => x.Cost / Math.Max(.01, Gain(j, x))).First();
                if (tout.Available) return tout;
                if ((tout.Cost - j.Coins) / Math.Max(1, j.IncomePerMinute) < 1) return null;
                return o.OrderBy(x => x.Cost / Math.Max(.01, Gain(j, x))).First();
            }
            case "batisseur": return o.OrderBy(x => x.Kind == Upgrade.Zone ? 0 : x.Kind == Upgrade.Level ? 1 + x.Level * .1 : 3).ThenBy(x => x.Cost).First();
            case "obstine": return o.OrderBy(x => x.Kind == Upgrade.Zone ? 50 : x.Kind == Upgrade.Parking ? 40 : x.Index).ThenBy(x => x.Cost).First();
            case "distrait": return o[hasard.Next(o.Count)];
            case "maladroit": return o.OrderByDescending(x => x.Cost / Math.Max(.01, Gain(j, x))).First();
            default: return o.OrderBy(x => x.Cost).First();
        }
    }
}

