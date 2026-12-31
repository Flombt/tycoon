using System;
using System.Collections.Generic;
using System.Linq;

namespace Vallee
{
    // Joueur automatique : il achète ce qui rapporte le plus vite. Portage de tests/player.js.
    sealed class Player
    {
        const int HZ = Session.HZ;
        public double first, wait, late, done;
        public int three, buys;
        public readonly List<double> zone = new List<double>();
        public readonly List<string> log = new List<string>();
        public Session session;

        static Quote Best(Session s)
        {
            var list = new List<(Quote o, double value)>();
            var st = s.state;
            var site = s.site;
            void Add(Quote o, double gain) { if (!o.Max && (o.Open || o.reason == Session.Short)) list.Add((o, gain / o.cost)); }
            double people = Math.Max(3, s.SalesPerMinute(s.gate));
            for (int i = 0; i < site.facilities.Count; i++)
            {
                var f = site.facilities[i];
                var k = st.facilities[i];
                if (f.zone >= st.zones || k.finishAt != 0) continue;
                if (k.level == 0) { Add(s.Quote("level", i), people * f.fare * .5 + f.fare * 2); continue; }
                Preview now = s.Now(i);
                double sales = s.SalesPerMinute(i), busy = sales / Math.Max(.1, now.perMinute);
                Preview a = s.See(i, k.level + 1 > f.levels.Length ? k.level : k.level + 1, k.speed, k.fare), b = s.See(i, k.level, k.speed + 1, k.fare), c = s.See(i, k.level, k.speed, k.fare + 1);
                double room = Math.Max(.12, busy);
                Add(s.Quote("fare", i), sales * (c.fare - now.fare));
                if (k.speed <= f.speedCosts.Length) Add(s.Quote("speed", i), (b.perMinute - now.perMinute) * now.fare * room * room);
                Add(s.Quote("level", i), sales * (a.fare - now.fare) + (a.perMinute - now.perMinute) * a.fare * room * room + sales * 1.5);
            }
            var p = s.Quote("parking", 0);
            double full = (double)st.cars.Count / site.parking.levels[st.parkingLevel - 1].stalls;
            Add(p, s.IncomePerMinute * .35 * full * full);
            var z = s.Quote("zone", st.zones);
            if (!z.Max && z.Open) return z;
            if (!z.Max && z.reason == Session.Short && st.coins > z.cost * .5) return z;
            return list.Count > 0 ? list.OrderByDescending(x => x.value).First().o : null;
        }

        public static Player Play(Site site, double hours)
        {
            var s = new Session(site);
            var r = new Player();
            long start = s.Tick, affordable = s.Tick;
            double T() => (s.Tick - start) / (double)HZ;
            double end = start + hours * 3600 * HZ;
            // Ce que ressent quelqu'un qui joue : depuis combien de temps rien n'est achetable ?
            bool Possible() => new[] { "level", "speed", "fare" }.Any(k => Enumerable.Range(0, site.facilities.Count).Any(i => s.Quote(k, i).Open)) || s.Quote("parking", 0).Open || s.Quote("zone", s.state.zones).Open;
            while (s.Tick < end)
            {
                for (int k = 0; k < 20; k++) s.Step();
                if (Possible()) affordable = s.Tick;
                double dry = (s.Tick - affordable) / (double)HZ;
                if (T() < 600) r.wait = Math.Max(r.wait, dry); else r.late = Math.Max(r.late, dry);
                for (int g = 0; g < 4; g++)
                {
                    var o = Best(s);
                    if (o == null) break;
                    var n = s.Quote(o.kind, o.index);
                    if (!n.Open) break;
                    s.Buy(n);
                    r.buys++;
                    if (r.first == 0) r.first = T();
                    if (T() < 180) r.three++;
                    if (n.kind == "zone") r.zone.Add(Js.Round(T() / 6) / 10);
                    r.log.Add(s.Tick + " " + n.kind + " " + n.index + " " + n.level + " " + Js.Text(n.cost) + " " + Js.Text(s.state.coins) + " " + s.state.seed);
                }
                if (Best(s) == null && s.state.zones == site.zones.Length && s.state.facilities.All(f => f.finishAt == 0)) { r.done = T() / 3600; break; }
            }
            r.session = s;
            return r;
        }
    }
}
