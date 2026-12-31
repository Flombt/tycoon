using System;
using System.Collections.Generic;
using System.Linq;

namespace Vallee
{
    // Une voiture prête ne retient jamais les autres. Portage de tests/parking.js : mêmes tirages, mêmes lignes.
    static class Cars
    {
        const int HZ = Session.HZ;
        static int bad;
        static void Fail(string what) { bad++; Console.WriteLine("ÉCHEC   " + what); }
        static string F(double v, int digits, int width) => v.ToString("F" + digits, Js.Inv).PadLeft(width);
        sealed class Seen { public int n, walkers; public double half, most, max, step, slow, people, least = 9, cars, gain; public string who = ""; }

        static Seen Watch(Session s, int seconds, Func<bool> until = null)
        {
            var r = new Seen();
            var waits = new List<double>();
            var since = new Dictionary<long, long>();
            var feet = new List<double>();
            var kerb = new Dictionary<long, long>();
            double cars = s.state.nextCar, earned = s.state.earned;
            int k = 0;
            for (; k < seconds * HZ && !(until != null && until()); k++)
            {
                s.Step();
                long now = s.Tick;
                foreach (var c in s.state.cars)
                {
                    if (c.phase == CarPhase.garee && c.toDrop == 0 && c.away == 0 && now > c.until + Session.Ticks(1.2)) { if (!since.ContainsKey(c.id)) since[c.id] = now; }
                    else if (since.TryGetValue(c.id, out long t)) { waits.Add((now - t) / (double)HZ); since.Remove(c.id); }
                }
                foreach (var v in s.waiting) if (!kerb.ContainsKey(v.id)) kerb[v.id] = v.since;
                foreach (var v in s.state.visitors) if (v.phase == Phase.parking && v.since == now && kerb.Remove(v.id, out long t)) feet.Add((now - t) / (double)HZ);
                if (k % 5 == 0) { var (gap, who) = s.Clearance(now * Session.STEP); if (gap < r.least) { r.least = gap; r.who = who; } }
            }
            foreach (long t in since.Values) waits.Add((s.Tick - t) / (double)HZ);
            foreach (long t in kerb.Values) feet.Add((s.Tick - t) / (double)HZ);
            waits.Sort();
            feet.Sort();
            double At(List<double> list, double q) => list.Count > 0 ? list[Math.Min(list.Count - 1, (int)Math.Floor(q * list.Count))] : 0;
            r.n = waits.Count; r.half = At(waits, .5); r.most = At(waits, .95); r.max = At(waits, 1);
            r.walkers = feet.Count; r.step = At(feet, .5); r.slow = At(feet, .95); r.people = At(feet, 1);
            r.cars = (s.state.nextCar - cars) / k * HZ * 60;
            r.gain = (s.state.earned - earned) / k * HZ * 60;
            return r;
        }
        static void Line(string name, Seen r) =>
            Console.WriteLine(name + r.n.ToString().PadLeft(9) + F(r.half, 1, 10) + F(r.most, 1, 8) + F(r.max, 1, 9) + r.walkers.ToString().PadLeft(9) + F(r.step, 1, 10) + F(r.slow, 1, 8) + F(r.people, 1, 9) + F(r.cars, 1, 14) + Js.Text(Js.Round(r.gain)).PadLeft(12) + F(r.least, 2, 9));

        public static int Run(string[] args)
        {
            var site = SiteMap.Make();
            long only = args.Length > 1 ? long.Parse(args[1]) : 0;
            int minutes = args.Length > 2 ? int.Parse(args[2]) : 15;
            Session Full(long seed, int level, List<Car> cars = null)
            {
                var st = Session.Complete(site, 0).state;
                st.seed = (uint)seed;
                st.parkingLevel = st.shuttleLevel = level;
                if (cars != null) { st.cars.Clear(); st.cars.AddRange(cars); st.nextCar = cars.Count; st.nextCarAt = 1000000000; }
                return new Session(site, st);
            }
            foreach (long seed in only != 0 ? new long[] { only } : new long[] { 2463534242, 77, 991, 31415 })
            {
                Console.WriteLine("tirage " + seed + " · attentes en secondes");
                Console.WriteLine("niveau    départs   médiane    95 %  maximum  piétons   médiane    95 %  maximum  voitures/min  pièces/min  écart m");
                foreach (int level in new[] { 10, 8, 6, 4, 2, 1 })
                {
                    var s = Full(seed, level);
                    for (int k = 0; k < 240 * HZ; k++) s.Step();
                    var r = Watch(s, minutes * 60);
                    Line(level.ToString().PadLeft(6) + "    ", r);
                    if (r.least < -.02) Fail("contact : " + r.who);
                    if (r.max > 60) Fail("niveau " + level + " : une voiture attend " + F(r.max, 0, 0) + " s");
                }
                // La fin de journée : le parking se remplit sans pause, puis toute la foule rentre en même temps, à pied contre les voitures.
                var c = Full(seed, 10);
                void Hurry() { if (c.state.nextCarAt > c.Tick + 45) c.state.nextCarAt = c.Tick + 45; }
                for (int k = 0; k < 300 * HZ; k++) { Hurry(); c.Step(); }
                foreach (var v in c.state.visitors) if (v.paid) v.wants = 0;
                int full40 = c.state.cars.Count;
                var e = Watch(c, 600, () => { Hurry(); return false; });
                Line("foule     ", e);
                if (full40 < 30) Fail("foule : " + full40 + " voitures seulement");
                if (e.least < -.02) Fail("contact : " + e.who);
                if (e.max > 90) Fail("foule : une voiture attend " + F(e.max, 0, 0) + " s");
                if (e.people > 60) Fail("foule : un piéton attend " + F(e.people, 0, 0) + " s");
                // Le pire moment : les quarante voitures sont prêtes au même instant.
                var all = Full(seed, 10, site.parking.levels[9].places.Select(id => new Car { id = id + 1, stall = id, group = 2, phase = CarPhase.garee }).ToList());
                var m = Watch(all, 900, () => all.state.cars.All(c => c.phase == CarPhase.part));
                Line("40 prêtes ", m);
                if (m.least < -.02) Fail("contact : " + m.who);
                if (m.max > 120) Fail("la dernière des quarante attend " + F(m.max, 0, 0) + " s");
            }
            Console.WriteLine(bad > 0 ? bad + " limite(s) dépassée(s)" : "Aucune voiture ne retient les autres.");
            return bad > 0 ? 1 : 0;
        }
    }
}
