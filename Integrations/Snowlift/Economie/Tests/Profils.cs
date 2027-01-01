// Compile as a console application with the same references and Snowlift.dll as the player.
// Profils.exe [minutes=4320] [directory=mesures] [profile=all] [onlineMinutesPerHour=60]
// First hour always continuous. Any time away uses the game's own free, capped offline credit.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Snowlift;
using F = Snowlift.Facility;
using A = Snowlift.UpgradeAxis;

static class Profils
{
    static readonly string[] Names = { "niveaux", "vitesse", "capacite", "construction", "equilibre" };
    // N = income, V = speed, C = capacity, B = build. A target remains selected
    // until affordable. Never inject money or skip the actual payment/works.
    static readonly string[] Plans = { "NNNNNCNNNVNNNB", "NVNNVNCVBNV", "NCNNCNVNBCN", "NBNNCNBNVNB", "NNVCNNBNNCNV" };
    static readonly int[] Milestones = { 5, 15, 30, 60, 180, 360, 720, 1440, 2880, 4320 };
    static readonly F[] Sites = (F[])Enum.GetValues(typeof(F));
    static readonly A[] Axes = (A[])Enum.GetValues(typeof(A));
    const int Hz = Balance.Hz;
    const string Header = "profil,minutes,minutes_actives,saison,recettes_ct,retour_ct,depenses_ct,solde_ct,recettes_60s_ct,sites,achats_niveau,achats_vitesse,achats_capacite,constructions,niv_max,niv_melezes,places_melezes,vitesse_melezes,embarques,places_offertes,occupation_pct,file_max,saturation_pct,attente_moy_s,plus_longue_epargne_s,premier_achat_s,premiere_vitesse_s,premier_siege_s,premiere_ouverture_s,detail_niveaux";
    static string Csv(params object[] fields) => string.Join(",", fields.Select(x => Convert.ToString(x, CultureInfo.InvariantCulture)));
    static void Check(bool ok, string what) { if (!ok) throw new InvalidDataException(what); }

    // Inspect the entire price grid even if the free agent does not get to 1,000 in 72 h.
    static void CheckCurves(string dir)
    {
        if (Balance.MaxLevel(F.Turquoise,A.Fare) < 1000) return; // Reference player
        var rows = new List<string> { "site,axe,niveau,prix_suivant_ct,investi_ct" };
        var book = new Balance();
        foreach (var f in Sites)
        foreach (var axis in new[] { A.Fare,A.Speed,A.Primary })
        {
            if (axis != A.Fare && !Balance.IsLift(f)) continue;
            int cap = Balance.MaxLevel(f,axis);
            if (cap == 0) continue;
            long total = 0;
            int previous = 0;
            for (int level = 1; level <= cap; level++)
            {
                int price = book.PriceCents(f,axis,level);
                if (level == cap) Check(price == 0, "Devis après maximum " + f);
                else Check(price > previous, "Courbe non croissante " + f + "/" + axis + "/" + level);
                if (axis != A.Fare || level is 1 or 12 or 25 or 50 or 100 or 150 or 300 or 500 or 800 or 1000)
                    rows.Add(Csv(f,axis,level,price,total));
                total = checked(total + price);
                previous = price;
            }
            // Optional reflection keeps this exact runner executable against the pre-update DLL.
            var range = typeof(Balance).GetMethod("TotalCents");
            if (range != null)
                Check((long)range.Invoke(null,new object[]{f,axis,1,cap}) == total, "Cumul incorrect " + f + "/" + axis);
        }
        File.WriteAllLines(Path.Combine(dir,"courbes.csv"),rows);
    }

    // Untouched new career. Waiting here is measured, not the agent's input cadence.
    // The seat amount is a savings benchmark only. No level lock is bypassed.
    static void Opening(string dir)
    {
        var g = StationSimulation.NewProfile(false);
        var offers = new[] { g.Offer(F.Turquoise,A.Fare), g.Offer(F.Turquoise,A.Speed),
            g.Offer(F.Turquoise), g.Offer(F.Parking), g.Offer(F.Blue), g.Offer(F.Restaurant) };
        var funds = offers.Select(o => o.PriceCents <= g.CoinsCents ? 0d : -1d).ToArray();
        var sales = offers.Select(o => -1d).ToArray();
        var rows = new List<string> { "site,axe,prix_ct,avec_solde_initial_s,recettes_seules_s" };
        while (g.Tick < 60*60*Hz && Array.IndexOf(sales,-1d) >= 0)
        {
            g.Step(StationSimulation.StepSeconds);
            for (int i=0; i<offers.Length; i++)
            {
                if (funds[i] < 0 && g.CoinsCents >= offers[i].PriceCents) funds[i] = Math.Round((double)g.Tick/Hz,2);
                if (sales[i] < 0 && g.EarnedCents >= offers[i].PriceCents) sales[i] = Math.Round((double)g.Tick/Hz,2);
            }
        }
        for (int i=0; i<offers.Length; i++)
            rows.Add(Csv(offers[i].Facility,offers[i].Axis,offers[i].PriceCents,funds[i],sales[i]));
        File.WriteAllLines(Path.Combine(dir,"ouverture.csv"),rows);
    }

    sealed class Career
    {
        readonly StationSimulation g = StationSimulation.NewProfile(false);
        readonly int profile;
        readonly string name;
        readonly Balance balance = new Balance();
        readonly int[] bought = new int[4], first = { -1, -1, -1, -1 };
        readonly List<string> alerts = new List<string>();
        readonly List<string> effects = new List<string>();
        readonly Queue<StationEvent> sales = new Queue<StationEvent>();
        readonly int[,] counts = new int[Sites.Length,StationLayout.GateCount];
        readonly bool[] sampledSpeed = new bool[3];
        readonly List<string> journal = new List<string>();
        public readonly List<string> rows = new List<string>();
        public readonly List<long> totals = new List<long>();
        long earned, spent, offline, previous, lastBuy, longest, waitTicks, served;
        int time, decision = 8, turn, peak, full, sampled, boardings, offered, seatAt = -1;
        Offer target;
        bool selected;
        int AvailableSites => Sites.Count(Open);
        bool Open(F f) => f switch
        {
            F.Season => false,
            F.Orange => g.RouteOpen(2), F.Violet => g.RouteOpen(3),
            _ => g.ActiveLevel(f) > 0
        };

        public Career(int id)
        {
            profile = id; name = Names[id];
            Check(!g.Unlimited && g.Visitors.Count == 0 && g.Tick == 0, "Ouverture invalide");
            journal.Add("seconde,saison,site,axe,unite,cible,prix_ct,intervalle_achat_s,solde_ct,ventes_120s,gain_unitaire_ct,amortissement_min");
            effects.Add("seconde,site,axe,cible,places_temoin,places_achat,pax_temoin,pax_achat,duree_temoin_s,duree_achat_s,recette_temoin_ct,recette_achat_ct");
            g.Happened += CountSale;
        }

        void CountSale(StationEvent e)
        {
            if (e.Kind == StationEventKind.Season) { sales.Clear(); Array.Clear(counts,0,counts.Length); }
            if (e.Kind == StationEventKind.BusArrived || e.Kind == StationEventKind.Trick) return;
            if (e.AmountCents <= 0 && e.Kind != StationEventKind.Boarded && e.Kind != StationEventKind.Arrived) return;
            if ((uint)e.Unit >= StationLayout.GateCount) return;
            sales.Enqueue(e);
            counts[(int)e.Facility, e.Unit]++;
        }

        void ExpireSales()
        {
            while (sales.Count > 0 && sales.Peek().Tick <= g.Tick - 120*Hz)
            {
                var e = sales.Dequeue();
                counts[(int)e.Facility,e.Unit]--;
            }
        }

        static char Kind(F f, A a, int level)
        {
            if (a == A.Fare) return 'N';
            if (a == A.Speed || a == A.BusRate || a == A.CableSpeed || a == A.GroomSpeed) return 'V';
            if (a == A.BusStop || a == A.Primary && level == 0) return 'B';
            if (a == A.Primary && !Balance.IsLift(f) && f != F.Parking && f != F.Tickets && f != F.Rental && f != F.Restaurant) return 'B';
            return 'C';
        }

        IEnumerable<Offer> Options()
        {
            foreach (var f in Sites)
            {
                if (f == F.Season) continue;
                bool open = Open(f);
                if (!open && Balance.IsLift(f)) continue;
                foreach (var a in Axes)
                {
                    if (!open && a != A.Primary || Balance.MaxLevel(f, a) == 0) continue;
                    int count = f == F.Tickets && (a == A.Fare || a == A.Speed) ? g.GateCount : 1;
                    for (int i = 0; i < count; i++)
                    {
                        int unit = f == F.Tickets && (a == A.Fare || a == A.Speed) ? StationLayout.GateIndex(i) : 0;
                        var o = g.Offer(f, a, unit);
                        if (o.Level >= Balance.MaxLevel(f, a)) continue;
                        if (!o.CanBuy && o.Reason != "Solde insuffisant") continue;
                        Check(o.PriceCents > 0 && o.PriceCents == balance.PriceCents(f,a,o.Level), "Devis " + f + "/" + a);
                        yield return o;
                    }
                }
            }
        }

        double Score(Offer o, char goal)
        {
            var f = o.Facility; var a = o.Axis;
            double priority = 1;
            if (goal == 'N')
            {
                // Bias towards observed use, but still invest in newer facilities.
                double demand = f == F.Turquoise ? 1 + .2 * g.LiftWaiting(0) :
                    f == F.Tickets ? 1.05 : f == F.Rental ? .82 : f == F.School ? .75 : .50;
                if (f == F.Turquoise && o.Level < 50) demand *= profile == 2 ? 4.5 : 1.45;
                demand *= 1 + .08 * Math.Min(30, counts[(int)f,o.Unit]);
                priority = demand / (1 + o.Level * .01);
            }
            if (goal == 'B') priority = o.Level == 0 ? (f == F.Blue || f == F.Red || f == F.Black ? 3.2 : 2) : .45;
            if (goal == 'C')
            {
                if (Balance.IsLift(f) && a == A.Primary) return 1e20 / o.PriceCents;
                if (a == A.Primary) priority = f == F.Parking ? (g.Occupied >= g.Capacity - 1 ? 3 : .8) : 1.4;
                else if (a == A.Stock || a == A.CabinSize || a == A.PoolPlaces || a == A.Pupils) priority = .8;
                else if (a == A.Bumps || a == A.Slalom || a == A.GroomWidth) priority = .15 / (1 + o.Level);
                else priority = .5;
            }
            if (goal == 'V') priority = f == F.Turquoise ? 3 : f == F.Rental || f == F.Tickets ? 1.2 : .8;
            return priority / o.PriceCents;
        }

        Offer Choose()
        {
            var season = g.Offer(F.Season);
            if (season.CanBuy) return season;
            var options = Options().ToArray();
            if (options.Length == 0) return default;
            string plan = Plans[profile];
            char goal = plan[turn % plan.Length];
            // A capacity investor saves for the physical unlock, not just for small obstacles.
            if (profile == 2 && goal == 'C' && g.Level(F.Turquoise, A.Fare) < 50 && g.Level(F.Parking) >= 2)
                goal = 'N';
            foreach (char kind in new[] {goal, 'N', 'B', 'C', 'V'})
            {
                double best = -1;
                Offer choice = default;
                foreach (var o in options)
                {
                    if (Kind(o.Facility, o.Axis, o.Level) != kind) continue;
                    double score = Score(o, kind);
                    if (score > best) { best = score; choice = o; }
                }
                if (best >= 0) return choice;
            }
            return default;
        }

        void Alert(string message)
        {
            if (alerts.Count < 100) alerts.Add(name + " @" + time + "s " + message);
        }

        void ReadSeason(StationSave save, out long waiting, out int servedNow, out int boarded, out int seats)
        {
            waiting = save.waitTicks.Skip(6).Take(3).Sum(); servedNow = save.served.Skip(6).Take(3).Sum();
            boarded = save.lines.Sum(l => l.boardings); seats = save.lines.Sum(l => l.seatsOffered);
        }

        bool Buy()
        {
            ExpireSales();
            if (!selected)
            {
                target = Choose();
                selected = target.Target > target.Level;
                if (!selected) return false;
            }
            var f = target.Facility; var a = target.Axis; int unit = target.Unit;
            var o = g.Offer(f, a, unit);
            if (!o.CanBuy)
            {
                if (o.Reason != "Solde insuffisant") selected = false;
                return false;
            }
            int expected = a == A.Fare ? g.PreviewFareCents(f, a, unit, o.Target) : 0;
            int gain = a == A.Fare ? expected - g.FareCents(f,unit) : 0;
            if (a == A.Fare) Check(gain > 0, "Gain nul " + f + " " + o.Target);
            int count = counts[(int)f,unit];
            // Counterfactual at the last two minutes' actual transaction volume.
            double payback = gain > 0 && count > 0 && g.Tick >= 120*Hz ? Math.Round(2d*o.PriceCents/gain/count,2) : -1;
            if (Balance.IsLift(f) && Balance.MaxLevel(F.Turquoise,A.Primary) != 400)
                Compare(o);
            int seats = Balance.IsLift(f) ? g.SeatTarget((int)f-(int)F.Turquoise) : 0;
            if (f == F.Season)
            {
                earned += g.EarnedCents; spent += g.SpentCents;
                ReadSeason(g.Export(), out var t, out var n, out var b, out var p);
                waitTicks += t; served += n; boardings += b; offered += p;
            }
            long before = g.SpentCents;
            Check(g.Request(o) != 0, "Commande refusée");
            g.Step(StationSimulation.StepSeconds);
            Check(g.LastAccepted && g.Level(f, a, unit) == o.Target, f + " " + a + ": " + g.LastReason);
            if (f != F.Season)
            {
                Check(g.SpentCents - before == o.PriceCents, "Débit incohérent");
                if (a == A.Fare) Check(g.FareCents(f,unit) == expected, "Gain annoncé incorrect " + f);
                if (seats > 0 && a == A.Primary)
                {
                    if (g.SeatTarget((int)f-(int)F.Turquoise) > seats) { if (seatAt < 0) seatAt = time; }
                    else if (Balance.MaxLevel(F.Turquoise, A.Primary) == 400) Alert("Sièges inchangés " + f + " (ancienne version)");
                    else throw new InvalidDataException("Sièges inchangés " + f);
                }
                int group = "NVCB".IndexOf(Kind(f,a,o.Level));
                if (first[group] < 0) first[group] = time;
                bought[group]++; turn++;
            }
            long wait = g.Tick / Hz - lastBuy;
            journal.Add(Csv(time,g.Season,f,a,unit,o.Target,o.PriceCents,wait,g.CoinsCents,count,gain,payback));
            longest = Math.Max(longest, wait); lastBuy = g.Tick / Hz;
            selected = false;
            return true;
        }

        // Same exported queue, demand and seed. Both branches play for three minutes.
        // No obligation to find extra customers when the extra seats are empty.
        void Compare(Offer o)
        {
            int lift = (int)o.Facility - (int)F.Turquoise;
            if (o.Axis != A.Primary && (o.Axis != A.Speed || sampledSpeed[lift])) return;
            if (o.Axis == A.Speed) sampledSpeed[lift] = true;
            var save = g.Export();
            var control = StationSimulation.Restore(save);
            var upgraded = StationSimulation.Restore(save);
            var copy = upgraded.Offer(o.Facility,o.Axis,o.Unit);
            Check(copy.CanBuy && copy.PriceCents == o.PriceCents, "Devis différent à la reprise");
            upgraded.Request(copy);
            long before = 0, after = 0;
            control.Happened += e => { if (e.Kind == StationEventKind.Boarded && e.Facility == o.Facility) before += e.AmountCents; };
            upgraded.Happened += e => { if (e.Kind == StationEventKind.Boarded && e.Facility == o.Facility) after += e.AmountCents; };
            for (int j = 0; j < 180*Hz; j++)
            {
                control.Step(StationSimulation.StepSeconds);
                upgraded.Step(StationSimulation.StepSeconds);
            }
            int offered0 = control.SeatsOffered(lift) - g.SeatsOffered(lift);
            int offered1 = upgraded.SeatsOffered(lift) - g.SeatsOffered(lift);
            int boarded0 = control.Boardings(lift) - g.Boardings(lift);
            int boarded1 = upgraded.Boardings(lift) - g.Boardings(lift);
            Check(upgraded.LastAccepted, "Échec de l'achat témoin");
            if (o.Axis == A.Speed)
                Check(upgraded.RideSeconds(lift) > 0 && upgraded.RideSeconds(lift) < control.RideSeconds(lift), "Durée inchangée " + o.Facility);
            else
            {
                Check(upgraded.Chairs.Where(c => c.Lift == lift).Any(c => c.Capacity == upgraded.SeatTarget(lift)), "Aucun équipement remplacé");
                if (offered1 <= offered0) Alert("débit physique stagnant sur 3 min " + o.Facility);
            }
            effects.Add(Csv(time,o.Facility,o.Axis,o.Target,offered0,offered1,boarded0,boarded1,
                Math.Round(control.RideSeconds(lift),3),Math.Round(upgraded.RideSeconds(lift),3),before,after));
        }

        void PlayMinute()
        {
            long until = g.Tick + 60 * Hz;
            while (g.Tick < until)
            {
                bool boughtNow = false;
                if (g.Tick >= decision * Hz)
                {
                    boughtNow = Buy();
                    decision = (int)(g.Tick / Hz) + (boughtNow ? 8 : 2);
                }
                if (!boughtNow) g.Step(StationSimulation.StepSeconds);
                if (g.Tick % Hz != 0) continue;
                time++;
                for (int i = 0; i < 3; i++)
                {
                    if (i != 0 && !g.RouteOpen(i+1)) continue;
                    int queue = g.LiftWaiting(i);
                    peak = Math.Max(peak, queue); sampled++;
                    if (queue >= Balance.LiftQueueSize) full++;
                }
            }
        }

        void Report()
        {
            var save = g.Export();
            var restored = StationSimulation.Restore(save);
            Check(restored.SpentCents == g.SpentCents && restored.CoinsCents == g.CoinsCents && restored.Tick == g.Tick,
                "Reprise incohérente");
            ReadSeason(save, out var wait, out var clients, out var boarded, out var seats);
            seats += offered; boarded += boardings;
            int max = 0;
            var details = new List<string>();
            foreach (var f in Sites.Where(Open))
            {
                int count = f == F.Tickets ? g.GateCount : 1;
                for (int i=0; i<count; i++)
                {
                    int level = g.Level(f,A.Fare,f == F.Tickets ? StationLayout.GateIndex(i) : 0);
                    max = Math.Max(max,level);
                    details.Add(f + (f == F.Tickets ? (i+1).ToString() : "") + "=" + level);
                }
            }
            long total = checked(earned + g.EarnedCents + offline);
            long revenue = save.receipts.Where(r=>r.tick > g.Tick-60*Hz).Sum(r=>r.amountCents);
            var minute = typeof(StationSimulation).GetMethod("MinuteCents");
            if (minute != null)
            {
                foreach (var f in Sites)
                {
                    long actual = save.receipts.Where(r => r.tick > g.Tick-60*Hz && !r.busFare && r.serviceKey == 1+(int)f).Sum(r => r.amountCents);
                    long shown = 0;
                    for (int i=0; i<(f == F.Tickets ? StationLayout.GateCount : 1); i++)
                        shown += (long)minute.Invoke(g,new object[]{f,i});
                    Check(actual == shown, "Revenus affichés incohérents " + f);
                }
            }
            long gap = Math.Max(longest, g.Tick / Hz - lastBuy);
            Check(total >= previous && g.CoinsCents >= 0 && g.SpentCents >= 0, "Montant invalide");
            if (total == previous && time >= 900) Alert("aucune recette depuis le relevé précédent");
            if (max == 1000 && time < 12*3600) Alert("niveau final avant 12 h");
            if ((gap > 1800 && time < 3600) || gap > 7200) Alert("intervalle entre achats hors cible " + gap + " s actives");
            if (revenue > 1000000000L) Alert("inflation, plus de 10 M de pièces par minute");
            if (selected && target.PriceCents > g.CoinsCents + 720L*g.StandardMinute) Alert("objectif à plus de 12 h au revenu courant");
            if (time == 1800 && AvailableSites == Sites.Length-1) Alert("tous les sites en 30 min");
            if (time >= 24*3600 && g.Season == 1) Alert("saison 2 non atteinte en 24 h");
            if (time >= 3600 && served + clients > 0 && (waitTicks + wait)/(double)(served + clients)/Hz > 90) Alert("attente moyenne supérieure à 90 s");
            totals.Add(total); previous = total;
            rows.Add(Csv(name,time/60,g.Tick/Hz/60,g.Season,total-offline,offline,spent+g.SpentCents,g.CoinsCents,revenue,
                AvailableSites,bought[0],bought[1],bought[2],bought[3],max,g.Level(F.Turquoise,A.Fare),g.SeatTarget(0),
                g.Level(F.Turquoise,A.Speed),boarded,seats,Math.Round(100d*boarded/Math.Max(1,seats),2),peak,
                Math.Round(100d*full/Math.Max(1,sampled),2),Math.Round((double)(waitTicks+wait)/Math.Max(1,served+clients)/Hz,2),
                gap,first.Where(t=>t>=0).DefaultIfEmpty(-1).Min(),first[1],seatAt,first[3],string.Join("|",details)));
            Console.WriteLine(rows.Last());
        }

        public void Run(int minutes, string dir, int active)
        {
            for (int m = 1; m <= minutes; m++)
            {
                if (m <= 60 || (m-1)%60 < active) PlayMinute();
                else
                {
                    int skip = Math.Min(60-active,minutes-m+1);
                    g.MarkTime(1000000000L + time);
                    time += skip*60;
                    offline += g.ApplyAbsenceCents(1000000000L + time);
                    m += skip-1;
                }
                if (Array.IndexOf(Milestones,m) < 0 && m != minutes) continue;
                Report();
                File.WriteAllLines(Path.Combine(dir,name+"-achats.csv"),journal);
                File.WriteAllLines(Path.Combine(dir,name+"-jalons.csv"),new[] {Header}.Concat(rows));
                File.WriteAllLines(Path.Combine(dir,name+"-alertes.txt"),alerts);
                File.WriteAllLines(Path.Combine(dir,name+"-impact.csv"),effects);
            }
        }
    }

    static int Main(string[] args)
    {
        int minutes = args.Length > 0 ? int.Parse(args[0]) : 4320;
        string dir = args.Length > 1 ? args[1] : "mesures";
        string profile = args.Length > 2 ? args[2] : "all";
        int active = args.Length > 3 ? int.Parse(args[3]) : 60;
        Check(minutes > 0 && minutes <= 60*24*30 && active > 0 && active <= 60, "Durée hors limites");
        Directory.CreateDirectory(dir);
        CheckCurves(dir);
        Opening(dir);
        var careers = Enumerable.Range(0, Names.Length).Where(i => profile == "all" || profile == Names[i]).Select(i => new Career(i)).ToArray();
        Check(careers.Length > 0, "Profils : " + string.Join(", ",Names));
        Parallel.ForEach(careers, c => c.Run(minutes,dir,active));
        File.WriteAllLines(Path.Combine(dir,"profils.csv"),new[] {Header}.Concat(careers.SelectMany(c=>c.rows)));
        if (careers.Length == Names.Length)
        {
            var flags = new List<string>();
            for (int i = 1; i < careers[0].rows.Count; i++)
            {
                var order = careers.OrderByDescending(c => c.totals[i]).ToArray();
                if (order[0].totals[i] > 1.5 * order[1].totals[i])
                    flags.Add("Avance >50 % sur le deuxième : " + string.Join(" ",order[0].rows[i].Split(',').Take(2)));
            }
            File.WriteAllLines(Path.Combine(dir,"dominance.txt"),flags);
        }
        return 0;
    }
}
