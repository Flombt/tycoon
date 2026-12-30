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

    static int Main(string[] a)
    {
        Console.OutputEncoding = Console.OutputEncoding.CodePage == 65001 ? Console.OutputEncoding : new System.Text.UTF8Encoding(false);
        var site = Lire(a[1]);
        object sortie = a[0] switch
        {
            "tarifer" => Tarifer(site, double.Parse(a[2]), double.Parse(a[3]), a.Length > 4 ? double.Parse(a[4]) : 1),
            "jouer" => Jouer(site, double.Parse(a[2])),
            "occuper" => Occuper(site),
            "eprouver" => Epreuves.Tout(site, Copie),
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
            for (int n = 0; n < f.fareCosts.Length; n++) l.Add(new Achat(Upgrade.Fare, i, n, f.zone * Zone + .8 + n * pas + fin));
        }
        for (int z = 1; z < s.zones.Length; z++) l.Add(new Achat(Upgrade.Zone, z, z, z * Zone - .02));
        double dernier = (s.zones.Length - 1) * Zone + 3;
        for (int n = 1; n < s.parking.levels.Length; n++) l.Add(new Achat(Upgrade.Parking, 0, n, .9 + (dernier - .9) * (n - 1) / Math.Max(1, s.parking.levels.Length - 1)));
        l.Sort((x, y) => x.Rang.CompareTo(y.Rang));
        return l;
    }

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
            journal.Add(new { t = Math.Round((jeu.Tick - ouverture) / 1800.0, 1), quoi = a.Quoi.ToString(), qui = a.Index, cran = a.Cran, prix, revenu = Math.Round(jeu.IncomePerMinute) });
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
            duree = Math.Round((dernier - ouverture) / 108000.0, 2),
            journal
        };
    }

    // ------------------------------------------------------------------ profils
    sealed class Bilan
    {
        public string profil;
        public double premier = -1, fin = -1, secheresse, secheresse10, revenuFin, revenu10, pic, note, gainAbsence;
        public int achats, achats3, perdus, complet, visiteursMax, chevauchements, marche;
        public double[] zones;
        public Dictionary<string, double> usage = new Dictionary<string, double>();
        public List<string> erreurs = new List<string>();
        public double secheresseA;
        public List<double[]> courbe = new List<double[]>();
    }

    static readonly (string nom, float pas)[] Joueurs = { ("actif", 2), ("rentable", 2), ("batisseur", 3), ("obstine", 3), ("distrait", 40), ("maladroit", 8), ("absent", 3) };

    static object Jouer(ParkSpec s, double heuresMax)
    {
        var bilans = new Bilan[Joueurs.Length];
        Parallel.For(0, Joueurs.Length, i => bilans[i] = Partie(s, Joueurs[i].nom, Joueurs[i].pas, heuresMax));
        return bilans;
    }

    // le parc terminé, tout au maximum : dix minutes pour se remplir, huit pour mesurer
    static object Occuper(ParkSpec s)
    {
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
        for (int k = 0; k < 600 * ParkSession.Hz; k++) j.Step();
        return Occupation(j, 480);
    }

    static Dictionary<string, double> Occupation(ParkSession j, int secondes)
    {
        int n = j.Site.facilities.Length, releves = 0;
        var occupe = new double[n];
        double marche = 0, file = 0;
        for (int k = 0; k < secondes * ParkSession.Hz; k++)
        {
            j.Step();
            if (k % 60 != 0) continue;
            releves++;
            for (int i = 0; i < n; i++) occupe[i] += j.Active(i) / (double)Math.Max(1, j.Slots(i));
            marche += j.Visitors.Count(v => v.phase == Phase.Walk) / (double)Math.Max(1, j.Visitors.Count);
            file += j.Visitors.Count(v => v.phase == Phase.Queue) / (double)Math.Max(1, j.Visitors.Count);
        }
        var u = new Dictionary<string, double> { ["_marche"] = Math.Round(marche / releves, 2), ["_file"] = Math.Round(file / releves, 2) };
        for (int i = 0; i < n; i++) if (j.State.facilities[i].level > 0) u[j.Site.facilities[i].id] = Math.Round(occupe[i] / releves, 2);
        return u;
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

    static double Gain(ParkSession j, ParkOffer o)
    {
        if (o.Kind == Upgrade.Zone || o.Kind == Upgrade.Parking) return j.IncomePerMinute * .3;
        var f = j.State.facilities[o.Index];
        var a = j.Preview(o.Index, f.level, f.speed, f.fare);
        var b = j.Preview(o.Index, f.level + (o.Kind == Upgrade.Level ? 1 : 0), f.speed + (o.Kind == Upgrade.Speed ? 1 : 0), f.fare + (o.Kind == Upgrade.Fare ? 1 : 0));
        double vendus = j.SalesPerMinute(o.Index), sature = vendus > .7 * a.PerMinute ? 1 : .15;
        return vendus * (b.Fare - a.Fare) + Math.Max(0, b.PerMinute - a.PerMinute) * b.Fare * sature + (f.level == 0 ? b.Fare * Math.Min(b.PerMinute, 8) : 0);
    }

    static Bilan Partie(ParkSpec s, string profil, float pas, double heuresMax)
    {
        var b = new Bilan { profil = profil, zones = Enumerable.Repeat(-1.0, s.zones.Length).ToArray() };
        var j = new ParkSession(s);
        var foule = new Crowd();
        var hasard = new Random(7);
        long horloge = 1_000_000, sec = 0, secMax10 = 0, secMax = 0;
        int pasTicks = (int)(pas * ParkSession.Hz);
        b.zones[0] = 0;
        long t0 = j.Tick;
        long Depuis() => j.Tick - t0;
        long max = (long)(heuresMax * 3600 * ParkSession.Hz);
        while (Depuis() < max)
        {
            j.Step();
            if (j.Tick % 3 == 0 && j.Tick % 54000 < 9000) { foule.Step(j); }
            if (j.Tick % ParkSession.Hz == 0)
            {
                b.visiteursMax = Math.Max(b.visiteursMax, j.Visitors.Count);
                bool possible = Offres(j).Any(o => o.Available);
                sec = possible ? 0 : sec + 1;
                if (sec > secMax) { secMax = sec; b.secheresseA = Math.Round(Depuis() / 1800.0, 1); }
                if (Depuis() < 600 * ParkSession.Hz) secMax10 = secMax;
                b.pic = Math.Max(b.pic, j.IncomePerMinute);
                if (j.Tick % (300 * ParkSession.Hz) == 0) b.courbe.Add(new[] { j.Tick / 1800.0, Math.Round(j.IncomePerMinute), j.Coins, j.Visitors.Count });
            }
            if (Depuis() == 600 * ParkSession.Hz) b.revenu10 = j.IncomePerMinute;
            if (profil == "absent" && j.Tick % (240 * ParkSession.Hz) == 0)
            {
                // quatre minutes de jeu, puis une heure et demie dehors : la partie passe par une vraie sauvegarde
                j.MarkTime(horloge);
                double revenu = j.IncomePerMinute;
                j = new ParkSession(s, Copie(j.State));
                horloge += 5400;
                long credit = j.CreditAbsence(horloge), encore = j.CreditAbsence(horloge), recule = j.CreditAbsence(horloge - 9999);
                if (encore != 0 || recule != 0) b.erreurs.Add("absence créditée deux fois");
                b.gainAbsence = Math.Max(b.gainAbsence, revenu > 0 ? credit / revenu : 0);
            }
            if (j.Tick % pasTicks != 0) continue;
            var choix = Choisir(j, profil, hasard);
            for (int t = 0; choix.HasValue && t < 6; t++)
            {
                long avant = j.Coins;
                if (j.Buy(choix.Value))
                {
                    b.achats++;
                    if (Depuis() < 180 * ParkSession.Hz) b.achats3++;
                    if (b.premier < 0) b.premier = Depuis() / 30.0;
                    if (choix.Value.Kind == Upgrade.Zone) b.zones[choix.Value.Index] = Math.Round(Depuis() / 1800.0, 1);
                    if (avant - j.Coins != choix.Value.Cost) b.erreurs.Add("prix affiché différent du prix payé");
                    if (j.Buy(choix.Value)) b.erreurs.Add("un double toucher a acheté deux fois");
                }
                if (profil == "distrait" || profil == "maladroit") break;
                choix = Choisir(j, profil, hasard);
            }
            if (Offres(j).All(o => o.Max || o.Kind == Upgrade.Zone && o.Cost < 0)) { b.fin = Depuis() / 1800.0; break; }
        }
        // l'usage réel de chaque bâtiment, parc complet : le temps d'abord que les visiteurs atteignent la dernière zone
        for (int k = 0; k < 600 * ParkSession.Hz; k++) j.Step();
        b.usage = Occupation(j, 480);
        b.revenuFin = Math.Round(j.IncomePerMinute);
        b.secheresse = secMax; b.secheresse10 = secMax10; b.perdus = j.State.lost; b.complet = j.State.full; b.note = Math.Round(j.State.rating * 5, 2);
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
