// Exécuter avec le Site.json produit par le kit. Aucune sauvegarde sur disque.
using MobileTycoon.Park;
using System.Text.Json;
using System.Security.Cryptography;

const int Hz = ParkSession.Hz;
var json = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };
byte[] bytes = File.ReadAllBytes(args.Single());
var site = JsonSerializer.Deserialize<ParkSpec>(File.ReadAllText(args[0]), json);
int Index(string id) => Array.FindIndex(site.facilities, f => f.id == id);
int pins = Index("pins");
void Exiger(bool ok, string detail)
{
    if (!ok) throw new InvalidOperationException(detail);
}
double Sec(long ticks) => Math.Round(ticks / (double)Hz, 3);
ParkSession Reprendre(ParkSession jeu) => new(site,
    JsonSerializer.Deserialize<ParkState>(JsonSerializer.Serialize(jeu.State, json), json));

object Partie()
{
    var a = new ParkSession(site);
    long debut = a.Tick, gain = 0, vente = -1;
    int acheteur = -1;
    a.Changed += e => {
        if (e.Kind != ParkEventKind.Sale || vente >= 0) return;
        gain = e.Coins; vente = a.Tick; acheteur = e.Visitor;
    };
    ParkOffer offre;
    do
    {
        a.Step();
        offre = a.Quote(Upgrade.Speed, pins);
    } while (a.Tick - debut < 60 * Hz && (vente < 0 || !offre.Available));
    long achat = a.Tick, avant = a.Coins;
    float debit = a.Now(pins).PerMinute;
    Exiger(vente >= 0 && gain > 0 && offre.Cost > 0 && offre.Level == 1 && a.Buy(offre),
        "Gain et achat Mécanos attendus en une minute");
    long apres = a.Coins;
    float nouveau = a.Now(pins).PerMinute;
    Exiger(avant - apres == offre.Cost && !a.Buy(offre) && a.Coins == apres &&
        nouveau > debit && a.State.facilities[pins].speed == 2, "Achat ou débit invalide");

    Visitor pilote = null;
    while (a.Tick - debut < 120 * Hz && pilote == null)
    {
        a.Step();
        pilote = a.Visitors.FirstOrDefault(v => v.goal == pins && v.phase == Phase.Ride &&
            v.since > achat && a.RideProgress(v) >= .5f);
    }
    Exiger(pilote != null, "Aucun nouveau pilote après achat");
    a.State.nextCarAt = long.MaxValue / 2;
    var b = Reprendre(a);
    long reprise = b.Tick;
    int id = pilote.id, ventes = 0, tours = 1;
    long dernier = pilote.since;
    b.Changed += e => { if (e.Kind == ParkEventKind.Sale && e.Index == pins && e.Visitor == id) ventes++; };
    int lot = b.Visitors.Count;
    bool Vide(ParkSession j) => j.Visitors.Count == 0 && j.State.cars.Count == 0;
    do
    {
        Exiger(a.Coins == b.Coins && a.State.served == b.State.served &&
            a.Visitors.Count == b.Visitors.Count && a.Active(pins) == b.Active(pins) &&
            a.Reserved(pins) == b.Reserved(pins), $"Divergence à {a.Tick}");
        if (a.Tick < pilote.until && pilote.phase == Phase.Ride && pilote.goal == pins)
        {
            var v = b.Visitors.Single(x => x.id == id);
            Exiger(v.phase == pilote.phase && v.slot == pilote.slot && v.until == pilote.until &&
                (a.Where(pilote).At - b.Where(v).At).Length < .001f, "Reprise du pilote");
        }
        if (Vide(a) && Vide(b)) break;
        a.Step(); b.Step();
        if (pilote.phase == Phase.Ride && pilote.goal == pins && pilote.since != dernier)
        { tours++; dernier = pilote.since; }
    } while (a.Tick - reprise < 1800 * Hz);
    Exiger(Vide(a) && Vide(b) && ventes == tours &&
        Enumerable.Range(0, site.facilities.Length).All(i => b.Reserved(i) == 0 && b.Active(i) == 0),
        $"Évacuation ou vente du pilote {id} ({ventes})");
    return new { vente_s = Sec(vente - debut), gain, acheteur, achat_s = Sec(achat - debut),
        avant, prix = offre.Cost, apres, debit_avant = debit, debit_apres = nouveau,
        reprise_tick = reprise, pilote = id, tours, ventes, visiteurs_reprise = lot,
        vidange_s = Sec(b.Tick - reprise), restants = b.Visitors.Count, voitures = b.State.cars.Count };
}

// Cas contrôlés en mémoire, hors profil normal. Les mêmes entrées sont présentées
// aux règles du jeu, sans modifier la géométrie ni les paramètres du Site.
ParkState Situation(int i, int niveau, int nombre)
{
    int porte = site.facilities[i].door;
    var s = new ParkState { site = site.id, tick = 1, zones = site.zones.Length,
        facilities = site.facilities.Select(f => new FacilityState { id = f.id, level = f.openLevel }).ToArray(),
        nextCarAt = long.MaxValue / 2 };
    s.facilities[i].level = niveau;
    for (int n = 0; n < nombre; n++)
        s.visitors.Add(new Visitor { id = ++s.nextVisitor, phase = Phase.Queue, goal = i, epoch = s.zones,
            from = porte, to = porte, ticket = ++s.ticket, along = ParkSession.Pitch * n, wants = 1, paid = true });
    return s;
}

(double intervalle, double duree, double distance) Duel(int i, int niveau, int avant, int pendant)
{
    var s = Situation(i, niveau, 2);
    var j = new ParkSession(site, s) { Unlimited = true };
    var p = s.visitors[0]; var q = s.visitors[1];
    var arrivees = new List<int>();
    j.Changed += e => {
        if (e.Kind == ParkEventKind.Sale && e.Index == i) arrivees.Add(e.Visitor);
    };
    void Accelerer(int n)
    {
        for (int k = 0; k < n; k++) Exiger(j.Buy(j.Quote(Upgrade.Speed, i)), "Cran Mécanos indisponible");
    }
    Accelerer(avant);
    double minimum = double.PositiveInfinity;
    P3? precedent = null;
    long depart = 0, deuxieme = 0, duree = 0;
    string cas = $"{site.facilities[i].id} N{niveau}, {avant}+{pendant} crans";
    while (j.Tick < 150 * Hz && s.facilities[i].served < 2)
    {
        j.Step();
        if (p.phase == Phase.Ride && depart == 0)
        {
            depart = p.since; duree = p.until - depart;
            Accelerer(pendant);
        }
        if (q.phase != Phase.Ride) continue;
        if (deuxieme == 0) deuxieme = q.since;
        if (p.phase != Phase.Ride) continue;
        // Interpolation linéaire entre les deux échantillons de position relative.
        P3 fin = j.Where(p).At - j.Where(q).At, debut = precedent ?? fin;
        P3 delta = fin - debut;
        float Dot(P3 a, P3 b) => a.x*b.x + a.y*b.y + a.z*b.z;
        float k = Dot(delta, delta) > 0 ? Math.Clamp(-Dot(debut, delta) / Dot(delta, delta), 0f, 1f) : 0f;
        double d = (debut + delta*k).Length;
        precedent = fin;
        minimum = Math.Min(minimum, d);
        // Deux disques de rayon 1 m englobent les châssis de largeur 1,12 m et nez à 0,81 m.
        Exiger(j.RideProgress(p) > j.RideProgress(q) && d > 2, $"{cas} : rattrapage tick {j.Tick}, {d:F3} m");
    }
    Exiger(depart > 0 && deuxieme > depart && double.IsFinite(minimum) && s.facilities[i].served == 2,
        $"{cas} : deux départs chevauchants et deux arrivées attendus");
    Exiger(arrivees.SequenceEqual(new[]{p.id,q.id}), $"{cas} : ordre des ventes incorrect");
    return (Sec(deuxieme - depart), Sec(duree), Math.Round(minimum, 3));
}

object Piste(string id)
{
    int i = Index(id);
    var f = site.facilities[i];
    Exiger(f.speedLabel == "Mécanos" && f.levels.Length == 5 && f.speedCosts.Length == 4 &&
        f.levels.All(l => l.places.Length >= 2 && l.places.All(p =>
            p.pose == "pilote" && p.prop == "kart" && p.lane == 0 && p.laps == 1)), "Site incomplet " + id);
    var base1 = Duel(i, 1, 0, 0);
    var cran = Duel(i, 1, 1, 0);
    Exiger(cran.intervalle < base1.intervalle && cran.duree < base1.duree, "Mécanos sans effet " + id);
    return new { id, intervalle_s = new[] { base1.intervalle, cran.intervalle },
        duree_s = new[] { base1.duree, cran.duree },
        minimum_m_4_crans_en_course = Enumerable.Range(1, 5).Select(n => Duel(i, n, 0, 4).distance).ToArray(),
        minimum_m_par_niveau_15_duels = Enumerable.Range(1, 5).Select(n =>
            Enumerable.Range(0, 5).Min(a => Enumerable.Range(0, 5-a).Min(b => Duel(i, n, a, b).distance))).ToArray(),
        minimum_m_vitesse_max = Enumerable.Range(1, 5).Select(n => Duel(i, n, 4, 0).distance).ToArray() };
}

object Parking()
{
    var j = new ParkSession(site) { Unlimited = true };
    var s = j.State;
    for (int k = 0; k < 120 * Hz && !s.cars.Any(c => c.phase == CarPhase.Parked && c.away > 0); k++) j.Step();
    var voiture = s.cars.First(c => c.phase == CarPhase.Parked && c.away > 0);
    int place = voiture.stall;
    long t = j.Tick;
    Exiger(j.Buy(j.Quote(Upgrade.Parking, 0)), "Agrandissement refusé");
    while (j.Tick - t < 120 * Hz && s.parkingLevel == 1) j.Step();
    var b = Reprendre(j);
    Exiger(b.State.parkingLevel == 2 && b.State.cars.Any(c => c.id == voiture.id && c.stall == place),
        "Place perdue lors de l'extension N1→N2");
    return new { voiture = voiture.id, place, niveau = s.parkingLevel, extension_s = Sec(j.Tick - t) };
}

object Podium(bool plein)
{
    int i = Index("chapiteau"), capacite = site.facilities[i].levels[0].slots;
    var s = Situation(i, 1, plein ? capacite : 1);
    // Le dernier vient de s'asseoir à l'instant de référence, puis on recharge.
    foreach (var v in s.visitors)
    {
        v.phase = Phase.Seated; v.slot = v.id - 1; v.level = 1; v.since = s.tick;
    }
    var j = new ParkSession(site, s);
    long debut = s.tick;
    while (s.tick - debut <= 2 * Hz && s.facilities[i].runUntil == 0) j.Step();
    int delai = (int)(s.tick - debut);
    Exiger(delai == (plein ? 1 : 2 * Hz) && j.Visitors.All(v => v.phase == Phase.Ride &&
        v.until == s.facilities[i].runUntil), "Départ collectif incorrect");
    return new { capacite, places = s.visitors.Count, delai_apres_reprise_ticks = delai };
}

object DernierSiege(bool rempli)
{
    int i = Index("chapiteau"), places = site.facilities[i].levels[0].slots;
    var s = Situation(i, 1, rempli ? places : places-1);
    s.tick=61;
    for (int k=0;k<s.visitors.Count;k++)
    {
        var v=s.visitors[k];
        v.phase=Phase.Seated; v.slot=k; v.level=1; v.since=k==0 ? 1 : 46;
        v.along=0;
    }
    var dernier=s.visitors[^1];
    if (rempli)
    {
        dernier.phase=Phase.Access;
        var path=site.facilities[i].levels[0].places[dernier.slot].access;
        float len=0;
        for(int k=3;k<path.Length;k+=3)
            len+=new P3(path[k]-path[k-3],path[k+1]-path[k-2],path[k+2]-path[k-1]).Length;
        dernier.along=len-.001f;
    }
    var j=new ParkSession(site,s);
    // L’accès inclut aussi le raccord de la tête de file. Observer le pas de la dernière assise.
    long dernierPas=0;
    while(j.Tick<=106 && s.facilities[i].runUntil==0)
    {
        bool approche=dernier.phase==Phase.Access;
        j.Step();
        if (approche && dernier.phase!=Phase.Access) dernierPas=j.Tick;
    }
    Exiger(j.Tick==(rempli?dernierPas:106) && j.Visitors.All(v=>v.phase==Phase.Ride && v.since==j.Tick),
        $"Podium à {s.visitors.Count} occupants au pas {j.Tick}");
    return new { places, occupes=s.visitors.Count, reprise=61, derniere_assise=rempli?dernierPas:46, depart=j.Tick };
}

Exiger(site.id == "karting" && pins >= 0, "Site inattendu");
var rapport = new { site = site.id, sha256 = Convert.ToHexString(SHA256.HashData(bytes)), hz = Hz,
    partie = Partie(), duels_controles = new[] { Piste("pins"), Piste("esses"), Piste("viaduc") },
    extension = Parking(), montees = new[] { DernierSiege(false), DernierSiege(true) }, podium = new[] { Podium(false), Podium(true) } };
Console.WriteLine(JsonSerializer.Serialize(rapport, new JsonSerializerOptions { WriteIndented = true }));
