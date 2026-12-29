using System;
using System.Collections.Generic;

namespace MobileTycoon.Park
{
    // The whole game state advances here at 30 Hz, on screen or not. Rules learnt
    // from the first two games: a walk is never blocked by another walker (so no
    // crowd can freeze), a reserved place always belongs to a living visitor, a
    // building changes level only once its last user has left.
    public sealed partial class ParkSession
    {
        public const int Hz = 30, Buckets = 12, BucketTicks = 10 * Hz;
        public const float StepSeconds = 1f / Hz, Pitch = .72f;
        public const int Depart = -1, Stroll = -2, Welcome = -3;

        readonly ParkState state;
        readonly Network network;
        readonly Line[] queues;                 // from the counter back to the path
        readonly Dictionary<int, Rides> rides = new Dictionary<int, Rides>();
        readonly List<Visitor>[] lines;
        readonly int[] reserved, active;
        readonly uint[] occupied;
        readonly float step;
        readonly int gate;

        sealed class Rides { public Line[] Access, Ride, Leave; public int[] Lane; public int Lanes; public float Walk; }

        public ParkSpec Site { get; }
        public ParkState State => state;
        public Network Paths => network;
        public IReadOnlyList<Visitor> Visitors => state.visitors;
        public long Tick => state.tick;
        public long Coins => state.coins;
        public int Gate => gate;
        public event Action<ParkEvent> Changed;

        public ParkSession(ParkSpec site, ParkState saved = null)
        {
            site.Validate();
            Site = site;
            network = new Network(site);
            step = site.walkSpeed / Hz;
            int n = site.facilities.Length;
            state = saved ?? NewState(site);
            queues = new Line[n];
            lines = new List<Visitor>[n];
            reserved = new int[n];
            active = new int[n];
            occupied = new uint[n];
            for (int i = 0; i < n; i++)
            {
                var f = site.facilities[i];
                var points = new List<P3>();
                for (int k = 0; k < f.queue.Length; k += 2) points.Add(new P3(f.queue[k], 0, f.queue[k + 1]));
                points.Add(network[f.door]);
                queues[i] = new Line(points);
                lines[i] = new List<Visitor>();
                if (f.role == "entrance") gate = i;
            }
            // What counts as far depends on the size of the park: a large one must not leave its last land empty.
            foreach (var f in site.facilities)
            {
                var way = network.Path(site.facilities[gate].leave, f.door, site.zones.Length);
                if (way != null) reach = MathF.Max(reach, way.Length * .5f);
            }
            Restore();
            Survey();
            if (saved == null) Warm();
        }

        void Warm()
        {
            for (int i = Site.warmSeconds * Hz; i > 0; i--) Step();
            state.coins = Site.startingCoins;
            state.earned = 0;
            state.served = state.goal = state.full = state.lost = 0;
            Array.Clear(state.income, 0, Buckets);
            foreach (var f in state.facilities) { f.served = 0; Array.Clear(f.sales, 0, Buckets); }
        }

        // Everything built and improved, to look at the end of the game. Never meant to be saved.
        public bool Showcase { get; private set; }

        public static ParkSession Complete(ParkSpec site)
        {
            var s = NewState(site);
            s.zones = site.zones.Length;
            s.parkingLevel = site.parking.levels.Length;
            s.goal = site.goals?.Length ?? 0;
            s.hintSeen = true;
            for (int i = 0; i < site.facilities.Length; i++)
            {
                s.facilities[i].level = site.facilities[i].levels.Length;
                s.facilities[i].speed = site.facilities[i].speedCosts.Length + 1;
                s.facilities[i].fare = site.facilities[i].fareCosts.Length + 1;
            }
            var full = new ParkSession(site, s) { Unlimited = true, Showcase = true };
            for (int i = 240 * Hz; i > 0; i--) full.Step();      // opens with its crowd already there
            return full;
        }

        static ParkState NewState(ParkSpec site)
        {
            var s = new ParkState { site = site.id, coins = site.startingCoins, nextCarAt = Hz / 2 };
            s.facilities = Array.ConvertAll(site.facilities, f => new FacilityState { id = f.id, level = f.openLevel });
            return s;
        }

        Rides Set(int facility, int level)
        {
            int key = facility * 16 + level;
            if (rides.TryGetValue(key, out var set)) return set;
            var f = Site.facilities[facility];
            var spec = f.levels[level - 1];
            P3 head = queues[facility].At(0), end = network[f.leave], origin = f.Origin;
            set = new Rides { Access = new Line[spec.slots], Ride = new Line[spec.slots], Leave = new Line[spec.slots], Lane = new int[spec.slots] };
            for (int i = 0; i < spec.slots; i++)
            {
                var p = spec.places != null && spec.places.Length > 0 ? spec.places[i] : null;
                if (p == null || p.ride == null || p.ride.Length < 3)
                {
                    // Before its model exists, a building is simulated with an even row of places.
                    var at = new P3(((i % 6 + .5f) / Math.Min(6, spec.slots) - .5f) * f.width * .7f, 0, -f.depth * .5f + 1 + i / 6 * 1.2f);
                    p = new PlaceSpec { lane = i, ride = new[] { at.x, at.y, at.z } };
                }
                set.Lane[i] = p.lane;
                set.Lanes = Math.Max(set.Lanes, p.lane + 1);
                set.Ride[i] = Line.Of(p.ride, origin);
                set.Access[i] = Line.Of(p.access, origin, head, set.Ride[i].At(0));
                set.Leave[i] = Line.Of(p.leave, origin, set.Ride[i].At(float.MaxValue), end);
                set.Walk += set.Access[i].Length / spec.slots;
            }
            return rides[key] = set;
        }

        public float Random()
        {
            uint x = state.seed;
            x ^= x << 13; x ^= x >> 17; x ^= x << 5;
            state.seed = x;
            return (x & 0xffffff) / (float)0x1000000;
        }

        static int Ticks(float seconds) => Math.Max(1, (int)MathF.Round(seconds * Hz));
        void Raise(ParkEvent e) => Changed?.Invoke(e);

        public void Step()
        {
            state.tick++;
            if (state.tick % BucketTicks == 0)
            {
                int bucket = (int)(state.tick / BucketTicks % Buckets);
                state.income[bucket] = 0;
                foreach (var f in state.facilities) f.sales[bucket] = 0;
            }
            Arrivals();
            for (int i = 0; i < state.facilities.Length; i++) Works(i);
            if (state.parkingAt != 0 && Tick >= state.parkingAt)
            {
                state.parkingAt = 0;
                state.parkingLevel++;
                Raise(new ParkEvent(ParkEventKind.Opened, 0, upgrade: Upgrade.Parking));
            }
            var all = state.visitors;
            for (int i = 0; i < all.Count;)
            {
                if (Advance(all[i])) i++;
                else all.RemoveAt(i);
            }
            if (state.tick % Hz == 0) Goals();
        }

        void Works(int i)
        {
            var f = state.facilities[i];
            if (f.finishAt != 0 && Tick >= f.finishAt)
            {
                f.draining = true;
                if (active[i] == 0)
                {
                    f.level++;
                    f.finishAt = 0;
                    f.draining = false;
                    f.boardAt = f.runUntil = 0;
                    f.lanes = new long[Set(i, f.level).Lanes];
                    Raise(new ParkEvent(ParkEventKind.Opened, i));
                }
            }
            if (f.level == 0 || !Site.facilities[i].batch || f.boardAt == 0 || f.runUntil > Tick) return;
            if (f.runUntil != 0) { if (active[i] == 0) f.runUntil = f.boardAt = 0; return; }
            // A group leaves when the seats are full or when the first guest has waited long enough.
            if (active[i] < Slots(i) && !f.draining && Tick - f.boardAt < Ticks(Board(i, f.speed))) return;
            foreach (var v in state.visitors) if (v.goal == i && v.phase == Phase.Access) return;
            f.runUntil = Tick + Ticks(Seconds(i, f.level, f.speed));
            foreach (var v in state.visitors)
                if (v.goal == i && v.phase == Phase.Seated) { v.phase = Phase.Ride; v.since = Tick; v.until = f.runUntil; }
            Raise(new ParkEvent(ParkEventKind.Started, i));
        }

        // ---------------------------------------------------------------- cars and shuttle
        ParkingLevel Lot => Site.parking.levels[state.parkingLevel - 1];
        float StallX(int stall) => Site.parking.stalls[2 * stall];
        public float Demand
        {
            get
            {
                float appeal = 0;
                for (int i = 0; i < state.facilities.Length; i++)
                    if (state.facilities[i].level > 0) appeal += Site.facilities[i].appeal * (1 + .15f * (state.facilities[i].level - 1));
                return (1 + Site.arrival.appealGain * appeal) * (.65f + .5f * state.rating);
            }
        }

        void Arrivals()
        {
            var p = Site.parking;
            if (Tick >= state.nextCarAt)
            {
                int stall = FreeStall();
                if (stall >= 0 && state.visitors.Count < Site.maxVisitors && Clear(StallX(stall), true))
                {
                    int group = Site.arrival.groupMin + (int)(Random() * (Site.arrival.groupMax - Site.arrival.groupMin + 1));
                    state.cars.Add(new Car
                    {
                        id = ++state.nextCar, stall = stall, look = (int)(Random() * 6), group = group, toDrop = group, since = Tick,
                        until = Tick + Ticks((p.roadHalf - StallX(stall)) / p.carSpeed + 1.6f)
                    });
                    state.nextCarAt = Tick + Math.Max(Ticks(2.2f), Ticks(Site.arrival.carSeconds / Demand * (.75f + .5f * Random())));
                }
                else
                {
                    if (stall < 0) state.full++;
                    state.nextCarAt = Tick + Ticks(2);
                }
            }
            for (int i = 0; i < state.cars.Count; i++)
            {
                var c = state.cars[i];
                if (c.phase == CarPhase.Arriving && Tick >= c.until) { c.phase = CarPhase.Parked; c.since = Tick; c.nextDrop = Tick + Ticks(.5f); }     // the door opens first
                else if (c.phase == CarPhase.Parked && c.toDrop > 0)
                {
                    if (Tick < c.nextDrop || state.visitors.Count >= Site.maxVisitors + 12) continue;
                    c.nextDrop = Tick + Ticks(.9f);
                    c.toDrop--;
                    c.away++;
                    Spawn(network.Stall(c.stall), c.id);
                    c.until = Tick;
                }
                else if (c.phase == CarPhase.Parked && c.away == 0 && Tick > c.until + Ticks(1.2f))
                {
                    if (Clear(StallX(c.stall), false))
                    {
                        c.phase = CarPhase.Leaving;
                        c.since = Tick;
                        c.until = Tick + Ticks(1.8f + (StallX(c.stall) + p.roadHalf) / p.carSpeed);
                    }
                    else if (Tick - c.until > Ticks(12)) state.nextCarAt = Math.Max(state.nextCarAt, Tick + Ticks(1.5f));
                }
                else if (c.phase == CarPhase.Leaving && Tick >= c.until) state.cars.RemoveAt(i--);
            }
            var lot = Lot;
            if (lot.shuttleSeats <= 0) return;
            int phase = (int)(Tick % Ticks(lot.shuttleSeconds));
            if (phase >= Ticks(8)) return;
            if (phase % Ticks(.6f) == 0 && phase / Ticks(.6f) < lot.shuttleSeats && phase / Ticks(.6f) < 12 &&
                state.visitors.Count < Site.maxVisitors) Spawn(p.shuttleNode, -1);
            if (phase % Ticks(.4f) == 0)
                foreach (var v in state.visitors)
                    if (v.phase == Phase.Shuttle && v.until == 0) { v.until = Tick; break; }
        }

        int FreeStall()
        {
            int open = Lot.stalls;
            for (int s = 0; s < open; s++)
            {
                bool free = true;
                foreach (var c in state.cars) if (c.stall == s) { free = false; break; }
                if (free) return s;
            }
            return -1;
        }

        // The road has one direction. A car backs out only if nobody drives past meanwhile.
        bool Clear(float x, bool arriving)
        {
            var p = Site.parking;
            float half = p.roadHalf, speed = p.carSpeed, now = Tick * StepSeconds;
            float from = arriving ? now + (half - x) / speed - .4f : now - .3f;
            float to = from + 2.6f;
            foreach (var c in state.cars)
            {
                if (c.phase == CarPhase.Parked) continue;
                float cx = StallX(c.stall), since = c.since * StepSeconds, a, b;
                if (c.phase == CarPhase.Arriving)
                {
                    if (arriving || cx > x + 3.2f) continue;
                    a = since + (half - x) / speed;
                    b = MathF.Abs(cx - x) < 3.2f ? c.until * StepSeconds : a;
                }
                else
                {
                    if (arriving)
                    {
                        // The newcomer must not reach a stall while its car is backing out.
                        a = now + (half - cx) / speed;
                        if (cx > x - 3.2f && a > since - 1 && a < since + 2.4f) return false;
                        continue;
                    }
                    if (cx < x - 3.2f) continue;
                    a = since + (MathF.Abs(cx - x) < 3.2f ? 0 : 1.8f + (cx - x) / speed);
                    b = MathF.Abs(cx - x) < 3.2f ? since + 2 : a;
                }
                if (a - .9f < to && b + .9f > from) return false;
            }
            return true;
        }

        void Spawn(int node, int car)
        {
            var v = new Visitor
            {
                id = ++state.nextVisitor, look = (int)(Random() * 1000), car = car, from = node, to = node,
                hunger = Random() * .45f, thirst = Random() * .5f, relief = Random() * .4f, since = Tick, goal = Stroll,
                epoch = state.zones, wants = 3 + (int)(Random() * 3)
            };
            state.visitors.Add(v);
            Decide(v);
        }

        // ---------------------------------------------------------------- goals, seasons, absence
        void Goals()
        {
            if (Site.goals == null || state.goal >= Site.goals.Length) return;
            var g = Site.goals[state.goal];
            if (GoalProgress(g) < g.count) return;
            state.goal++;
            state.coins += g.reward;
            Raise(new ParkEvent(ParkEventKind.Goal, state.goal - 1, g.reward));
        }

        public int GoalProgress(GoalSpec g)
        {
            switch (g.kind)
            {
                case "served": return state.served;
                case "zone": return state.zones;
                case "parking": return state.parkingLevel;
                case "stars": return (int)(state.rating * 50);
                case "open": return OpenCount;
                case "level":
                    int i = Array.FindIndex(Site.facilities, f => f.id == g.target);
                    return i < 0 ? g.count : state.facilities[i].level;
                default: return g.count;
            }
        }

        public bool CanStartSeason
        {
            get
            {
                if (state.zones < Site.zones.Length) return false;
                foreach (var f in state.facilities) if (f.level < 3) return false;
                return true;
            }
        }

        public bool StartSeason()
        {
            if (Showcase || !CanStartSeason) return false;
            var fresh = NewState(Site);
            state.season++;
            state.coins = fresh.coins;
            state.facilities = fresh.facilities;
            state.zones = state.parkingLevel = 1;
            state.parkingAt = 0;
            state.visitors.Clear();
            state.cars.Clear();
            state.nextCarAt = Tick + Hz;
            Array.Clear(state.income, 0, Buckets);
            Restore();
            Survey();
            int served = state.served, goal = state.goal;
            long earned = state.earned;
            Warm();
            state.served = served;
            state.goal = goal;
            state.earned = earned;
            Raise(new ParkEvent(ParkEventKind.Season, state.season));
            return true;
        }

        public void MarkTime(long utc) => state.lastUtc = Math.Max(state.lastUtc, utc);

        // Half of the income really observed, bounded in time, credited once.
        public long CreditAbsence(long utc)
        {
            long credit = 0;
            if (state.lastUtc > 0 && utc > state.lastUtc && Tick >= 60 * Hz)
            {
                long seconds = Math.Min(Site.offlineLimitSeconds, utc - state.lastUtc);
                credit = (long)(IncomePerMinute / 60.0 * seconds * Site.offlineRate);
                state.coins = checked(state.coins + credit);
            }
            MarkTime(utc);
            return credit;
        }

        void Restore()
        {
            void Need(bool ok, string what) { if (!ok) throw new FormatException("Sauvegarde incompatible · " + what); }
            Need(state.schema == ParkState.CurrentSchema && state.site == Site.id, "jeu ou version");
            Need(state.tick >= 0 && state.coins >= 0 && state.served >= 0 && state.seed != 0, "compteurs");
            Need(state.zones >= 1 && state.zones <= Site.zones.Length && state.parkingLevel >= 1 &&
                state.parkingLevel <= Site.parking.levels.Length, "domaine");
            Need(state.income != null && state.income.Length == Buckets && state.visitors != null && state.cars != null &&
                state.facilities != null && state.facilities.Length == Site.facilities.Length, "contenu");
            Array.Clear(reserved, 0, reserved.Length);
            Array.Clear(active, 0, active.Length);
            Array.Clear(occupied, 0, occupied.Length);
            foreach (var l in lines) l.Clear();
            for (int i = 0; i < state.facilities.Length; i++)
            {
                var f = state.facilities[i];
                var spec = Site.facilities[i];
                Need(f != null && f.id == spec.id && f.level >= 0 && f.level <= spec.levels.Length, "bâtiment " + spec.id);
                Need(f.speed >= 1 && f.speed <= spec.speedCosts.Length + 1 && f.fare >= 1 && f.fare <= spec.fareCosts.Length + 1, "améliorations " + spec.id);
                Need(f.finishAt == 0 || f.level < spec.levels.Length, "travaux " + spec.id);
                if (f.level > 0 && (f.lanes == null || f.lanes.Length != Set(i, f.level).Lanes)) f.lanes = new long[Set(i, f.level).Lanes];
            }
            var away = new Dictionary<int, int>();
            foreach (var c in state.cars)
            {
                Need(c != null && c.stall >= 0 && c.stall < Site.parking.stalls.Length / 2 && !away.ContainsKey(c.id), "voiture");
                away[c.id] = 0;
            }
            foreach (var v in state.visitors)
            {
                Need(v != null && (uint)v.from < network.Count && (uint)v.to < network.Count && v.goal >= Welcome && v.goal < lines.Length && v.next >= -1 && v.next < lines.Length, "visiteur");
                Need(v.epoch >= 1 && v.epoch <= Site.zones.Length && network.Path(v.from, v.to, v.epoch) != null, "trajet");
                Need(!float.IsNaN(v.along) && v.along >= 0, "position");
                if (v.car >= 0) { Need(away.ContainsKey(v.car), "voiture du visiteur"); away[v.car]++; }
                if (v.next >= 0) { Need(state.facilities[v.next].level > 0, "place promise"); reserved[v.next]++; }
                if (v.goal < 0) continue;
                if (v.phase == Phase.Walk) reserved[v.goal]++;
                else if (v.phase == Phase.Queue) { reserved[v.goal]++; lines[v.goal].Add(v); }
                else if (v.phase == Phase.Access || v.phase == Phase.Seated || v.phase == Phase.Ride)
                {
                    Need(v.level == state.facilities[v.goal].level && v.slot >= 0 && v.slot < Site.facilities[v.goal].levels[v.level - 1].slots &&
                        (occupied[v.goal] & 1u << v.slot) == 0, "place réservée");
                    occupied[v.goal] |= 1u << v.slot;
                    active[v.goal]++;
                }
            }
            // The car waits for the people who really left it, whatever the file says.
            foreach (var c in state.cars) c.away = away[c.id];
            foreach (var l in lines) l.Sort((a, b) => a.ticket.CompareTo(b.ticket));
        }
    }
}
