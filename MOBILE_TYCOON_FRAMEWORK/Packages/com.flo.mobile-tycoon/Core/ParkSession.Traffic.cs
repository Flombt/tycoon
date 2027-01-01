using System;
using System.Collections.Generic;

namespace MobileTycoon.Park
{
    // Cars, shuttle and people on foot between the car park and the park. Every trip is known to the
    // instant when it starts, and it starts only if it will meet nobody: nothing has to brake, wait
    // halfway or overlap. People wait at the crossing, cars wait in their stall or before coming in.
    public sealed partial class ParkSession
    {
        const int Beat = 3;                  // trips start on this grid, ten times a second: their positions compare one to one
        const float Lane = 1.55f, Axle = .95f, CarDisc = .85f, BusDisc = 1.15f, Person = .22f, Kerbs = .3f;
        public const float CarLength = 2.96f, CarWidth = 1.48f;

        // A way on foot. Everyone keeps to the right: no room between two parked cars nor at the lift, a little along the lane.
        sealed class Trail
        {
            const float Grain = .1f;
            readonly float[] side;
            readonly P3[] heading;
            public Line Line { get; }

            public Trail(Line line, bool leaving)
            {
                Line = line;
                int n = (int)MathF.Ceiling(line.Length / Grain) + 2;
                side = new float[n];
                heading = new P3[n];
                for (int i = 0; i < n; i++)
                {
                    float d = i * Grain, car = leaving ? line.Length - d : d;
                    P3 a = line.At(d + .5f), b = line.At(d - .5f), h = a - b;
                    bool lift = MathF.Abs(h.y) > .05f;
                    // Turning back on oneself, the right-hand side changes hands: walk the middle there instead of jumping across.
                    P3 before = (line.At(d) - line.At(d - .4f)).Flat(), after = (line.At(d + .4f) - line.At(d)).Flat();
                    bool about = before.x * after.x + before.z * after.z < -.3f;
                    side[i] = lift || about || car < 1.6f ? 0 : line.At(d).y > 1 ? .06f : .2f;
                    heading[i] = h.x * h.x + h.z * h.z > .01f || i == 0 ? h.Flat() : heading[i - 1];
                }
                for (int i = 1; i < n; i++) side[i] = MathF.Min(side[i], side[i - 1] + .025f);
                for (int i = n - 2; i >= 0; i--) side[i] = MathF.Min(side[i], side[i + 1] + .025f);
            }

            float Between(float d, out int i)
            {
                d = Math.Clamp(d / Grain, 0, side.Length - 1.001f);
                i = (int)d;
                return d - i;
            }

            public float Side(float d) { float t = Between(d, out int i); return side[i] + (side[i + 1] - side[i]) * t; }
            public P3 Heading(float d) { float t = Between(d, out int i); return P3.Lerp(heading[i], heading[i + 1], t).Flat(); }
            public P3 At(float d, float right) { P3 h = Heading(d); return Line.At(d) + new P3(h.z, 0, -h.x) * right; }
        }

        sealed class Stall
        {
            public int id;
            public Course arrive, back, leave;
            public Trail walk, home;                   // from the car to the park, and the way back from the crossing
            public P3[] arriving, leaving;             // four discs per beat cover the whole car
            public P3[] walking, returning;            // one per beat
        }

        Dictionary<int, Stall>[] stalls;
        Stall[][] nearest;                             // free places are given from the closest to the crossing
        Line kerb;
        readonly List<Visitor> waiting = new List<Visitor>();

        ParkingLevel Lot => Site.parking.levels[state.parkingLevel - 1];
        Stall StallOf(Car c) => stalls[state.parkingLevel - 1][c.stall];
        // The next level waits until nobody drives or walks in the car park, between two shuttles. From the end of the works on,
        // nobody starts: a long lot never empties by chance in the short time between two shuttles.
        // When every place keeps its place and its ways on the next level, the extension opens around those who move: nobody stops.
        bool Closing => state.parkingAt != 0 && Tick >= state.parkingAt && !steady[state.parkingLevel - 1];
        bool Holding => state.parkingAt != 0 && Tick >= state.parkingAt && !Shuttle(Tick * StepSeconds, out _);
        bool[] steady;

        void Pave()
        {
            var p = Site.parking;
            P3 origin = new P3(p.x, 0, p.z), hall = network[p.node];
            kerb = new Line(new[] { new P3(hall.x, 0, p.roadZ + p.roadWidth * .5f + .45f), hall });
            stalls = new Dictionary<int, Stall>[p.levels.Length];
            steady = new bool[p.levels.Length];
            for (int k = 0; k + 1 < p.levels.Length; k++)
            {
                var after = new Dictionary<int, StallSpec>();
                foreach (var s in p.levels[k + 1].places) after[s.id] = s;
                steady[k] = Array.TrueForAll(p.levels[k].places, s => after.TryGetValue(s.id, out var t) &&
                    Same(s.arrive, t.arrive) && Same(s.back, t.back) && Same(s.leave, t.leave) && Same(s.walk, t.walk));
            }
            nearest = new Stall[p.levels.Length][];
            float slow = p.lotSpeed, fast = p.carSpeed;
            for (int k = 0; k < stalls.Length; k++)
            {
                stalls[k] = new Dictionary<int, Stall>();
                foreach (var s in p.levels[k].places)
                {
                    var into = Points(s.arrive, origin);
                    var out_ = Points(s.leave, origin);
                    float x0 = into[0].x, x1 = out_[out_.Count - 1].x;
                    into.Insert(0, new P3(x0, 0, p.roadZ - Lane));
                    into.Insert(0, new P3(-p.roadHalf, 0, p.roadZ - Lane));
                    out_.Add(new P3(x1, 0, p.roadZ + Lane));
                    out_.Add(new P3(-p.roadHalf, 0, p.roadZ + Lane));
                    float road = p.roadHalf + x0 - 1.5f;
                    Line a = new Line(into, 1.7f), b = new Line(Points(s.back, origin), 1.7f), c = new Line(out_, 1.7f);
                    float lot = c.Length - (p.roadHalf + x1) + 1;
                    // A long loop is driven faster than a short aisle: nobody holds up the exit for the best part of a minute.
                    float Pace(float metres) => slow * Math.Clamp(metres / 34, 1, 1.5f);
                    float inward = Pace(a.Length - road), outward = Pace(lot);
                    var walk = Points(s.walk, origin);
                    walk.Add(hall);
                    var home = new List<P3>(walk);
                    home.Reverse();
                    home[0] = kerb.At(0);
                    var stall = new Stall
                    {
                        id = s.id, walk = new Trail(new Line(walk), false), home = new Trail(new Line(home), true),
                        arrive = new Course(a, d => d < road ? fast : inward, fast, 0, 2.4f, 2.4f),
                        back = new Course(b, d => 1.9f, 0, 0, 1.6f, 1.8f),
                        leave = new Course(c, d => d > lot ? fast : outward, 0, fast, 2.6f, 2.4f)
                    };
                    stall.arriving = Discs(stall.arrive.Seconds, t => Drive(stall.arrive, t, 1));
                    stall.leaving = Discs(stall.back.Seconds + Kerbs + stall.leave.Seconds, t => Leaving(stall, t));
                    stall.walking = Steps(stall.walk);
                    stall.returning = Steps(stall.home);
                    stalls[k][s.id] = stall;
                }
                nearest[k] = new Stall[stalls[k].Count];
                stalls[k].Values.CopyTo(nearest[k], 0);
                Array.Sort(nearest[k], (m, n) => m.walk.Line.Length != n.walk.Line.Length ? m.walk.Line.Length.CompareTo(n.walk.Line.Length) : m.id.CompareTo(n.id));
            }
        }

        static bool Same(float[] a, float[] b) => a.AsSpan().SequenceEqual(b);

        static List<P3> Points(float[] flat, P3 origin)
        {
            var l = new List<P3>();
            for (int i = 0; i + 2 < flat.Length; i += 3) l.Add(origin + new P3(flat[i], flat[i + 1], flat[i + 2]));
            return l;
        }

        // ---------------------------------------------------------------- where things are
        public readonly struct Pose
        {
            public readonly P3 At, Nose;       // centre between the axles, on the ground, and where the front points
            public Pose(P3 at, P3 nose) { At = at; Nose = nose; }
        }

        // Both axles stay on the ground: a car leans exactly as the ramp does.
        static Pose Drive(Course course, float seconds, float sense)
        {
            float d = course.At(seconds);
            var line = course.Line;
            P3 a = line.At(d + Axle), b = line.At(d - Axle), at = line.At(d), h = (line.At(d + .6f) - line.At(d - .6f)).Flat();
            float flat = MathF.Max(.3f, MathF.Sqrt((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z)));
            return new Pose(new P3(at.x, (a.y + b.y) * .5f, at.z), new P3(h.x * sense, (a.y - b.y) / flat * sense, h.z * sense));
        }

        static Pose Leaving(Stall s, float seconds) => seconds < s.back.Seconds + Kerbs ? Drive(s.back, seconds, -1) : Drive(s.leave, seconds - s.back.Seconds - Kerbs, 1);

        public Pose Where(Car c, float time)
        {
            var s = StallOf(c);
            float seconds = time - c.since * StepSeconds;
            return c.phase == CarPhase.Arriving ? Drive(s.arrive, seconds, 1) : c.phase == CarPhase.Parked ? Drive(s.arrive, float.MaxValue, 1) : Leaving(s, seconds);
        }

        // ---------------------------------------------------------------- a shuttle comes for somebody
        // Rotation n is on the road from its ride in to its ride out. Whether it comes, and with whom, is decided just before.
        static readonly int RideTicks = Ticks(Ride);
        long Turn(long tick) => Math.Max(0, (tick - state.shuttleAt + RideTicks) / Ticks(Lot.shuttleSeconds));
        // The shuttle is a complement to cars, not a second main entrance.
        public const int BusArrivalDelay = 180, BusArrivalInterval = 180;
        int BusPlaces => Lot.shuttleSeats <= 0 ? 0 : Math.Min(Math.Max(0, Site.maxVisitors - Site.arrival.groupMax),
            Math.Max(Lot.shuttleSeats + (Lot.shuttleSeats + 1) / 2 + 1, (int)(Site.maxVisitors * Math.Min(.15f, Site.arrival.busShare))));
        int People(int kind) { int n = 0; foreach (var v in state.visitors) if (kind < 0 ? v.car == kind : v.car >= 0) n++; return n; }

        void Dispatch(long turn)
        {
            state.busTurn = turn;
            int seats = Lot.shuttleSeats, room = Math.Min(seats, BusPlaces - People(-1)), leaving = 0;
            foreach (var v in state.visitors) if (v.phase == Phase.Shuttle) leaving++;
            // The return service keeps its original clock; only new admissions are rare.
            bool admit = !ArrivalsClosed && !state.opening && Tick >= state.nextBusArrival;
            state.busLoad = !admit || room <= 0 ? 0 : Math.Min(room, (int)MathF.Ceiling(seats * (.5f + .5f * Random())));
            if (state.busLoad > 0) state.nextBusArrival = Tick + Ticks(BusArrivalInterval + 25 * Random());
            state.busSkips = state.busLoad == 0 && leaving == 0;
        }

        // The shuttle follows the clock: in from the east, a stop in its bay, away to the west.
        public bool Shuttle(float time, out Pose pose)
        {
            var level = Lot;
            pose = default;
            if (level.shuttleSeats <= 0) return false;
            var p = Site.parking;
            // A rotation without anybody to drop nor to take stays away. The following ones are expected until they are decided.
            if (state.busSkips && Turn((long)MathF.Floor(time * Hz + .01f)) == state.busTurn) return false;
            float period = level.shuttleSeconds, phase = (time - state.shuttleAt * StepSeconds) % period, stay = Stay(level), ride = Ride;
            float k = phase > period - ride ? 1 - (period - phase) / ride : phase < stay ? 1 : 1 + (phase - stay) / ride;
            if (k >= 2) return false;
            float bay = network[p.shuttleNode].z - 2.3f, lane = p.roadZ + Lane, reach = p.roadHalf + MathF.Abs(p.shuttleX);
            P3 At(float u)
            {
                // Slows into the bay, leaves gently: distance is quadratic near the stop.
                float d = MathF.Abs(u - 1), run = d * d * reach * (u < 1 ? 1.05f : .65f), side = Math.Clamp((run - 2) / 9, 0, 1);
                return new P3(p.shuttleX + (u < 1 ? run : -run), 0, bay + (lane - bay) * side * side * (3 - 2 * side));
            }
            P3 a = At(k), h = At(k + .004f) - At(k - .004f);
            pose = new Pose(a, h.Length < 1e-3f ? new P3(-1, 0, 0) : h.Flat());
            return true;
        }

        // ---------------------------------------------------------------- nobody meets
        static P3[] Discs(float seconds, Func<float, Pose> at)
        {
            int n = (int)MathF.Ceiling(seconds * Hz / Beat) + 1;
            var r = new P3[4 * n];
            for (int k = 0; k < n; k++)
            {
                var q = at(k * Beat * StepSeconds);
                for (int j = 0; j < 4; j++) r[4 * k + j] = q.At + q.Nose * ((j - 1.5f) * .74f);
            }
            return r;
        }

        P3[] Steps(Trail l)
        {
            var r = new P3[(int)MathF.Ceiling(l.Line.Length / (step * Beat)) + 1];
            for (int k = 0; k < r.Length; k++) r[k] = l.At(k * Beat * step, l.Side(k * Beat * step));
            return r;
        }

        static bool Meet(P3[] a, int na, long sa, P3[] b, int nb, long sb, float gap)
        {
            int shift = (int)((sa - sb) / Beat), la = a.Length / na, lb = b.Length / nb, ma = na / 4, mb = nb / 4;
            float far = gap + 1.5f * (ma + mb) + 1.2f;      // from its second disc, a car never reaches further than this, even between two beats
            far *= far;
            for (int k = Math.Max(0, -shift); k < la && k + shift < lb; k++)
            {
                float mx = a[k * na + ma].x - b[(k + shift) * nb + mb].x, mz = a[k * na + ma].z - b[(k + shift) * nb + mb].z;
                if (mx * mx + mz * mz > far) continue;
                bool more = k + 1 < la && k + 1 + shift < lb;
                for (int i = 0; i < na; i++)
                    for (int j = 0; j < nb; j++)
                    {
                        ref P3 p = ref a[k * na + i], q = ref b[(k + shift) * nb + j];
                        float x = p.x - q.x, z = p.z - q.z;
                        if (MathF.Abs(p.y - q.y) >= 1.5f) continue;
                        if (more)      // two cars close in by a metre between two beats: look at the nearest point on the way
                        {
                            ref P3 p1 = ref a[(k + 1) * na + i], q1 = ref b[(k + 1 + shift) * nb + j];
                            float dx = p1.x - q1.x - x, dz = p1.z - q1.z - z, len = dx * dx + dz * dz;
                            float t = len < 1e-6f ? 0 : Math.Clamp(-(x * dx + z * dz) / len, 0, 1);
                            x += dx * t;
                            z += dz * t;
                        }
                        if (x * x + z * z < gap * gap) return true;
                    }
            }
            return false;
        }

        bool Safe(P3[] trip, bool car)
        {
            int n = car ? 4 : 1;
            foreach (var c in state.cars)
            {
                if (c.phase == CarPhase.Parked) continue;
                var s = StallOf(c);
                if (Meet(trip, n, Tick, c.phase == CarPhase.Arriving ? s.arriving : s.leaving, 4, c.since, CarDisc + (car ? CarDisc : Person))) return false;
            }
            if (car)
                foreach (var v in state.visitors)
                    if (v.phase == Phase.Lot && Meet(trip, 4, Tick, v.leaving ? StallOf(CarOf(v)).returning : StallOf(CarOf(v)).walking, 1, v.since, CarDisc + Person)) return false;
            return !Bus(trip, n, Tick);
        }

        readonly List<Pose?> buses = new List<Pose?>();       // the timetable from now on, worked out once per tick
        long busTick = -1;

        bool Bus(P3[] trip, int n, long at)
        {
            if (Lot.shuttleSeats <= 0) return false;
            if (busTick != Tick) { buses.Clear(); busTick = Tick; }
            bool car = n > 1;
            float gap = BusDisc + (car ? CarDisc + .2f : 1.2f);
            for (int h = 0; h < 2 * (trip.Length / n); h++)      // the shuttle covers metres between two beats: look in between too
            {
                int k = h / 2;
                int ahead = (int)((at - Tick) / Beat * 2) + h;
                while (buses.Count <= ahead) buses.Add(Shuttle((Tick + buses.Count * Beat * .5f) * StepSeconds, out var pose) ? pose : (Pose?)null);
                if (!(buses[ahead] is Pose bus)) continue;
                P3 near = trip[k * n + n / 4] - bus.At;
                if (near.x * near.x + near.z * near.z > 36) continue;
                for (int j = -1; j < 2; j++)
                    for (int i = 0; i < n; i++)
                    {
                        P3 d = trip[k * n + i] - bus.At - bus.Nose * (j * 2);
                        if (d.x * d.x + d.z * d.z < gap * gap && MathF.Abs(d.y) < 2) return true;
                    }
            }
            return false;
        }

        Car CarOf(Visitor v)
        {
            foreach (var c in state.cars) if (c.id == v.car) return c;
            return null;
        }

        // ---------------------------------------------------------------- a full car park empties side by side
        readonly List<Car> turns = new List<Car>();
        readonly List<(P3[] trip, int discs, long since)> moving = new List<(P3[] trip, int discs, long since)>();
        readonly List<(P3[] trip, long at, long last)> booked = new List<(P3[] trip, long at, long last)>();

        // Everyone ready to leave books the first moment their way clears within half a minute, whoever has waited longest first.
        // Whoever can go now goes now, if every earlier booking still holds within two seconds: one car never holds back a free way.
        // Stop admitting new traffic early enough to drain a full aisle.
        // A rigid time slot too soon would block crossing traffic instead.
        const int ExitPriority = 12 * Hz, CrossingPriority = 20 * Hz, FixedSlot = 50 * Hz, Overdue = 18 * Hz, Weary = 32 * Hz;
        void Empty()
        {
            foreach (var c in state.cars)
                if (Ready(c)) turns.Add(c);
                else if (c.phase != CarPhase.Parked) moving.Add((c.phase == CarPhase.Arriving ? StallOf(c).arriving : StallOf(c).leaving, 4, c.since));
            foreach (var v in state.visitors)
                if (v.phase == Phase.Lot) { var s = StallOf(CarOf(v)); moving.Add((v.leaving ? s.returning : s.walking, 1, v.since)); }
            turns.Sort((a, b) => a.until != b.until ? a.until.CompareTo(b.until) : a.id.CompareTo(b.id));
            foreach (var c in turns)
            {
                var trip = StallOf(c).leaving;
                long at = Opening(trip, Tick, booked.Count < 5 ? Tick + Ticks(30) : Tick);
                if (at < 0) continue;
                if (at == Tick)
                {
                    moving.Add((trip, 4, Tick));
                    if (Holds()) { SetOff(c); continue; }
                    moving.RemoveAt(moving.Count - 1);
                }
                if (booked.Count < 5) booked.Add((trip, at, Tick > c.until + FixedSlot ? at : at + Ticks(2)));
            }
            turns.Clear();
            moving.Clear();
        }

        bool Holds()
        {
            foreach (var b in booked) if (Opening(b.trip, b.at, b.last) < 0) return false;
            return true;
        }

        // The first moment between two dates when a car meets nobody already moving. One obstacle at a time, until none pushes it later.
        long Opening(P3[] trip, long at, long last)
        {
            for (int clear = 0, k = 0; clear <= moving.Count; k = (k + 1) % (moving.Count + 1), clear++)
                while (k == moving.Count ? Bus(trip, 4, at) : Meet(trip, 4, at, moving[k].trip, moving[k].discs, moving[k].since, CarDisc + (moving[k].discs > 1 ? CarDisc : Person)))
                {
                    if ((at += 2 * Beat) > last) return -1;
                    clear = 0;
                }
            return at;
        }

        void SetOff(Car c)
        {
            var s = StallOf(c);
            state.turnover = Turnover + ((Tick - c.since) * StepSeconds - Turnover) * .12f;
            c.phase = CarPhase.Leaving;
            c.since = Tick;
            c.until = Tick + Ticks(s.back.Seconds + Kerbs + s.leave.Seconds);
        }

        // Nobody walks into the first two bookings: otherwise the crowd going home keeps a car in its place for good.
        bool Yields(P3[] steps)
        {
            for (int k = 0; k < 2 && k < booked.Count; k++) if (Meet(steps, 1, Tick, booked[k].trip, 4, booked[k].at, CarDisc + Person)) return false;
            return true;
        }

        // ---------------------------------------------------------------- comings and goings
        // Stop new groups during the evacuation test while keeping booked returns.
        internal bool ArrivalsClosed { get; set; }
        void Arrivals()
        {
            bool beat = Tick % Beat == 0, hold = Closing;
            // A full car park first lets out who has waited long enough: nobody new comes in, and nobody leaves in their way.
            Car first = null;
            int patience = Held() >= Lot.stalls ? 3 * Hz : ExitPriority;        // the next car is waiting for this very place
            foreach (var c in state.cars) if (Ready(c) && Tick > c.until + patience && (first == null || c.until < first.until)) first = c;
            bool yield = first != null;
            // Whoever has stood at the crossing for long goes before the cars that have not started yet.
            Visitor patient = null;
            foreach (var v in waiting) if (Tick > v.since + CrossingPriority && (patient == null || v.since < patient.since)) patient = v;
            bool people = patient != null && (first == null || patient.since < first.until);
            bool turn = !yield || Tick % (2 * Beat) == 0;
            // Several groups may finish the same ride together. Between two departures, a car that has been due for a while still gets in:
            // nobody else starts until its way is free. Not when someone has been ready to go home for too long.
            bool due = !ArrivalsClosed && !hold && Tick >= state.nextCarAt && (yield || people) && Tick > state.carAt + Overdue && Held() < Lot.stalls
                && (first == null || Tick < first.until + Weary)
                && Motorists() + Site.arrival.groupMin <= Site.maxVisitors - BusPlaces;
            booked.Clear();
            if (Tick % Hz == 0 && Held() >= Lot.stalls) SendHome();       // full: the next places are prepared at once, not when the next car is due
            if (yield && turn && !hold && !people && !due) Empty();
            if (!ArrivalsClosed && beat && !hold && (!yield && !people || due) && Tick >= state.nextCarAt)
            {
                int least = Early ? Math.Min(3, Site.arrival.groupMax) : Site.arrival.groupMin;
                int group = due ? Site.arrival.groupMin : least + (int)(Random() * (Site.arrival.groupMax - least + 1));
                bool room = Motorists() + group <= Site.maxVisitors - BusPlaces, any = false;
                Stall place = null;
                int tries = 0;
                foreach (var s in nearest[state.parkingLevel - 1])
                {
                    if (!room || tries == 4) break;
                    if (Taken(s.id)) continue;
                    any = true;
                    tries++;
                    if (Safe(s.arriving, true)) { place = s; break; }
                }
                if (place != null)
                {
                    // The very first car is already close: it turns into the car park within the first seconds of the game.
                    long since = Tick - (state.opening ? Approach(place) : 0);
                    state.opening = false;
                    state.cars.Add(new Car
                    {
                        id = ++state.nextCar, stall = place.id, look = (int)(Random() * 6), group = group, toDrop = group, since = since,
                        until = since + Ticks(place.arrive.Seconds), wants = Program()
                    });
                    state.carAt = Tick;
                    state.nextCarAt = Tick + Ticks(NextGap());
                    if (Held() >= Lot.stalls * (state.turnover > 0 ? .78f : .5f) || Motorists() >= (Site.maxVisitors - BusPlaces) * .75f) SendHome();      // the first departures come before the lot or the park has filled up
                }
                else if (any) state.nextCarAt = Tick + 2 * Beat;       // the way is taken for a moment
                else
                {
                    if (room) state.full++;
                    SendHome();
                    state.nextCarAt = Tick + Ticks(1);
                }
            }
            for (int i = 0; i < state.cars.Count; i++)
            {
                var c = state.cars[i];
                if (c.phase == CarPhase.Arriving && Tick >= c.until) { c.phase = CarPhase.Parked; c.until = Tick; c.nextDrop = Tick + Ticks(.5f); c.homeAt = Tick + Ticks(VisitBudget(c.id)); }     // the door opens first
                else if (c.phase == CarPhase.Parked && c.toDrop > 0)
                {
                    if (hold || yield || due || !beat || Tick < c.nextDrop || !Safe(StallOf(c).walking, false)) continue;      // their places were kept when the car came in
                    c.nextDrop = Tick + Ticks(.9f);
                    c.toDrop--;
                    c.away++;
                    c.until = Tick;
                    var v = Newcomer(Site.parking.node, c.id);
                    if (c.wants > 0) v.wants = c.wants;      // a family shares its plans and comes back together
                    v.phase = Phase.Lot;
                }
                else if (Ready(c))
                {
                    if (!hold && !yield && !people && !due && beat && (Tick / Beat + c.id) % 6 == 0 && Safe(StallOf(c).leaving, true)) SetOff(c);
                }
                else if (c.phase == CarPhase.Leaving && Tick >= c.until) state.cars.RemoveAt(i--);
            }
            // At the crossing people leave two by two, as soon as the way is free to their own car.
            if (beat && turn && !hold && !due)
                for (int i = 0; i < waiting.Count && i < 2; i++)
                {
                    var v = waiting[i];
                    if (v.along > Row(i) + .02f || !Safe(StallOf(CarOf(v)).returning, false) || !Yields(StallOf(CarOf(v)).returning)) continue;
                    waiting.RemoveAt(i--);
                    v.phase = Phase.Lot;
                    v.since = Tick;
                    v.along = v.Before = 0;
                    v.from = v.to;
                }
            var lot = Lot;
            if (lot.shuttleSeats <= 0) return;
            if (Turn(Tick) > state.busTurn) Dispatch(Turn(Tick));
            if (state.busSkips) return;
            int phase = (int)((Tick - state.shuttleAt) % Ticks(lot.shuttleSeconds));
            int stay = StayTicks(lot);
            if (phase < 0 || phase >= stay) return;
            // Both doors use the same stop as the visible vehicle. Its passengers were counted before it came:
            // whoever is aboard steps out, derived from the saved timetable even after reload.
            if (!ArrivalsClosed && phase % DropStep == 0 && phase / DropStep < state.busLoad) Decide(Newcomer(Site.parking.shuttleNode, -1));
            int toDeparture = stay - phase - DoorClose;
            if (toDeparture >= 0 && toDeparture % BoardStep == 0 && toDeparture / BoardStep < lot.shuttleSeats)
                foreach (var v in state.visitors)
                    if (v.phase == Phase.Shuttle && v.until == 0) { v.until = Tick; break; }
        }

        // ---------------------------------------------------------------- how often cars come
        int Motorists() { int n = People(0); foreach (var c in state.cars) n += c.toDrop; return n; }

        // Cars come as fast as places come free: the car park hovers below full, neither a rush then a long silence, nor a jam.
        // An emptier one draws the next car sooner; nothing arrives faster than what the park attracts.
        float NextGap()
        {
            var a = Site.arrival;
            if (Early) return MathF.Max(3, a.gapMin * (.7f + .3f * Random()));
            float family = (a.groupMin + a.groupMax) * .5f, room = MathF.Min(MathF.Max(1, Lot.stalls * .9f - 1), MathF.Max(1, Site.maxVisitors - BusPlaces) * .92f / family);
            float full = Math.Clamp(Held() / room, 0, 1.15f), eager = Math.Clamp(a.gapMin * FirstDay / MathF.Max(.1f, Demand), MathF.Min(2.2f, a.gapMin), a.gapMin);
            float gap = MathF.Max(eager, Turnover / room * (.7f + .36f * full));
            if (Held() >= Lot.stalls * .88f) gap = MathF.Max(gap, 24);           // the last places are let go slowly, so that a large car park keeps breathing
            return Math.Clamp(gap * (.78f + .44f * Random()), MathF.Min(2.2f, a.gapMax), a.gapMax);
        }

        // The park opens empty: its first two cars follow one another and bring whole families, so that the gate has customers at once.
        const int Openers = 2;
        bool Early => state.nextCar - state.openedAt < Openers;

        // Before anyone has left, what a visit usually takes: the drive in and out, the walk there and back, and the time given to this car park.
        float Turnover => state.turnover > 0 ? state.turnover : 36 + 2.2f * nearest[state.parkingLevel - 1][0].arrive.Seconds + 1.5f * Visit;

        // How long before the edge of the first view a car has been driving, less two seconds: it comes into sight at once.
        int Approach(Stall s)
        {
            int tick = 0;
            while (tick < 30 * Hz && MathF.Abs(Drive(s.arrive, tick * StepSeconds, 1).At.x - Site.parking.x) > 16) tick += Beat;
            return Math.Max(0, tick - 2 * Hz) / Beat * Beat;
        }

        // What the park attracts on its first day, to compare with today.
        float FirstDay
        {
            get
            {
                float appeal = 0;
                foreach (var f in Site.facilities) if (f.openLevel > 0) appeal += f.appeal * (1 + .15f * (f.openLevel - 1));
                return (1 + Site.arrival.appealGain * appeal) * .875f;
            }
        }

        // Hardly any place left for the next cars: the groups that have been here longest finish their visit. A few at a time,
        // since walking back from the far end of a large park takes a while.
        void SendHome()
        {
            Car oldest = null;
            int going = 0;
            foreach (var c in state.cars)
            {
                if (c.phase != CarPhase.Parked || c.toDrop > 0) continue;
                if (c.home || Ready(c)) going++;
                else if (Tick >= c.since + Ticks(60) && (oldest == null || c.id < oldest.id)) oldest = c;
            }
            if (oldest != null && going < Math.Max(2, Lot.stalls / 6) + (Held() >= Lot.stalls ? 1 : 0)) oldest.home = true;
        }

        const float Ride = 5.5f;
        static readonly int DropStep = Ticks(.6f), BoardStep = Ticks(.4f), DoorClose = Ticks(.3f);
        static int StayTicks(ParkingLevel level) => Math.Max(Ticks(3.5f), level.shuttleSeats * DropStep + Ticks(1.2f));
        static float Stay(ParkingLevel level) => StayTicks(level) / (float)Hz;
        static float Row(int rank) => rank / 2 * .66f;
        static float File(int rank) => .3f + rank % 2 * .62f;

        // Open before a returning passenger reaches the actual door, not after disappearing.
        public bool PassengerAtDoor(Car c)
        {
            if (c.phase != CarPhase.Parked) return false;
            foreach (var v in state.visitors)
                if (v.car == c.id && v.phase == Phase.Lot && v.leaving && StallOf(c).home.Line.Length - v.along <= 1.1f) return true;
            return false;
        }

        bool Ready(Car c) => c.phase == CarPhase.Parked && c.toDrop == 0 && c.away == 0 && Tick > c.until + Ticks(1.2f);

        // A place is free as soon as its car sets off: whoever comes in next is checked against the car still driving out.
        bool Taken(int stall)
        {
            foreach (var c in state.cars) if (c.stall == stall && c.phase != CarPhase.Leaving) return true;
            return false;
        }

        int Held() { int n = 0; foreach (var c in state.cars) if (c.phase != CarPhase.Leaving) n++; return n; }

        // A finished level opens once the car park is still: the cars already there keep their place, or take a free one.
        void Enlarge()
        {
            if (!Holding) return;
            var next = Site.parking.levels[state.parkingLevel];
            // The first shuttle of the new timetable waits for every trip already under way to end.
            bool still = !steady[state.parkingLevel - 1];
            long last = Tick;
            foreach (var c in state.cars) if (c.phase != CarPhase.Parked) last = Math.Max(last, c.until);
            foreach (var v in state.visitors)
                if (v.phase == Phase.Lot)
                {
                    var s = StallOf(CarOf(v));
                    last = Math.Max(last, v.since + (long)MathF.Ceiling((v.leaving ? s.home : s.walk).Line.Length / step));
                }
            if (still && last > Tick) return;
            state.parkingAt = 0;
            state.parkingLevel++;
            // The new timetable starts as if the shuttle had just left: it never appears in the middle of the road.
            state.shuttleAt = Math.Max(Tick - Ticks(Stay(Lot) + Ride + .5f), last - Ticks(next.shuttleSeconds - Ride - 1)) / Beat * Beat;
            state.busTurn = Lot.shuttleSeats > 0 ? Turn(Tick) : 0;
            state.busLoad = 0;
            state.busSkips = Lot.shuttleSeats > 0;
            busTick = -1;
            Rehouse();
            Raise(new ParkEvent(ParkEventKind.Opened, 0, upgrade: Upgrade.Parking));
        }

        void Rehouse()
        {
            var lot = stalls[state.parkingLevel - 1];
            foreach (var c in state.cars)
            {
                if (lot.ContainsKey(c.stall)) continue;
                foreach (var s in nearest[state.parkingLevel - 1]) if (!Taken(s.id)) { c.stall = s.id; break; }
            }
        }

        Visitor Newcomer(int node, int car)
        {
            var v = new Visitor
            {
                id = ++state.nextVisitor, look = (int)(Random() * 1000), car = car, from = node, to = node,
                hunger = Random() * .45f, thirst = Random() * .5f, relief = Random() * .4f, since = Tick, born = Tick, goal = Stroll,
                epoch = state.zones, wants = Program()
            };
            state.visitors.Add(v);
            return v;
        }

        // On foot between the car and the park: true while the visitor is still in the game.
        bool Cross(Visitor v)
        {
            float before = v.along;
            v.along = (Tick - v.since) * step;
            v.walked += v.along - before;
            var c = CarOf(v);
            var s = StallOf(c);
            if (v.along < (v.leaving ? s.home : s.walk).Line.Length) return true;
            if (!v.leaving) { v.along = v.Before = 0; v.phase = Phase.Walk; Decide(v); return true; }
            c.away--;
            c.until = Tick;
            Farewell(v);
            return false;
        }

        void Kerb(Visitor v)
        {
            int rank = waiting.IndexOf(v);
            float next = MathF.Max(Row(rank), v.along - step);
            if (v.along > next) { v.walked += v.along - next; v.along = next; }
            v.aside += Math.Clamp(File(rank) - v.aside, -step * .5f, step * .5f);
        }

        Stance Crossing(Visitor v)
        {
            if (v.phase == Phase.Kerb)
            {
                P3 on = kerb.At(v.along);
                return new Stance(new P3(on.x - v.aside, 0, on.z), new P3(0, 0, -1), "debout", v.along < v.Before - .001f);
            }
            var s = StallOf(CarOf(v));
            var l = v.leaving ? s.home : s.walk;
            float side = l.Side(v.along), park = v.leaving ? v.along : l.Line.Length - v.along;
            // On the crossing there is room again: people spread out, and join the avenue where they walk on it.
            if (park < 8) side += ((v.leaving ? v.aside + (v.Side - v.aside) * MathF.Min(1, v.along / 5) : v.Side) - side) * MathF.Min(1, (8 - park) / 4);
            return new Stance(l.At(v.along, side), l.Heading(v.along), "marche", true);
        }

        // Tests and review: the closest two bodies that must never touch, in metres between their outlines.
        // The closest any car drives past a parked one, over every pair of places of every level.
        internal float NarrowestPass(out string who)
        {
            float best = 9;
            who = "";
            for (int k = 0; k < stalls.Length; k++)
                foreach (var s in stalls[k].Values)
                {
                    float ins = s.arrive.Seconds, outs = s.back.Seconds + Kerbs + s.leave.Seconds;
                    foreach (bool entering in new[] { true, false })
                        for (float t = 0; t < (entering ? ins : outs); t += Beat * StepSeconds)
                        {
                            var pose = entering ? Drive(s.arrive, t, 1) : Leaving(s, t);
                            foreach (var other in stalls[k].Values)
                            {
                                if (other == s) continue;
                                P3 far = other.arrive.Line.At(float.MaxValue) - pose.At;
                                if (far.x * far.x + far.z * far.z > 14 || MathF.Abs(far.y) > 1.4f) continue;
                                float gap = Apart(pose, Drive(other.arrive, float.MaxValue, 1), CarLength, CarWidth);
                                if (gap < best) { best = gap; who = $"parking N{k + 1}, place {s.id} {(entering ? "à l'entrée" : "à la sortie")} devant la place {other.id}, x {pose.At.x:0.0}, z {pose.At.z:0.0}"; }
                            }
                        }
                }
            return best;
        }

        // The longest step anybody takes in one tick on foot in the car park, over every place of every level.
        internal float LongestStep(out string who)
        {
            float best = 0;
            who = "";
            for (int k = 0; k < stalls.Length; k++)
                foreach (var s in stalls[k].Values)
                    foreach (var trail in new[] { s.walk, s.home })
                    {
                        P3 last = trail.At(0, trail.Side(0));
                        for (float d = step; d < trail.Line.Length + step; d += step)
                        {
                            P3 at = trail.At(d, trail.Side(d));
                            float m = (at - last).Length;
                            if (m > best) { best = m; who = $"parking N{k + 1}, place {s.id}, {(trail == s.walk ? "aller" : "retour")} à {d:0.0} m sur {trail.Line.Length:0.0}, x {at.x:0.0}, z {at.z:0.0}"; }
                            last = at;
                        }
                    }
            return best;
        }

        public float Clearance(float time, out string who)
        {
            float best = 9;
            string found = "";
            void Keep(float gap, string what) { if (gap < best) { best = gap; found = what; } }
            var cars = new List<(Pose pose, bool moving, int id)>();
            foreach (var c in state.cars) cars.Add((Where(c, time), c.phase != CarPhase.Parked, c.id));
            for (int i = 0; i < cars.Count; i++)
                for (int j = i + 1; j < cars.Count; j++)
                    if ((cars[i].moving || cars[j].moving) && MathF.Abs(cars[i].pose.At.y - cars[j].pose.At.y) < 1.4f)
                        Keep(Apart(cars[i].pose, cars[j].pose, CarLength, CarWidth), $"voitures {cars[i].id} et {cars[j].id}");
            bool bus = Shuttle(time, out var line);
            foreach (var c in cars) if (bus && c.moving) Keep(Apart(line, c.pose, 6.2f, 2f), $"navette et voiture {c.id} (x {c.pose.At.x - Site.parking.x:0.0}, z {c.pose.At.z - Site.parking.z:0.0})");
            foreach (var v in state.visitors)
            {
                if (v.phase != Phase.Lot && v.phase != Phase.Kerb) continue;
                P3 at = Where(v).At;
                foreach (var c in cars) if (MathF.Abs(c.pose.At.y - at.y) < 1.4f) Keep(Outside(at, c.pose, CarLength, CarWidth) - .17f, $"visiteur {v.id} et voiture {c.id} ({(c.moving ? "en marche" : "garée")}, x {at.x - Site.parking.x:0.0}, z {at.z - Site.parking.z:0.0})");
                if (bus) Keep(Outside(at, line, 6.2f, 2f) - .17f, $"visiteur {v.id} et navette");
            }
            who = found;
            return best;
        }

        static float Outside(P3 p, Pose q, float length, float width)
        {
            P3 h = q.Nose.Flat(), d = p - q.At;
            float a = MathF.Abs(d.x * h.x + d.z * h.z) - length * .5f, b = MathF.Abs(d.x * h.z - d.z * h.x) - width * .5f;
            return a > 0 && b > 0 ? MathF.Sqrt(a * a + b * b) : MathF.Max(a, b);
        }

        // Two turned rectangles: the widest gap over their four sides.
        static float Apart(Pose p, Pose q, float length, float width)
        {
            P3 u = p.Nose.Flat(), v = q.Nose.Flat(), d = q.At - p.At;
            float cos = MathF.Abs(u.x * v.x + u.z * v.z), sin = MathF.Abs(u.x * v.z - u.z * v.x);
            float a = length * .5f, b = width * .5f, c = CarLength * .5f, e = CarWidth * .5f;
            float one = MathF.Max(MathF.Abs(d.x * u.x + d.z * u.z) - a - c * cos - e * sin, MathF.Abs(d.x * u.z - d.z * u.x) - b - c * sin - e * cos);
            float two = MathF.Max(MathF.Abs(d.x * v.x + d.z * v.z) - c - a * cos - b * sin, MathF.Abs(d.x * v.z - d.z * v.x) - e - a * sin - b * cos);
            return MathF.Max(one, two);
        }
    }
}
