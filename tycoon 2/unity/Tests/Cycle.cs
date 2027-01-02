using System;
using System.Collections.Generic;
using System.Linq;

namespace Vallee
{
    // Le cycle des visiteurs et des véhicules. Portage de tests/cycle.js : mêmes tirages, mêmes lignes.
    // Trente minutes par niveau (1, 2, 3, 5, maximum, puis une seconde graine au maximum), ensuite les entrées ferment et tout le monde rentre.
    static class Cycle
    {
        const int HZ = Session.HZ;
        static int bad;
        static void Fail(string what) { bad++; Console.WriteLine("ÉCHEC   " + what); }
        static string F(double v, int digits, int width) => v.ToString("F" + digits, Js.Inv).PadLeft(width);
        sealed class Stop { public long at; public int down, up; }

        // Un parc ordinaire à chaque étape : les terrains et les bâtiments qu'on a d'habitude à ce niveau de parking.
        static Session Park(Site site, int level, uint seed)
        {
            var st = Session.Fresh(site);
            bool top = level == 10;
            int zones = top ? 4 : level >= 5 ? 3 : level >= 3 ? 2 : 1;
            st.zones = zones; st.parkingLevel = st.shuttleLevel = level; st.seed = seed; st.goal = site.goals.Length;
            for (int i = 0; i < site.facilities.Count; i++) { var f = site.facilities[i]; if (f.zone < zones && (level > 1 || f.openLevel > 0)) st.facilities[i].level = top ? 5 : Math.Min(5, Math.Max(1, level - 1 - f.zone)); }
            return new Session(site, st);
        }
        public static int Run(string[] args)
        {
            var site = SiteMap.Make();
            int minutes = args.Length > 1 ? int.Parse(args[1]) : 30;
            Console.WriteLine("niveau  tirage       arrivées  attente max  navettes  vides  écart min  visite max  présents  pleins  sortie");
            foreach (var (level, seed) in new (int, uint)[] { (1, 2463534242), (2, 2463534242), (3, 2463534242), (5, 2463534242), (10, 2463534242), (10, 77) })
            {
                var s = Park(site, level, seed);
                string name = "niveau " + level + " tirage " + seed;
                int stalls = site.parking.levels[level - 1].stalls, ticks = minutes * 60 * HZ, quiet = 0, worst = 0, cars = 0, full = 0;
                long oldest = 0, sum = 0;
                var born = new Dictionary<long, long>();
                var stops = new List<Stop>();
                Stop stop = null;
                for (int k = 0; k < ticks; k++)
                {
                    long car = s.state.nextCar, people = s.state.nextVisitor;
                    int before = s.state.visitors.Count(v => v.phase == Phase.navette);
                    s.Step();
                    if (s.state.nextCar > car) { cars++; quiet = 0; } else if (s.Held < stalls) { quiet++; worst = Math.Max(worst, quiet); } else full++;
                    foreach (var v in s.state.visitors) { if (!born.ContainsKey(v.id)) born[v.id] = s.Tick; if (v.car != -2) oldest = Math.Max(oldest, s.Tick - born[v.id]); }
                    var bus = s.Shuttle(s.Tick * Session.STEP);
                    bool here = bus != null && Math.Abs(bus.Value.at.x - site.parking.shuttleX) < .05;
                    if (here && stop == null) { stop = new Stop { at = s.Tick }; stops.Add(stop); }
                    if (!here) stop = null;
                    if (stop != null) stop.down += s.state.visitors.Count(v => v.car == -1 && v.id > people);
                    int gone = before - s.state.visitors.Count(v => v.phase == Phase.navette);
                    if (gone > 0 && stop != null) stop.up += gone;
                    sum += s.state.visitors.Count;
                }
                int empty = stops.Count(q => q.down == 0 && q.up == 0 && q != stop);
                var loads = stops.Where(q => q.down > 0).ToArray();
                double gap = double.PositiveInfinity;
                for (int k = 1; k < loads.Length; k++) gap = Math.Min(gap, (loads[k].at - loads[k - 1].at) / (double)HZ);
                s.closed = true; s.state.nextCarAt = 1000000000;
                int away = 0;
                for (; away < 40 * 60 * HZ && (s.state.visitors.Count > 0 || s.state.cars.Count > 0); away++) s.Step();
                double H(double v) => v / HZ;
                Console.WriteLine(level.ToString().PadLeft(6) + "  " + seed.ToString().PadRight(12) + cars.ToString().PadLeft(9) + F(H(worst), 0, 13) + stops.Count.ToString().PadLeft(10) + empty.ToString().PadLeft(7) + (double.IsInfinity(gap) ? "—".PadLeft(11) : F(gap, 0, 11)) +
                    F(H(oldest) / 60, 1, 12) + F(sum / (double)ticks, 0, 10) + (F(full / (double)ticks * 100, 0, 0) + " %").PadLeft(8) + F(H(away) / 60, 1, 8));
                if (worst > 45 * HZ) Fail(name + " : " + F(H(worst), 0, 0) + " s sans arrivée alors qu’une place est libre");
                if (empty > 0) Fail(name + " : la navette s’arrête " + empty + " fois pour personne");
                if (gap < 180) Fail(name + " : " + F(gap, 0, 0) + " s seulement entre deux navettes qui déposent");
                if (oldest > (s.Visit * 1.2 + 240) * HZ) Fail(name + " : une visite dure " + F(H(oldest) / 60, 0, 0) + " min");   // la plus longue durée accordée, puis l'activité en cours et le retour
                if (away > 15 * 60 * HZ) Fail(name + " : " + F(H(away) / 60, 0, 0) + " min pour que tout le monde sorte");
            }
            Console.WriteLine(bad > 0 ? bad + " limite(s) dépassée(s)" : "Les arrivées ne s’arrêtent jamais, et chacun rentre.");
            return bad > 0 ? 1 : 0;
        }
    }
}
