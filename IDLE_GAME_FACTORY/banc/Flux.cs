using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MobileTycoon.Park;

// La circulation telle que la personne la regarde : une demi-heure, à chaque âge du parking, avec plusieurs graines.
// La sonde de fermeture reste dans Epreuves pour que le banc reconnaisse les anciens paquets sans cette sonde.
static class Flux
{
    public const int Duree = 30 * 60, SansArrivee = 45, PremiereVoiture = 5;
    // Un séjour se termine : même au bout du plus grand parc, un quart d'heure suffit à tout le monde.
    const int SejourMax = 15 * 60, PleinSansDepart = 75;
    // Un petit parking doit se renouveler vite ; plus tard, la moitié des visites tient en dix minutes.
    const int CycleDepart = 5 * 60, SejourMedian = 10 * 60, Retours = 2, Promenades = 3;
    const double PartPlein = .5;
    static readonly int[] Niveaux = { 1, 2, 3, 5, 10 };
    static readonly uint[] Graines = { 2463534242, 7919, 104729, 1299709, 15485863 };

    sealed class Releve
    {
        public string cas;
        public int niveau, places, arrivees, arrivees_navette, arrets_navette, arrets_vides, passages_sans_arret, descentes, montees,
            departs, visiteurs, visiteurs_max, sejours, promenades_max, retours_max,
            visiteurs_fermeture, voitures_fermeture, passagers_navette_fermeture, deposes_voitures_fermeture,
            visiteurs_restants, voitures_restantes;
        public uint graine;
        public double intervalle_navette_min_s, sans_arrivee_s, sans_arrivee_a, sans_voiture_s, plein_part, plein_sans_depart_s, sejour_median_s, sejour_max_s, cycle_voiture_s,
            pas_apres_30_min_s;
    }

    public static object Tout(ParkSpec s, Func<ParkState, ParkState> copie, bool complet = false)
    {
        var defauts = new List<string>();
        var plan = new List<(string cas, int niveau, uint graine)>();
        int fin = s.parking.levels.Length;
        // Les six états restent couverts. Réserver les répétitions à toutes
        // les graines au contrôle approfondi, notamment si le trafic a changé.
        foreach (uint g in complet ? Graines : Graines.Take(1))
        {
            foreach (int n in Niveaux.Where(n => n <= fin)) plan.Add(($"parking N{n}", n, g));
            plan.Add(("parc complet", fin + 1, g));
        }
        if (!complet) plan.Add(("parc complet", fin + 1, Graines[1]));
        var r = new Releve[plan.Count];
        Parallel.For(0, plan.Count, k => r[k] = Mesurer(s, copie, plan[k].cas, plan[k].niveau, plan[k].graine));
        var court = CycleCourt(s, copie);
        defauts.AddRange(court.defauts);
        double premiere = court.premiere_voiture_s;
        foreach (var x in r)
        {
            void Non(bool faute, string quoi) { if (faute) defauts.Add($"{x.cas}, graine {x.graine} · {quoi}"); }
            Non(x.sans_arrivee_s > SansArrivee, $"{x.sans_arrivee_s:0.0} s sans arrivée de véhicule vers {x.sans_arrivee_a / 60:0.0} min");
            Non(x.arrivees_navette > 1 && x.intervalle_navette_min_s < 179, $"admissions navette espacées de {x.intervalle_navette_min_s:0.0} s seulement");
            Non(x.arrets_vides > 0, $"{x.arrets_vides} arrêts de navette sans descente ni montée sur {x.arrets_navette}");
            Non(x.places > 0 && x.arrets_navette == 0 && Sieges(s, x.niveau) > 0, "la navette annoncée ne s'arrête jamais");
            Non(x.sejour_max_s > SejourMax, $"un visiteur reste {x.sejour_max_s / 60:0.0} min sans repartir");
            Non(x.sejour_median_s > SejourMedian, $"une visite sur deux dépasse {x.sejour_median_s / 60:0.0} min");
            Non(x.niveau == 1 && x.cycle_voiture_s > CycleDepart, $"une voiture occupe sa place {x.cycle_voiture_s / 60:0.0} min au premier parking");
            Non(s.maxVisitors < 240 && x.visiteurs_max >= s.maxVisitors, $"plafond de {s.maxVisitors} visiteurs atteint : voitures et navette ne trouvent plus de place");
            Non(x.pas_apres_30_min_s < 0 || x.visiteurs_restants > 0 || x.voitures_restantes > 0,
                $"fermeture incomplète ou déposes incohérentes · {x.visiteurs_restants} visiteurs et {x.voitures_restantes} voitures encore sur place");
            Non(x.plein_part > PartPlein, $"parking plein {x.plein_part:P0} du temps");
            Non(x.plein_sans_depart_s > PleinSansDepart, $"parking plein {x.plein_sans_depart_s:0.0} s sans qu'une voiture reparte");
            Non(x.departs * 2 < x.arrivees, $"{x.departs} voitures reparties pour {x.arrivees} arrivées");
            Non(x.retours_max > Retours, $"un visiteur refait {x.retours_max} fois la même activité");
            Non(x.promenades_max > Promenades, $"un visiteur se promène {x.promenades_max} fois de suite sans rien faire");
        }
        return new
        {
            defauts, mode = complet ? "complet" : "cible", cas = plan.Count, seuils = new { duree_s = Duree, sans_arrivee_s = SansArrivee, premiere_voiture_s = PremiereVoiture, sejour_max_s = SejourMax,
                plein_sans_depart_s = PleinSansDepart, plein_part = PartPlein, sejour_median_s = SejourMedian, cycle_depart_s = CycleDepart,
                retours_max = Retours, promenades_max = Promenades, graines = plan.Select(p => p.graine).Distinct().ToArray() },
            premiere_voiture_s = premiere, cycle_visiteurs = court, releves = r
        };
    }

    static int Sieges(ParkSpec s, int niveau) => s.parking.levels[Math.Min(niveau, s.parking.levels.Length) - 1].shuttleSeats;

    // Une partie neuve montre des bâtiments prêts et personne : la première voiture se voit arriver dans les cinq secondes.
    static void Ouverture(ParkSpec s, List<string> defauts, out double premiere)
    {
        var j = s.Ouvrir();
        if (j.Tick != 0 || j.Visitors.Count != 0 || j.State.cars.Count != 0)
            defauts.Add("ouverture : la nouvelle partie doit commencer au tick zéro, sans visiteur ni voiture");
        if (j.Coins != s.startingCoins || j.State.earned != 0)
            defauts.Add($"ouverture : solde initial {j.Coins}, attendu {s.startingCoins}, aucune recette préalable");
        premiere = -1;
        int first = -1, stall = -1, group = 0;
        bool parked = false, departed = false, reused = false;
        var dropped = new HashSet<int>();
        var returned = new HashSet<int>();
        var returning = new HashSet<int>();
        for (int k = 0; k < 480 * ParkSession.Hz && !reused; k++)
        {
            j.Step();
            if (first < 0 && j.State.cars.Count > 0)
            {
                var c = j.State.cars[0]; first = c.id; stall = c.stall; group = c.group;
                if (c.phase != CarPhase.Arriving) defauts.Add("première voiture sans trajet d'arrivée");
            }
            var car = j.State.cars.FirstOrDefault(c => c.id == first);
            if (car != null)
            {
                if (premiere < 0 && EnVue(j, car)) premiere = Math.Round(j.Tick / (double)ParkSession.Hz, 2);
                parked |= car.phase == CarPhase.Parked;
                var guests = j.Visitors.Where(v => v.car == first).ToArray();
                foreach (var v in guests)
                {
                    if (dropped.Add(v.id) && (car.phase != CarPhase.Parked || v.phase != Phase.Lot))
                        defauts.Add("passager apparu hors de sa voiture stationnée");
                    if (v.phase == Phase.Lot && v.leaving) returning.Add(v.id);
                }
                foreach (int id in returning) if (!guests.Any(v => v.id == id)) returned.Add(id);
                if (guests.Length != car.away || car.toDrop + car.away + returned.Count != group)
                { defauts.Add("les passagers de la première voiture ne sont pas conservés"); break; }
                if (car.phase == CarPhase.Leaving)
                {
                    if (!departed && (!parked || dropped.Count != group || returned.Count != group || car.away != 0 || car.toDrop != 0))
                        defauts.Add("première voiture partie sans tous ses passagers");
                    departed = true;
                }
            }
            reused = departed && j.State.cars.Any(c => c.id != first && c.stall == stall && c.phase != CarPhase.Leaving);
        }
        if (premiere < 0 || premiere > PremiereVoiture) defauts.Add($"première voiture attendue en 5 s, vue à {premiere:0.0} s");
        if (!departed || !reused) defauts.Add("première voiture ou sa place non renouvelée pendant les huit premières minutes");
    }

    // Short, independently runnable admission/return checks, also run in the full circulation gate.
    public sealed class CycleResult
    {
        public List<string> defauts;
        public double premiere_voiture_s;
        public List<object> niveaux;
    }

    public static CycleResult CycleCourt(ParkSpec s, Func<ParkState, ParkState> copie)
    {
        var defauts = new List<string>();
        Ouverture(s, defauts, out double premiere);
        var niveaux = new List<object>();
        var queue = s.Ouvrir();
        Visitor quitter = null;
        for (int k = 0; k < 120 * ParkSession.Hz && quitter == null; k++)
        {
            queue.Step();
            quitter = queue.Visitors.FirstOrDefault(v => v.car >= 0 && v.phase == Phase.Queue);
        }
        if (quitter == null) defauts.Add("cas de sortie de file non éprouvé");
        else
        {
            int id = quitter.id, facility = quitter.goal;
            queue.State.cars.First(c => c.id == quitter.car).home = true;
            var before = queue.Where(quitter).At;
            queue.Step();
            if (!quitter.leaving || (queue.Where(quitter).At - before).Length > .13f)
                defauts.Add("sortie de file non continue à l'échéance");
            Banc.Reservations(queue, (fault, message) => { if (fault) defauts.Add(message); });
            queue = new ParkSession(s, copie(queue.State));
            var reload = queue.Visitors.FirstOrDefault(v => v.id == id);
            if (reload == null || !reload.leaving || reload.goal != facility)
                defauts.Add("sortie de file perdue après reprise");
            Banc.Reservations(queue, (fault, message) => { if (fault) defauts.Add(message); });
        }
        foreach (int niveau in new[] { 2, s.parking.levels.Length }.Distinct().Where(n => n <= s.parking.levels.Length && n > 1))
        {
            var state = copie(new ParkSession(s).State);
            Banc.Vieillir(s, state, niveau);
            var j = new ParkSession(s, state);
            long turn = j.State.busTurn, previous = -1;
            int arrivals = 0, returnStops = 0, maxWait = 0;
            var misses = new HashSet<string>();
            var quai = new Dictionary<int, long>();
            for (int t = 0; t < 720 * ParkSession.Hz; t++)
            {
                if (t == 260 * ParkSession.Hz) j = new ParkSession(s, copie(j.State));
                j.Step();
                if (j.State.busTurn != turn)
                {
                    turn = j.State.busTurn;
                    if (j.State.busLoad > 0)
                    {
                        if (j.Tick < 180 * ParkSession.Hz || previous >= 0 && j.Tick - previous < 180 * ParkSession.Hz)
                            misses.Add("arrivées de nouveaux passagers navette trop rapprochées");
                        previous = j.Tick; arrivals++;
                    }
                    else if (!j.State.busSkips) returnStops++;
                }
                if (t % ParkSession.Hz != 0) continue;
                var counts = j.Visitors.Where(v => v.car >= 0).GroupBy(v => v.car).ToDictionary(g => g.Key, g => g.Count());
                foreach (var c in j.State.cars)
                    if (counts.GetValueOrDefault(c.id) != c.away || c.toDrop + c.away > c.group || c.phase == CarPhase.Leaving && c.away + c.toDrop != 0)
                        misses.Add("groupe voiture incohérent");
                if (counts.Keys.Any(id => !j.State.cars.Any(c => c.id == id))) misses.Add("visiteur sans sa voiture");
                foreach (var v in j.Visitors.Where(v => v.phase == Phase.Shuttle))
                {
                    if (!quai.ContainsKey(v.id)) quai[v.id] = j.Tick;
                    maxWait = Math.Max(maxWait, (int)((j.Tick - quai[v.id]) / ParkSession.Hz));
                }
            }
            if (s.parking.levels[niveau - 1].shuttleSeats > 0 && arrivals == 0) misses.Add("aucune arrivée navette en douze minutes");
            if (maxWait > 2 * s.parking.levels[niveau - 1].shuttleSeconds + 15) misses.Add("passager de retour bloqué au quai");
            defauts.AddRange(misses.Select(m => $"N{niveau} : {m}"));
            niveaux.Add(new { niveau, admissions_navette = arrivals, passages_retour = returnStops, attente_max_quai_s = maxWait });
        }
        return new CycleResult { defauts = defauts, premiere_voiture_s = premiere, niveaux = niveaux };
    }

    // Le parking est large d'une vingtaine de mètres : à cette distance, la voiture est dans le premier écran.
    static bool EnVue(ParkSession j, Car c) => Math.Abs(j.Where(c, j.Tick * ParkSession.StepSeconds).At.x - j.Site.parking.x) < 18;

    static Releve Mesurer(ParkSpec s, Func<ParkState, ParkState> copie, string cas, int niveau, uint graine)
    {
        var etat = copie(new ParkSession(s).State);
        Banc.Vieillir(s, etat, niveau);
        etat.seed = graine;
        etat.nextCarAt = etat.tick + 1;
        etat.goal = s.goals?.Length ?? 0;
        var j = new ParkSession(s, etat);
        var x = new Releve { cas = cas, niveau = niveau, graine = graine, places = j.State.parkingLevel > 0 ? s.parking.levels[j.State.parkingLevel - 1].stalls : 0 };
        long debut = j.Tick, derniere = debut, voiture = debut, depart = debut, plein = 0;
        int voitures = j.State.nextCar, fin = Duree * ParkSession.Hz;
        var entree = new Dictionary<int, long>();
        var arrivee = new Dictionary<int, long>();
        var sejours = new List<double>();
        var cycles = new List<double>();
        var vus = new Dictionary<int, (Phase phase, int but, int promenades)>();
        var passages = new Dictionary<(int, int), int>();
        bool arret = false, enVue = false, servi = false;
        int descentes = 0, montees = 0;
        long derniereNavette = -1;

        void Silence() { double t = (j.Tick - derniere) / (double)ParkSession.Hz; if (t > x.sans_arrivee_s) { x.sans_arrivee_s = Math.Round(t, 1); x.sans_arrivee_a = (derniere - debut) / (double)ParkSession.Hz; } derniere = j.Tick; }

        for (int k = 0; k < fin; k++)
        {
            var quai = new HashSet<int>(j.Visitors.Where(v => v.phase == Phase.Shuttle).Select(v => v.id));
            int avant = j.State.nextVisitor;
            j.Step();
            if (j.State.nextCar != voitures)
            {
                voitures = j.State.nextCar;
                x.arrivees++;
                x.sans_voiture_s = Math.Max(x.sans_voiture_s, Math.Round((j.Tick - voiture) / (double)ParkSession.Hz, 1));
                voiture = j.Tick;
                Silence();
            }

            bool visible = j.Shuttle(j.Tick * ParkSession.StepSeconds, out var pose);
            bool immobile = visible && Math.Abs(pose.At.x - s.parking.shuttleX) < .02f && Sieges(s, niveau) > 0;
            if (visible) enVue = true;
            foreach (var v in j.Visitors) { quai.Remove(v.id); if (v.id > avant && v.car == -1) descentes++; }
            montees += quai.Count;
            if (immobile && !arret) { arret = true; descentes = j.Visitors.Count(v => v.id > avant && v.car == -1); montees = quai.Count; }
            else if (!immobile && arret)
            {
                arret = false;
                servi = true;
                x.arrets_navette++;
                x.descentes += descentes; x.montees += montees;
                if (descentes + montees == 0) x.arrets_vides++;
                if (descentes > 0)
                {
                    if (derniereNavette >= 0)
                    {
                        double intervalle = (j.Tick - derniereNavette) / (double)ParkSession.Hz;
                        x.intervalle_navette_min_s = x.arrivees_navette == 1 ? intervalle : Math.Min(x.intervalle_navette_min_s, intervalle);
                    }
                    derniereNavette = j.Tick; x.arrivees_navette++;
                }
                if (descentes + montees > 0) Silence();          // elle dépose ou elle reprend : dans les deux cas, on la voit arriver pour quelqu'un
            }
            if (!visible && enVue) { if (!servi) x.passages_sans_arret++; enVue = servi = false; }

            int garees = 0;
            foreach (var c in j.State.cars)
            {
                if (!arrivee.ContainsKey(c.id)) arrivee[c.id] = j.Tick;
                if (c.phase == CarPhase.Leaving && arrivee[c.id] > 0)
                {
                    cycles.Add((j.Tick - arrivee[c.id]) / (double)ParkSession.Hz);
                    arrivee[c.id] = -1;
                    x.departs++;
                    depart = j.Tick;
                }
                if (c.phase != CarPhase.Leaving) garees++;
            }
            if (garees >= x.places) { plein++; x.plein_sans_depart_s = Math.Max(x.plein_sans_depart_s, Math.Round((j.Tick - depart) / (double)ParkSession.Hz, 1)); }
            else depart = j.Tick;

            var ici = new HashSet<int>();
            foreach (var v in j.Visitors)
            {
                ici.Add(v.id);
                if (!entree.ContainsKey(v.id)) { entree[v.id] = j.Tick; vus[v.id] = (v.phase, v.goal, 0); x.visiteurs++; }
                var m = vus[v.id];
                if (v.phase == Phase.Ride && m.phase != Phase.Ride && s.facilities[v.goal].role == "activity")
                {
                    var cle = (v.id, v.goal);
                    passages[cle] = passages.GetValueOrDefault(cle) + 1;
                    x.retours_max = Math.Max(x.retours_max, passages[cle]);
                }
                int promenades = v.phase == Phase.Ride ? 0 : v.phase == Phase.Pause && m.phase != Phase.Pause ? m.promenades + 1 : m.promenades;
                x.promenades_max = Math.Max(x.promenades_max, promenades);
                vus[v.id] = (v.phase, v.goal, promenades);
                x.sejour_max_s = Math.Max(x.sejour_max_s, Math.Round((j.Tick - entree[v.id]) / (double)ParkSession.Hz, 1));
            }
            x.visiteurs_max = Math.Max(x.visiteurs_max, ici.Count);
            foreach (int id in vus.Keys.Where(id => !ici.Contains(id)).ToArray())
            {
                sejours.Add((j.Tick - entree[id]) / (double)ParkSession.Hz);
                vus.Remove(id);
            }
        }
        Silence();
        x.plein_part = Math.Round(plein / (double)fin, 3);
        x.sejours = sejours.Count;
        x.sejour_median_s = Mediane(sejours);
        x.cycle_voiture_s = Mediane(cycles);

        // Mesurer aussi la dernière navette et les déposes encore en route sur une copie de la même partie.
        var dernier = new ParkSession(s, copie(j.State));
        x.visiteurs_fermeture = dernier.Visitors.Count;
        x.voitures_fermeture = dernier.State.cars.Count;
        x.passagers_navette_fermeture = dernier.Visitors.Count(v => v.car == -1);
        x.deposes_voitures_fermeture = dernier.State.cars.Sum(c => c.toDrop);
        int pas = Epreuves.Fermer(dernier, SejourMax * ParkSession.Hz);
        x.pas_apres_30_min_s = pas < 0 ? -1 : Math.Round(pas / (double)ParkSession.Hz, 1);
        x.visiteurs_restants = dernier.Visitors.Count;
        x.voitures_restantes = dernier.State.cars.Count;
        return x;
    }

    static double Mediane(List<double> l) { if (l.Count == 0) return 0; l.Sort(); return Math.Round(l[l.Count / 2], 1); }
}

