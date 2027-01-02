using System;
using System.Collections.Generic;
using System.Linq;

namespace Vallee
{
    // Où est un véhicule, et vers où pointe son nez.
    public struct Drive { public P at, nose; public bool stopped; }

    // Voitures, navette et piétons du parking : js/core/traffic.js.
    // Chaque trajet est connu à l'avance, et ne commence que s'il ne croisera personne : rien ne freine ni ne se chevauche.
    public sealed partial class Session
    {
        const int BEAT = 3;
        const double AXLE = .95, CAR = .85, BUS = 1.15, PERSON = .22, KERBS = .3, BUS_LENGTH = 6.2, BUS_WIDTH = 2;
        public const double CAR_LENGTH = 2.96, CAR_WIDTH = 1.48;
        // Une voiture prête passe avant les nouvelles après PRIORITY, un piéton après CROSSING ; au-delà de FIXED, une réservation ne recule plus.
        static readonly long PRIORITY = Ticks(12), CROSSING = Ticks(20), FIXED = Ticks(50), OVERDUE = Ticks(18), WEARY = Ticks(32), DROP = Ticks(.6), BOARD = Ticks(.4), DOORS = Ticks(.3);
        static double Stay(ParkingLevel level) => Math.Max(3.5, level.shuttleSeats * .6 + 1.2);
        static double Row(int rank) => (rank >> 1) * .66;
        static double File(int rank) => .3 + rank % 2 * .62;

        // Un trajet à pied. Chacun tient sa droite, sauf entre deux voitures où il n'y a pas la place.
        // Les tableaux sont en `float` comme les Float32Array du web, les calculs en `double`.
        public sealed class Trail
        {
            public readonly Line line;
            readonly float[] s, hx, hz;
            public Trail(Line line, bool leaving)
            {
                this.line = line;
                const double G = .1;
                int n = (int)Math.Ceiling(line.length / G) + 2;
                s = new float[n]; hx = new float[n]; hz = new float[n];
                for (int i = 0; i < n; i++)
                {
                    double d = i * G, car = leaving ? line.length - d : d;
                    P a = line.At(d + .5), b = line.At(d - .5);
                    double l = Js.Hypot(a.x - b.x, a.z - b.z);
                    s[i] = car < 1.6 ? 0 : (float).2;
                    if (l > .1 || i == 0) { double u = l == 0 ? 1 : l; hx[i] = (float)((a.x - b.x) / u); hz[i] = (float)((a.z - b.z) / u); } else { hx[i] = hx[i - 1]; hz[i] = hz[i - 1]; }
                }
                for (int i = 1; i < n; i++) s[i] = (float)Math.Min((double)s[i], (double)s[i - 1] + .025);
                for (int i = n - 2; i >= 0; i--) s[i] = (float)Math.Min((double)s[i], (double)s[i + 1] + .025);
            }
            static double Mix(float[] a, double d) { d = Js.Clamp(d / .1, 0, a.Length - 1.001); int i = (int)d; double p = a[i], q = a[i + 1]; return p + (q - p) * (d - i); }
            public double Side(double d) => Mix(s, d);
            public P Heading(double d) { double x = Mix(hx, d), z = Mix(hz, d), l = Js.Hypot(x, z); if (l == 0) l = 1; return new P(x / l, 0, z / l); }
            public P At(double d, double right) { P h = Heading(d), p = line.At(d); return new P(p.x + h.z * right, 0, p.z - h.x * right); }
        }
        sealed class Bay
        {
            public int id;
            public Trail walk, home;
            public Course arrive, back, leave;
            public float[] arriving, leaving, walking, returning;
            public double away;
        }

        Line kerb;
        readonly Dictionary<int, Bay> stalls = new Dictionary<int, Bay>();
        Dictionary<int, Bay>[] lots;
        Bay[][] nearest;
        Course busIn, busOut;

        static Drive DriveOn(Course course, double seconds, double sense)
        {
            double d = course.At(seconds);
            var l = course.line;
            P at = l.At(d), a = l.At(d + AXLE), b = l.At(d - AXLE);
            double n = Js.Hypot(a.x - b.x, a.z - b.z);
            if (n == 0) n = 1;
            return new Drive { at = at, nose = new P((a.x - b.x) / n * sense, 0, (a.z - b.z) / n * sense) };
        }
        static Drive Leaving(Bay s, double t) => t < s.back.seconds + KERBS ? DriveOn(s.back, t, -1) : DriveOn(s.leave, t - s.back.seconds - KERBS, 1);
        // Quatre disques par battement couvrent toute la voiture.
        static float[] Discs(double seconds, Func<double, Drive> at)
        {
            int n = (int)Math.Ceiling(seconds * HZ / BEAT) + 1;
            var r = new float[8 * n];
            for (int k = 0; k < n; k++)
            {
                var q = at(k * BEAT * STEP);
                for (int j = 0; j < 4; j++) { r[8 * k + 2 * j] = (float)(q.at.x + q.nose.x * (j - 1.5) * .74); r[8 * k + 2 * j + 1] = (float)(q.at.z + q.nose.z * (j - 1.5) * .74); }
            }
            return r;
        }
        static bool Meet(float[] a, int na, long sa, float[] b, int nb, long sb, double gap)
        {
            int shift = (int)Js.Round((sa - sb) / (double)BEAT), la = a.Length / na / 2, lb = b.Length / nb / 2;
            double g = gap * gap;
            for (int k = Math.Max(0, -shift); k < la && k + shift < lb; k++)
            {
                int p = k * na * 2, q = (k + shift) * nb * 2;
                if (na * nb > 1 && Math.Abs((double)a[p] - b[q]) + Math.Abs((double)a[p + 1] - b[q + 1]) > 8) continue;
                for (int i = 0; i < na; i++)
                    for (int j = 0; j < nb; j++)
                    {
                        double x = (double)a[p + 2 * i] - b[q + 2 * j], z = (double)a[p + 2 * i + 1] - b[q + 2 * j + 1];
                        if (x * x + z * z < g) return true;
                    }
            }
            return false;
        }

        void Pave()
        {
            var p = site.parking;
            P hall = network.nodes[p.node];
            kerb = new Line(new[] { new P(hall.x, 0, p.road + 3.3 + .45), hall });
            const double fast = 9, slow = 3.8;
            double beat = step * BEAT;
            float[] Steps(Trail trail)
            {
                int n = (int)Math.Ceiling(trail.line.length / beat) + 1;
                var r = new float[2 * n];
                for (int k = 0; k < n; k++) { P q = trail.At(k * beat, trail.Side(k * beat)); r[2 * k] = (float)q.x; r[2 * k + 1] = (float)q.z; }
                return r;
            }
            foreach (var s in p.spots)
            {
                Line a = new Line(s.arrive, 2.1), b = new Line(s.back, 2.1), c = new Line(s.leave, 2.1);
                double road = 0, lot = c.length;
                while (a.At(road).x < -17) road += .5;
                while (c.At(lot).x > 17) lot -= .5;
                var home = Enumerable.Reverse(s.walk).ToArray();
                home[0] = kerb.At(0);
                var st = new Bay
                {
                    id = s.id, walk = new Trail(new Line(s.walk), false), home = new Trail(new Line(home), true),
                    arrive = new Course(a, d => d < road ? fast : slow, fast, 0, 2.4, 2.4), back = new Course(b, _ => 1.9, 0, 0, 1.6, 1.8),
                    leave = new Course(c, d => d > lot ? fast : slow, 0, fast, 2.6, 2.4)
                };
                st.arriving = Discs(st.arrive.seconds, t => DriveOn(st.arrive, t, 1));
                st.away = st.back.seconds + KERBS + st.leave.seconds;
                st.leaving = Discs(st.away, t => Leaving(st, t));
                st.walking = Steps(st.walk);
                st.returning = Steps(st.home);
                stalls[s.id] = st;
            }
            lots = p.levels.Select(l => l.places.ToDictionary(id => id, id => stalls[id])).ToArray();
            nearest = p.levels.Select(l => l.places.Select(id => stalls[id]).OrderBy(q => q.walk.line.length).ThenBy(q => q.id).ToArray()).ToArray();
            // La navette : elle vient de l'est par la voie du haut, s'arrête dans sa baie, repart vers l'ouest.
            double bay = network.nodes[p.shuttleNode].z - 2.3;
            var pts = p.north.Select(q =>
            {
                double u = Js.Clamp((Math.Abs(q.x - p.shuttleX) - 2) / 9, 0, 1), k = q.z > p.road - 1 ? 1 - u * u * (3 - 2 * u) : 0;
                return new P(q.x, 0, q.z + (bay - q.z) * k);
            }).ToArray();
            int cut = Array.FindIndex(pts, q => q.x <= p.shuttleX);
            var stop = new[] { new P(p.shuttleX, 0, bay) };
            busIn = new Course(new Line(pts.Take(cut).Concat(stop).ToArray()), _ => 11, 11, 0, 2.6, 2.6);
            busOut = new Course(new Line(stop.Concat(pts.Skip(cut)).ToArray()), _ => 11, 0, 11, 2.2, 2.6);
        }
        Dictionary<int, Bay> Lot(int level) => lots[level - 1];
        Bay StallOf(Car c) => stalls[c.stall];
        ParkingLevel ShuttleSpec => site.parking.levels[state.shuttleLevel - 1];

        public Drive CarPose(Car c, double time)
        {
            var s = StallOf(c);
            double t = time - c.since * STEP;
            return c.phase == CarPhase.arrive ? DriveOn(s.arrive, t, 1) : c.phase == CarPhase.garee ? DriveOn(s.arrive, 1e9, 1) : Leaving(s, t);
        }
        // Elle suit l'horloge ; shuttleAt est son premier passage à l'arrêt.
        public Drive? Shuttle(double time)
        {
            var level = ShuttleSpec;
            if (level.shuttleSeats <= 0) return null;
            double t = time - state.shuttleAt * STEP, period = level.shuttleSeconds, wait = Stay(level);
            if (t < -busIn.seconds) return null;
            // Un tour sans personne à déposer ni à reprendre n'a pas lieu. Les suivants sont attendus tant qu'ils ne sont pas décidés.
            if (state.busSkips && Turn((long)Math.Floor(time * HZ + .01)) == state.busTurn) return null;
            double phase = t < 0 ? t + period : t % period;
            if (phase > period - busIn.seconds) return DriveOn(busIn, phase - period + busIn.seconds, 1);
            if (phase < wait) return new Drive { at = busOut.line.At(0), nose = new P(-1, 0, 0), stopped = true };
            return phase - wait < busOut.seconds ? DriveOn(busOut, phase - wait, 1) : (Drive?)null;
        }

        // ---------------------------------------------------------------- une navette vient pour quelqu'un
        // Le tour n va de son entrée sur la route à la suivante. Qui vient, et si elle vient, se décide juste avant.
        long Turn(long tick) => Math.Max(0, (long)Math.Floor((tick - state.shuttleAt + Ticks(busIn.seconds)) / (double)Ticks(ShuttleSpec.shuttleSeconds)) + 1);
        int BusPlaces
        {
            get
            {
                int seats = ShuttleSpec.shuttleSeats, most = site.maxVisitors;
                return seats <= 0 ? 0 : Math.Min(most - site.arrival.groupMax, Math.Max(seats + (seats + 1) / 2 + 1, (int)Math.Floor(most * site.arrival.busShare)));
            }
        }
        void Dispatch(long turn)
        {
            var s = state;
            int seats = ShuttleSpec.shuttleSeats, riders = 0, home = 0;
            foreach (var v in s.visitors) { if (v.car == -1) riders++; if (v.phase == Phase.navette) home++; }
            int room = Math.Min(seats, BusPlaces - riders);
            bool admit = !closed && !s.opening && s.tick >= s.nextBusArrival && room > 0;
            s.busTurn = turn;
            // Ceux qui rentrent gardent leur horaire ; seules les arrivées sont rares.
            s.busLoad = admit ? Math.Min(room, (int)Math.Ceiling(seats * (.5 + .5 * Random()))) : 0;
            if (admit) s.nextBusArrival = s.tick + BUS_GAP + Ticks(25 * Random());
            s.busSkips = s.busLoad == 0 && home == 0;
        }

        bool Safe(float[] trip, bool car)
        {
            int n = car ? 4 : 1;
            var s = state;
            long now = s.tick;
            foreach (var c in s.cars)
            {
                if (c.phase == CarPhase.garee) continue;
                var st = StallOf(c);
                if (Meet(trip, n, now, c.phase == CarPhase.arrive ? st.arriving : st.leaving, 4, c.since, CAR + (car ? CAR : PERSON))) return false;
            }
            if (car)
                foreach (var v in s.visitors)
                {
                    if (v.phase != Phase.parking) continue;
                    var st = StallOf(carById[v.car]);
                    if (Meet(trip, 4, now, v.leaving ? st.returning : st.walking, 1, v.since, CAR + PERSON)) return false;
                }
            return !Bus(trip, n, now);
        }
        // La navette sera-t-elle sur ce trajet s'il commence à cet instant ? Son horaire se calcule une fois par pas.
        readonly List<Drive?> buses = new List<Drive?>();
        long busTick = -1;
        bool Bus(float[] trip, int n, long at)
        {
            if (ShuttleSpec.shuttleSeats <= 0) return false;
            long now = Tick;
            double gap = BUS + (n > 1 ? CAR + .2 : 1.2);
            int len = trip.Length / n / 2, from = (int)((at - now) / BEAT * 2);
            if (busTick != now) { busTick = now; buses.Clear(); }
            for (int h = 0; h < 2 * len; h++)
            {
                int o = (h >> 1) * n * 2;
                if (trip[o + 1] < site.parking.road - 4.5) continue;      // au sud de la route, la navette ne passe jamais
                while (buses.Count <= from + h) buses.Add(Shuttle((now + buses.Count * BEAT * .5) * STEP));
                var found = buses[from + h];
                if (found == null) continue;
                var bus = found.Value;
                if (Math.Abs(bus.at.x - trip[o]) > 9) continue;
                for (int j = -1; j < 2; j++)
                    for (int i = 0; i < n; i++)
                    {
                        double x = trip[o + 2 * i] - bus.at.x - bus.nose.x * j * 2, z = trip[o + 2 * i + 1] - bus.at.z - bus.nose.z * j * 2;
                        if (x * x + z * z < gap * gap) return true;
                    }
            }
            return false;
        }

        // ---------------------------------------------------------------- un parking plein se vide de front
        struct Trip { public float[] trip; public int n; public long since; }
        struct Slot { public float[] trip; public long at, last; }
        readonly List<Car> turns = new List<Car>();
        readonly List<Trip> moving = new List<Trip>();
        readonly List<Slot> booked = new List<Slot>();

        // Chaque voiture prête réserve le premier instant où sa voie se libère dans la demi-minute, la plus patiente d'abord.
        // Qui peut partir maintenant part, si chaque réservation plus ancienne tient encore à deux secondes près :
        // une voiture ne retient jamais une voie libre. Après cinquante secondes, une réservation ne recule plus.
        void Empty()
        {
            var s = state;
            long now = s.tick;
            turns.Clear();
            moving.Clear();
            foreach (var c in s.cars)
            {
                if (Ready(c)) turns.Add(c);
                else if (c.phase != CarPhase.garee) { var st = StallOf(c); moving.Add(new Trip { trip = c.phase == CarPhase.arrive ? st.arriving : st.leaving, n = 4, since = c.since }); }
            }
            foreach (var v in s.visitors)
                if (v.phase == Phase.parking) { var st = StallOf(carById[v.car]); moving.Add(new Trip { trip = v.leaving ? st.returning : st.walking, n = 1, since = v.since }); }
            turns.Sort((a, b) => a.until != b.until ? a.until.CompareTo(b.until) : a.id.CompareTo(b.id));
            foreach (var c in turns)
            {
                var trip = StallOf(c).leaving;
                long at = Opening(trip, now, booked.Count < 5 ? now + Ticks(30) : now);
                if (at < 0) continue;
                if (at == now)
                {
                    moving.Add(new Trip { trip = trip, n = 4, since = now });
                    if (Holds()) { SetOff(c); continue; }
                    moving.RemoveAt(moving.Count - 1);
                }
                if (booked.Count < 5) booked.Add(new Slot { trip = trip, at = at, last = now > c.until + FIXED ? at : at + Ticks(2) });
            }
        }
        bool Holds()
        {
            foreach (var b in booked) if (Opening(b.trip, b.at, b.last) < 0) return false;
            return true;
        }
        // Le premier instant entre deux dates où une voiture ne croise personne. Un obstacle à la fois, jusqu'à ce qu'aucun ne la retarde.
        long Opening(float[] trip, long at, long last)
        {
            int n = moving.Count;
            for (int clear = 0, k = 0; clear <= n; k = (k + 1) % (n + 1), clear++)
                while (k == n ? Bus(trip, 4, at) : Meet(trip, 4, at, moving[k].trip, moving[k].n, moving[k].since, CAR + (moving[k].n > 1 ? CAR : PERSON)))
                {
                    if ((at += 2 * BEAT) > last) return -1;
                    clear = 0;
                }
            return at;
        }
        void SetOff(Car c)
        {
            double kept = (Tick - c.since) * STEP;
            state.turnover = Turnover + (kept - Turnover) * .12;
            c.phase = CarPhase.part; c.since = Tick; c.until = Tick + Ticks(StallOf(c).away);
        }
        // Personne ne s'engage à pied devant les deux premières réservations : sinon la foule qui rentre retient une voiture sans fin.
        bool Yields(float[] steps)
        {
            for (int k = 0; k < 2 && k < booked.Count; k++) if (Meet(steps, 1, Tick, booked[k].trip, 4, booked[k].at, CAR + PERSON)) return false;
            return true;
        }

        bool Ready(Car c) => c.phase == CarPhase.garee && c.toDrop == 0 && c.away == 0 && Tick > c.until + Ticks(1.2);
        // Une place est libre dès que sa voiture recule ; la suivante ne vient que si sa voie le permet.
        public int Held { get { int n = 0; foreach (var c in state.cars) if (c.phase != CarPhase.part) n++; return n; } }
        int Motorists { get { int n = 0; foreach (var v in state.visitors) if (v.car >= 0) n++; foreach (var c in state.cars) n += c.toDrop; return n; } }
        // Le parc ouvre vide : ses deux premières voitures se suivent, avec des familles entières.
        bool Early => state.nextCar - state.openedAt < 2;
        // Le temps qu'une voiture garde sa place, appris de celles qui sont parties.
        double Turnover => state.turnover > 0 ? state.turnover : 40 + 2.2 * nearest[state.parkingLevel - 1][0].arrive.seconds + 1.2 * Visit;
        // Ce que le parc attire le premier jour, pour comparer avec aujourd'hui.
        double firstDay;
        double FirstDay
        {
            get
            {
                if (firstDay == 0) { double appeal = 0; foreach (var f in site.facilities) if (f.openLevel > 0) appeal += f.appeal * (1 + .15 * (f.openLevel - 1)); firstDay = (1 + site.arrival.appealGain * appeal) * .875; }
                return firstDay;
            }
        }
        // Les voitures viennent au rythme où les places se libèrent, à intervalles irréguliers, plus longs quand c'est presque plein.
        double NextGap()
        {
            var a = site.arrival;
            int lot = site.parking.levels[state.parkingLevel - 1].stalls;
            if (Early) return Math.Max(3, a.gapMin * (.7 + .3 * Random()));
            double family = (a.groupMin + a.groupMax) * .5, room = Math.Min(Math.Max(1, lot * a.fill - 1), Math.Max(1, site.maxVisitors - BusPlaces) * .92 / family);
            double full = Js.Clamp(Held / room, 0, 1.15), least = Math.Min(2.2, a.gapMin), eager = Js.Clamp(a.gapMin * FirstDay / Math.Max(.1, Demand), least, a.gapMin);
            double gap = Math.Max(eager, Turnover / room * (.7 + .36 * full));
            if (Held >= lot * a.packed) gap = Math.Max(gap, a.gapFull);          // les dernières places se donnent lentement : un grand parking continue de respirer
            double luck = Random();
            return Js.Clamp(gap * (.78 + .44 * luck), least, a.gapMax * (.7 + .3 * luck));
        }
        // Presque plus de place : les familles arrivées depuis le plus longtemps terminent, quelques-unes à la fois.
        void SendHome()
        {
            var s = state;
            long soon = s.tick + Ticks(45);
            int lot = site.parking.levels[s.parkingLevel - 1].stalls, going = 0;
            Car oldest = null;
            foreach (var c in s.cars)
            {
                if (c.phase != CarPhase.garee || c.toDrop > 0) continue;
                if (c.homeAt <= soon || Ready(c)) going++;
                else if (s.tick >= c.since + Ticks(Math.Max(75, Visit * site.arrival.visitKept)) && (oldest == null || c.id < oldest.id)) oldest = c;
            }
            if (oldest != null && going < Math.Max(2, lot / 6) + (Held >= lot ? 1 : 0)) oldest.homeAt = soon;
        }
        // Avance de la toute première voiture sur sa route : elle part une demi-seconde avant d'entrer dans la vue. La page dit ce que
        // sa caméra montre (`sight`) ; sans page, la vue s'arrête à seize mètres de l'entrée.
        public Func<P, P, bool> sight;
        long Approach(Bay st)
        {
            long t = 0;
            for (; t < 30 * HZ; t += BEAT) { var q = DriveOn(st.arrive, t * STEP, 1); if (sight != null ? sight(q.at, q.nose) : Math.Abs(q.at.x) <= 16) break; }
            return Math.Max(0, (long)Math.Floor((t - Ticks(.5)) / (double)BEAT) * BEAT);
        }

        void Arrivals()
        {
            var s = state;
            var a = site.arrival;
            long now = s.tick;
            bool beat = now % BEAT == 0;
            int all = site.parking.levels[s.parkingLevel - 1].stalls, held = Held;
            // Un parking plein laisse d'abord sortir qui attend depuis longtemps ; un piéton patient passe avant les nouvelles voitures.
            Car first = null;
            Visitor patient = null;
            long wait = held >= all ? Ticks(3) : PRIORITY;    // la prochaine voiture attend justement cette place
            foreach (var c in s.cars) if (Ready(c) && now > c.until + wait && (first == null || c.until < first.until)) first = c;
            bool yields = first != null, turn = !yields || now % (2 * BEAT) == 0;
            foreach (var v in waiting) if (now > v.since + CROSSING && (patient == null || v.since < patient.since)) patient = v;
            bool people = patient != null && (first == null || patient.since < first.until);
            int seats = site.maxVisitors - BusPlaces;
            // Entre deux départs, une voiture attendue depuis longtemps entre quand même : la route n'a jamais l'air fermée.
            bool due = !closed && now >= s.nextCarAt && (yields || people) && now > s.carAt + OVERDUE && held < all && (first == null || now < first.until + WEARY) && Motorists + a.groupMin <= seats;
            booked.Clear();
            if (now % HZ == 0 && held >= all) SendHome();
            if (yields && turn && !people && !due) Empty();
            if (!closed && beat && (!yields && !people || due) && now >= s.nextCarAt)
            {
                int least = Early ? Math.Min(3, a.groupMax) : a.groupMin, group = due ? a.groupMin : least + (int)Math.Floor(Random() * (a.groupMax - least + 1));
                bool room = Motorists + group <= seats, any = false;
                Bay place = null;
                int tries = 0;
                if (room)
                    foreach (var st in nearest[s.parkingLevel - 1])
                    {
                        if (tries == 4) break;
                        if (s.cars.Exists(c => c.stall == st.id && c.phase != CarPhase.part)) continue;
                        any = true;
                        tries++;
                        if (Safe(st.arriving, true)) { place = st; break; }
                    }
                if (place != null)
                {
                    long since = now - (s.opening ? Approach(place) : 0);
                    s.opening = false;
                    var c = new Car { id = ++s.nextCar, stall = place.id, look = (int)Math.Floor(Random() * 6), group = group, toDrop = group, phase = CarPhase.arrive, since = since, until = since + Ticks(place.arrive.seconds) };
                    c.wants = 1 + (int)Math.Floor(Random() * 4);
                    s.cars.Add(c);
                    carById[c.id] = c;
                    s.carAt = now;
                    s.nextCarAt = now + Ticks(NextGap());
                    if (Held >= all * (s.turnover > 0 ? a.crowded : .5) || Motorists >= seats * .75) SendHome();
                }
                else if (any) s.nextCarAt = now + 2 * BEAT;
                else { if (room) s.full++; SendHome(); s.nextCarAt = now + HZ; }
            }
            for (int i = 0; i < s.cars.Count; i++)
            {
                var c = s.cars[i];
                // La durée de la visite est fixée ici, une fois pour toutes.
                if (c.phase == CarPhase.arrive && now >= c.until) { c.phase = CarPhase.garee; c.until = now; c.nextDrop = now + Ticks(.5); c.homeAt = now + Ticks(Budget(c.id)); }
                else if (c.phase == CarPhase.garee && c.toDrop > 0)
                {
                    if (yields || due || !beat || now < c.nextDrop || !Safe(StallOf(c).walking, false)) continue;      // leurs places ont été gardées à l'entrée de la voiture
                    c.nextDrop = now + Ticks(.9);
                    c.toDrop--; c.away++;
                    c.until = now;
                    var v = Newcomer(site.parking.node, c.id);
                    v.phase = Phase.parking;
                    if (c.wants > 0) v.wants = c.wants;            // une famille partage son programme et revient ensemble
                }
                else if (Ready(c))
                {
                    if (!yields && !people && !due && beat && (now / BEAT + c.id) % 6 == 0 && Safe(StallOf(c).leaving, true)) SetOff(c);
                }
                else if (c.phase == CarPhase.part && now >= c.until) { carById.Remove(c.id); s.cars.RemoveAt(i--); }
            }
            // Au passage piéton on part deux par deux, dès que la voie est libre jusqu'à sa propre voiture.
            if (beat && turn && !due)
                for (int i = 0; i < waiting.Count && i < 2; i++)
                {
                    var v = waiting[i];
                    var home = StallOf(carById[v.car]).returning;
                    if (v.along > Row(i) + .02 || !Safe(home, false) || !Yields(home)) continue;
                    waiting.RemoveAt(i--);
                    v.phase = Phase.parking;
                    v.since = now;
                    v.along = v.before = 0;
                    v.from = v.to;
                }
            var level = ShuttleSpec;
            if (level.shuttleSeats <= 0) return;
            if (Turn(now) > s.busTurn) Dispatch(Turn(now));
            if (s.busSkips || now < s.shuttleAt) return;
            // Une occasion par place dans chaque sens : on descend dès l'arrêt, on monte jusqu'à la fermeture des portes.
            long phase = (now - s.shuttleAt) % Ticks(level.shuttleSeconds), leave = Ticks(Stay(level)) - DOORS - phase;
            if (leave < 0) return;
            if (!closed && phase % DROP == 0 && phase / DROP < s.busLoad) Decide(Newcomer(site.parking.shuttleNode, -1));
            if (leave % BOARD == 0 && leave / BOARD < level.shuttleSeats) foreach (var v in s.visitors) if (v.phase == Phase.navette && v.until == 0) { v.until = now; break; }
        }

        // Une portière reste ouverte pendant la descente, et s'ouvre avant que le passager qui revient ne l'atteigne.
        public bool DoorOpen(Car c)
        {
            if (c.phase != CarPhase.garee) return false;
            if (c.toDrop > 0 || Tick < c.nextDrop) return true;
            foreach (var v in state.visitors) if (v.car == c.id && v.phase == Phase.parking && v.leaving && StallOf(c).home.line.length - v.along <= 1.4) return true;
            return false;
        }

        // Un niveau s'ouvre dès la fin des travaux : aucune place existante ne bouge. Le nouvel horaire de la navette
        // attend qu'elle soit loin, puis que tous les trajets déjà calculés soient finis.
        void Enlarge()
        {
            var s = state;
            if (s.parkingAt != 0 && s.tick >= s.parkingAt) { s.parkingAt = 0; s.parkingLevel++; Raise(new News { kind = "ouvert", index = -1, upgrade = "parking" }); }
            if (s.shuttleLevel == s.parkingLevel || s.tick % BEAT != 0 || Shuttle(s.tick * STEP) != null) return;
            long last = s.tick;
            foreach (var c in s.cars) if (c.phase != CarPhase.garee) last = Math.Max(last, c.until);
            foreach (var v in s.visitors)
                if (v.phase == Phase.parking) { var st = StallOf(carById[v.car]); last = Math.Max(last, v.since + (long)Math.Ceiling((v.leaving ? st.home : st.walk).line.length / step)); }
            s.shuttleLevel = s.parkingLevel;
            s.shuttleAt = (long)Math.Ceiling((last + Ticks(busIn.seconds + 1.5)) / (double)BEAT) * BEAT;
            s.busTurn = s.busLoad = 0;
            s.busSkips = true;
            busTick = -1;
        }

        bool Cross(Visitor v)
        {
            var c = carById[v.car];
            var s = StallOf(c);
            double was = v.along;
            v.along = (Tick - v.since) * step;
            v.walked += v.along - was;
            if (v.along < (v.leaving ? s.home : s.walk).line.length) return true;
            if (!v.leaving) { v.along = v.before = 0; v.phase = Phase.marche; Decide(v); return true; }
            c.away--;
            c.until = Tick;
            if (v.tree != 0) { c.trees++; c.kind = v.tree - 1; c.net = v.net; }
            Farewell(v);
            return false;
        }
        void KerbStep(Visitor v)
        {
            int rank = waiting.IndexOf(v);
            double next = Math.Max(Row(rank), v.along - step);
            if (v.along > next) { v.walked += v.along - next; v.along = next; }
            v.aside += Js.Clamp(File(rank) - v.aside, -step * .5, step * .5);
        }
        Spot Crossing(Visitor v)
        {
            if (v.phase == Phase.trottoir) { P on = kerb.At(v.along); return new Spot { at = new P(on.x - v.aside, 0, on.z), face = new P(0, 0, -1), pose = "debout", moving = v.along < v.before - .001 }; }
            var s = StallOf(carById[v.car]);
            var l = v.leaving ? s.home : s.walk;
            double park = v.leaving ? v.along : l.line.length - v.along, side = l.Side(v.along);
            if (park < 8) side += ((v.leaving ? v.aside + (v.side - v.aside) * Math.Min(1, v.along / 5) : v.side) - side) * Math.Min(1, (8 - park) / 4);
            return new Spot { at = l.At(v.along, side), face = l.Heading(v.along), pose = "marche", moving = true };
        }

        // Épreuves : la plus petite distance entre deux corps qui ne doivent jamais se toucher.
        public (double gap, string who) Clearance(double time)
        {
            double best = 9;
            string who = "";
            void Keep(double gap, Func<string> what) { if (gap < best) { best = gap; who = what(); } }
            var cars = state.cars.Select(c => (p: CarPose(c, time), moving: c.phase != CarPhase.garee, stall: c.stall)).ToArray();
            for (int i = 0; i < cars.Length; i++)
                for (int j = i + 1; j < cars.Length; j++)
                {
                    var (a, b) = (cars[i], cars[j]);
                    if (a.moving || b.moving) Keep(Apart(a.p, b.p, CAR_LENGTH, CAR_WIDTH), () => "voitures " + a.stall + (a.moving ? "*" : "") + " et " + b.stall + (b.moving ? "*" : ""));
                }
            var bus = Shuttle(time);
            if (bus != null) foreach (var c in cars) if (c.moving) Keep(Apart(bus.Value, c.p, BUS_LENGTH, BUS_WIDTH), () => "navette et voiture");
            foreach (var v in state.visitors)
            {
                if (v.phase != Phase.parking && v.phase != Phase.trottoir) continue;
                P at = Where(v).at;
                foreach (var c in cars) Keep(Outside(at, c.p, CAR_LENGTH, CAR_WIDTH) - .17, () => "visiteur et voiture " + (c.moving ? "en marche" : "garée") + " place " + c.stall + " en " + at.x.ToString("F1", Js.Inv) + "," + at.z.ToString("F1", Js.Inv));
                if (bus != null) Keep(Outside(at, bus.Value, BUS_LENGTH, BUS_WIDTH) - .17, () => "visiteur et navette");
            }
            return (best, who);
        }
        static double Outside(P p, Drive q, double length, double width)
        {
            P h = q.nose;
            double x = p.x - q.at.x, z = p.z - q.at.z, a = Math.Abs(x * h.x + z * h.z) - length / 2, b = Math.Abs(x * h.z - z * h.x) - width / 2;
            return a > 0 && b > 0 ? Js.Hypot(a, b) : Math.Max(a, b);
        }
        static double Apart(Drive p, Drive q, double length, double width)
        {
            P u = p.nose, v = q.nose;
            double dx = q.at.x - p.at.x, dz = q.at.z - p.at.z, cos = Math.Abs(u.x * v.x + u.z * v.z), sin = Math.Abs(u.x * v.z - u.z * v.x);
            double a = length / 2, b = width / 2, c = CAR_LENGTH / 2, e = CAR_WIDTH / 2;
            return Math.Max(Math.Max(Math.Abs(dx * u.x + dz * u.z) - a - c * cos - e * sin, Math.Abs(dx * u.z - dz * u.x) - b - c * sin - e * cos),
                Math.Max(Math.Abs(dx * v.x + dz * v.z) - c - a * cos - b * sin, Math.Abs(dx * v.z - dz * v.x) - e - a * sin - b * cos));
        }
    }
}
