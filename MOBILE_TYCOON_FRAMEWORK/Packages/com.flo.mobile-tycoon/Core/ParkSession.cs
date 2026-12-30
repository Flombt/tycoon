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

        sealed class Rides
        {
            public Line[] Access, Ride, Leave;
            public int[] Lane, Near, LeaveDelay;
            public int Lanes;
            public float Walk;
        }

        public ParkSpec Site { get; }
        public ParkState State => state;
        public Network Paths => network;
        public IReadOnlyList<Visitor> Visitors => state.visitors;
        public long Tick => state.tick;
        public long Coins => state.coins;
        public int Gate => gate;
        public bool IsCyclicRide(int i) => Site.facilities[i].batch && Site.facilities[i].role == "activity";
        int BoardingTicks(int i, int speed) => IsCyclicRide(i) ? 2 * Hz : Ticks(Board(i, speed));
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
            Pave();
            Restore();
            Survey();
            if (saved == null) Warm();
        }

        // Simulate real trips before resetting the till. The player, the first-minute
        // comparisons and the seven economy profiles must open on the same step.
        internal static ParkSession OpenForVisitors(ParkSpec s)
        {
            float cadence = s.arrival.carSeconds;
            int warm = s.warmSeconds;
            try
            {
                int stalls=s.parking.levels[0].stalls;
                // Longer paths and compulsory changing rooms delay the first ride.
                // Keep one group on the approach while earlier visitors reach it.
                var ride=Array.Find(s.facilities,f=>f.role=="activity" && f.openLevel>0);
                bool far=ride!=null && ride.z>28 && Array.Exists(s.facilities,f=>f.openLevel>0 && f.role=="change");
                float spacing=far ? 115 : stalls>=5 || s.theme?.Contains("ferme") == true ? 58 : 78;
                // Small car parks can fill up before the first ride starts, and then
                // no car moves. Keep the first spacing that shows both at once.
                foreach (float gap in new[]{spacing,90,108,115,125,140})
                {
                    s.arrival.carSeconds=Math.Max(cadence,gap);
                    s.warmSeconds=warm;
                    if (Prime(s)) break;
                }
                var result=new ParkSession(s);
                // The next group follows the normal play cadence after opening.
                result.State.nextCarAt=Math.Min(result.State.nextCarAt, result.Tick+(long)(cadence*Hz));
                return result;
            }
            finally
            {
                s.arrival.carSeconds=cadence;
                s.warmSeconds=warm;
            }
        }

        // True when a ride and a moving car share the opening view.
        static bool Prime(ParkSpec s)
        {
            int original = s.warmSeconds;
            if (original > 180) return false;
            int start=Math.Min(original,25);
            ParkSession sample;
            try { s.warmSeconds=start; sample=new ParkSession(s); }
            finally { s.warmSeconds=original; }
            // Estimate the opening window once, never during a frame.
            const int wait=60;
            int horizon=original-start+108;
            int gate=Array.FindIndex(s.facilities,f=>f.role=="entrance");
            if (gate<0) return false;
            var scores=new int[horizon+1];
            var ready=new bool[horizon+1];
            var tickets=new int[horizon+wait+1];
            for (int step=0; step<tickets.Length; step++)
            {
                if (step!=0)
                    for (int i=0;i<Hz;i++) sample.Step();
                tickets[step]=sample.State.facilities[gate].served;
                if (step>horizon) continue;
                int active=0, queue=0, movement=0, service=0;
                foreach (var visitor in sample.Visitors)
                {
                    if (visitor.phase==Phase.Queue) queue++;
                    if (visitor.phase!=Phase.Ride || visitor.goal<0 || visitor.goal>=s.facilities.Length) continue;
                    if (s.facilities[visitor.goal].role=="activity") active++;
                    else if (s.facilities[visitor.goal].role!="entrance") service++;
                }
                foreach (var car in sample.State.cars)
                    if (car.phase!=CarPhase.Parked && Math.Abs(sample.Where(car,sample.Tick*ParkSession.StepSeconds).At.x)<14) movement++;
                int score=(active>0 ? 245 : 0) + Math.Min(3,active)*9 + Math.Min(2,queue)*4
                    + Math.Min(14,sample.Visitors.Count) + (service>0?24:0) + (movement>0?160:0) + Math.Min(5,sample.State.cars.Count)*10;
                ready[step]=active>0 && movement>0;
                scores[step]=score;
            }
            int best=-1; bool alive=false;
            for(int step=0;step<=horizon;step++)
            {
                int next=tickets[step+wait]-tickets[step];
                if (next<1) continue;
                int score=scores[step]+Math.Min(4,next)*6 + (step+2<=horizon?scores[step+2]/2:0);
                bool both=step+2<=horizon && ready[step] && ready[step+1] && ready[step+2];
                if (both) score+=900;
                if (score>best) { best=score; alive=both; s.warmSeconds=start+step; }
            }
            return alive;
        }

        bool warming;
        void Warm()
        {
            // These ticks position the first visitors. They are not elapsed play time.
            int remaining = BoostTicksLeft;
            state.boostThrough = 0;
            warming = true;
            try { for (int i = Site.warmSeconds * Hz; i > 0; i--) Step(); }
            finally
            {
                warming = false;
                state.boostThrough = remaining == 0 ? 0 : Tick + remaining;
            }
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
            // Places from the closest to the farthest on foot.
            var near = set.Near = new int[spec.slots];
            for (int i = 0; i < near.Length; i++) near[i] = i;
            Array.Sort(near, (a, b) => set.Access[a].Length != set.Access[b].Length ? set.Access[a].Length.CompareTo(set.Access[b].Length) : a.CompareTo(b));
            if (IsCyclicRide(facility))
            {
                // Two rows can converge onto one aisle at the same time. Space
                // their arrivals without slowing walkers or changing the sale.
                // A fixed delay per slot survives a reload in the doorway.
                var exit = (int[])near.Clone();
                Array.Sort(exit, (a, b) =>
                {
                    int byLength = set.Leave[a].Length.CompareTo(set.Leave[b].Length);
                    return byLength != 0 ? byLength : a.CompareTo(b);
                });
                set.LeaveDelay = new int[exit.Length];
                // Allow a full body width plus one tick for corners and rounding.
                int gap = (int)MathF.Ceiling(2 * Person / step) + 1, next = 0;
                foreach (int slot in exit)
                {
                    int arrival = (int)MathF.Ceiling(set.Leave[slot].Length / step);
                    set.LeaveDelay[slot] = Math.Max(0, next - arrival);
                    next = Math.Max(next, arrival) + gap;
                }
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
        void Raise(ParkEvent e) { if (!warming) Changed?.Invoke(e); }

        public void Step()
        {
            state.tick++;
            if (state.tick % BucketTicks == 0)
            {
                int bucket = (int)(state.tick / BucketTicks % Buckets);
                state.income[bucket] = 0;
                foreach (var f in state.facilities) f.sales[bucket] = 0;
            }
            ServiceCoach();
            Arrivals();
            for (int i = 0; i < state.facilities.Length; i++) Works(i);
            Enlarge();
            var all = state.visitors;
            for (int i = 0; i < all.Count;)
            {
                if (Advance(all[i])) i++;
                else all.RemoveAt(i);
            }
            if (warming) return;
            if (state.tick % Hz == 0) Goals();
            if (state.tick % (120 * Hz) == 0) Wallet.SampleIncome((long)IncomePerMinute,MinuteFloor);
        }

        void Works(int i)
        {
            var f = state.facilities[i];
            if (f.finishAt != 0 && Tick >= f.finishAt)
            {
                f.draining = true;
                // A free seat doesn't imply a clear exit. Keep the old paths until the last guest has left.
                if (active[i] == 0 && !OnExit(i))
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
            StartCycle(i);
        }

        void StartCycle(int i)
        {
            var f = state.facilities[i];
            if (active[i] == 0 || f.runUntil != 0 || f.boardAt == 0) return;
            // A full ride leaves as soon as the last guest sits. A partial ride leaves after a quiet interval.
            // Work stops new admissions but does not shorten a ride's boarding countdown.
            if (active[i] < Slots(i) && (IsCyclicRide(i) || !f.draining) && Tick - f.boardAt < BoardingTicks(i, f.speed)) return;
            foreach (var v in state.visitors) if (v.goal == i && v.phase == Phase.Access) return;
            f.runUntil = Tick + Ticks(Seconds(i, f.level, f.speed));
            foreach (var v in state.visitors)
                if (v.goal == i && v.phase == Phase.Seated) { v.phase = Phase.Ride; v.since = Tick; v.until = f.runUntil; }
            Raise(new ParkEvent(ParkEventKind.Started, i));
        }

        bool OnExit(int i)
        {
            foreach (var v in state.visitors)
                if (v.goal == i && v.phase == Phase.Leave) return true;
            return false;
        }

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
            offered = null;
            var fresh = NewState(Site);
            int pending = UnservedGroup;
            state.wallet.NewSeason();
            state.wallet.queue = 0;
            state.coachArrival = state.coachEnd = state.nextPassenger = 0;
            state.delivered = state.returned = 0;
            state.season++;
            state.coins = fresh.coins;
            state.facilities = fresh.facilities;
            state.zones = state.parkingLevel = 1;
            state.parkingAt = state.shuttleAt = 0;
            state.visitors.Clear();
            state.cars.Clear();
            state.nextCarAt = Tick + Hz;
            Array.Clear(state.income, 0, Buckets);
            Restore();
            Survey();
            int served = state.served, goal = state.goal;
            long earned = state.earned;
            Warm();
            state.wallet.queue = pending;
            state.served = served;
            state.goal = goal;
            state.earned = earned;
            Raise(new ParkEvent(ParkEventKind.Season, state.season));
            return true;
        }

        public void MarkTime(long utc) => state.lastUtc = Math.Max(state.lastUtc, utc);

        (long Credit, long Seconds) ForecastAbsence(long utc)
        {
            if (state.lastUtc <= 0 || utc <= state.lastUtc || Tick < 60 * Hz) return default;
            long seconds = Math.Min(Site.offlineLimitSeconds, utc - state.lastUtc);
            long credit = (long)(IncomePerMinute / 60.0 * seconds * Site.offlineRate);
            return (credit, seconds);
        }

        // A fraction of unboosted observed income, bounded in time, credited once.
        public long CreditAbsence(long utc)
        {
            var (credit, seconds) = ForecastAbsence(utc);
            if (seconds > 0)
            {
                state.coins = checked(state.coins + credit);
                state.wallet.RememberReturn(credit,seconds);
            }
            MarkTime(utc);
            return credit;
        }

        void Restore()
        {
            void Need(bool ok, string what) { if (!ok) throw new FormatException("Sauvegarde incompatible · " + what); }
            if (state.schema == 1 && state.visitors != null && state.cars != null && state.facilities != null)
            {
                // Before the great car park: everything built is kept, the people of the day come back later.
                state.schema = 2;
                state.visitors.Clear();
                state.cars.Clear();
                state.parkingLevel = Math.Clamp(state.parkingLevel, 1, Site.parking.levels.Length);
                foreach (var f in state.facilities) if (f != null) { f.boardAt = f.runUntil = 0; f.draining = false; }
            }
            if (state.schema == 2)
            {
                state.schema = ParkState.CurrentSchema;
                state.wallet = new Tycoon.Commerce.GuestWallet();
            }
            Need(state.wallet != null, "portefeuille");
            state.wallet.Validate();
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
            waiting.Clear();
            for (int i = 0; i < state.facilities.Length; i++)
            {
                var f = state.facilities[i];
                var spec = Site.facilities[i];
                Need(f != null && f.id == spec.id && f.level >= 0 && f.level <= spec.levels.Length, "bâtiment " + spec.id);
                Need(f.speed >= 1 && f.speed <= spec.speedCosts.Length + 1 && f.fare >= 1 && f.fare <= spec.fareCosts.Length + 1, "améliorations " + spec.id);
                Need(f.finishAt == 0 || f.level < spec.levels.Length, "travaux " + spec.id);
                if (f.level > 0 && (f.lanes == null || f.lanes.Length != Set(i, f.level).Lanes)) f.lanes = new long[Set(i, f.level).Lanes];
                if (IsCyclicRide(i) && f.runUntil == 0) f.boardAt = 0;
            }
            int passengers = 0;
            var away = new Dictionary<int, int>();
            foreach (var c in state.cars)
            {
                Need(c != null && stalls[state.parkingLevel - 1].ContainsKey(c.stall) && !away.ContainsKey(c.id), "voiture");
                away[c.id] = 0;
            }
            foreach (var v in state.visitors)
            {
                Need(v != null && (uint)v.from < network.Count && (uint)v.to < network.Count && v.goal >= Welcome && v.goal < lines.Length && v.next >= -1 && v.next < lines.Length, "visiteur");
                Need(v.epoch >= 1 && v.epoch <= Site.zones.Length && network.Path(v.from, v.to, v.epoch) != null, "trajet");
                Need(!float.IsNaN(v.along) && v.along >= 0, "position");
                Need(v.car >= Excursion, "transport");
                if (v.car == Excursion) { passengers++; Need(v.phase != Phase.Shuttle, "quai de retour"); }
                if (v.car >= 0) { Need(away.ContainsKey(v.car), "voiture du visiteur"); away[v.car]++; }
                Need(v.phase != Phase.Kerb && v.phase != Phase.Lot || v.car >= 0, "piéton du parking");
                if (v.phase == Phase.Kerb) waiting.Add(v);
                if (v.next >= 0) { Need(state.facilities[v.next].level > 0, "place promise"); reserved[v.next]++; }
                if (v.goal < 0) continue;
                if (v.phase == Phase.Walk) reserved[v.goal]++;
                else if (v.phase == Phase.Queue) { reserved[v.goal]++; lines[v.goal].Add(v); }
                else if (v.phase == Phase.Leave)
                {
                    Need(v.level >= 1 && v.level <= state.facilities[v.goal].level && v.slot >= 0 &&
                        v.slot < Site.facilities[v.goal].levels[v.level - 1].slots, "sortie de la place");
                }
                else if (v.phase == Phase.Access || v.phase == Phase.Seated || v.phase == Phase.Ride)
                {
                    Need(v.level == state.facilities[v.goal].level && v.slot >= 0 && v.slot < Site.facilities[v.goal].levels[v.level - 1].slots &&
                        (occupied[v.goal] & 1u << v.slot) == 0, "place réservée");
                    occupied[v.goal] |= 1u << v.slot;
                    active[v.goal]++;
                    var f = state.facilities[v.goal];
                    if (v.phase == Phase.Seated && IsCyclicRide(v.goal) && f.runUntil == 0)
                        f.boardAt = Math.Max(f.boardAt, v.since);
                }
            }
            Need(state.coachArrival >= 0 && state.coachEnd >= 0 && state.nextPassenger >= 0 &&
                state.returned >= 0 && state.returned <= state.delivered && state.delivered <= Tycoon.Commerce.GuestWallet.CoachSize &&
                state.returned + passengers == state.delivered, "suivi du car");
            if (state.coachArrival > 0)
                Need(HasEvent && state.wallet.queue + state.delivered == Tycoon.Commerce.GuestWallet.CoachSize &&
                    (state.coachEnd == 0 || (passengers == 0 && state.wallet.queue == 0 && state.coachEnd > Tick)), "excursion");
            else Need(state.coachEnd == 0 && passengers == 0 &&
                (state.wallet.queue == 0 || HasEvent), "réservation du car");
            // The car waits for the people who really left it, whatever the file says.
            foreach (var c in state.cars) c.away = away[c.id];
            foreach (var l in lines) l.Sort((a, b) => a.ticket.CompareTo(b.ticket));
            waiting.Sort((a, b) => a.ticket.CompareTo(b.ticket));
        }
    }
}
