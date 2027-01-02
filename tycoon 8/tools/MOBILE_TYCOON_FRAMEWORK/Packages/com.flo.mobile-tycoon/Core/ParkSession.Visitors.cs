using System;

namespace MobileTycoon.Park
{
    public sealed partial class ParkSession
    {
        bool Advance(Visitor v)
        {
            v.Before = v.along;
            switch (v.phase)
            {
                case Phase.Walk:
                    v.along += step;
                    v.walked += step;
                    if (v.along >= Walking(v).Length) return Arrive(v);
                    break;
                case Phase.Queue:
                    if (Done(v) && !Seat(v)) { QuitQueue(v); break; }
                    var line = lines[v.goal];
                    int rank = line.IndexOf(v);
                    float target = rank * Pitch;
                    if (rank > 0) target = MathF.Max(target, line[rank - 1].along + Pitch * .92f);
                    if (v.along > target)
                    {
                        // Nobody dawdles in an empty line: far from the person ahead, the walk is brisk.
                        float next = MathF.Max(target, v.along - step * (v.along - target > 2.5f ? 1.55f : 1));
                        v.walked += v.along - next;
                        v.along = next;
                    }
                    if (rank == 0 && v.along <= .001f) Start(v);
                    break;
                case Phase.QueueExit:
                    v.along += step;
                    v.walked += step;
                    if (v.along >= queues[v.goal].Length)
                    {
                        v.from = Site.facilities[v.goal].door;
                        Leave(v);
                    }
                    break;
                case Phase.Access:
                    v.along += step;
                    v.walked += step;
                    if (v.along < Set(v.goal, v.level).Access[v.slot].Length) break;
                    v.along = 0;
                    v.since = Tick;
                    if (Site.facilities[v.goal].batch)
                    {
                        v.phase = Phase.Seated;
                        if (IsCyclicRide(v.goal))
                        {
                            state.facilities[v.goal].boardAt = Tick;
                            StartCycle(v.goal);
                        }
                        break;
                    }
                    v.phase = Phase.Ride;
                    v.until = Tick + Ticks(Seconds(v.goal, v.level, state.facilities[v.goal].speed));
                    break;
                case Phase.Ride:
                    if (Tick >= v.until) Finish(v);
                    break;
                case Phase.Leave:
                    var leaving = Set(v.goal, v.level);
                    if (v.along == 0 && leaving.LeaveDelay != null && Tick - v.until <= leaving.LeaveDelay[v.slot]) break;
                    v.along += step;
                    v.walked += step;
                    if (v.along < leaving.Leave[v.slot].Length) break;
                    v.from = Site.facilities[v.goal].leave;
                    v.slot = -1;
                    Decide(v);
                    break;
                case Phase.Pause:
                    // `along` is the distance stepped aside from the crossing, there and back.
                    v.along = MathF.Min(.9f, MathF.Min(v.along + step, (v.until - Tick) * step));
                    if (Tick >= v.until)
                    {
                        if (!v.leaving || v.goal != Stroll) Decide(v);
                        else if (Site.nodes[v.from].rejoinPlusOne > 0) Walk(v, Site.nodes[v.from].rejoinPlusOne - 1);
                        else Leave(v); // The optional stop was removed from the site after the save.
                    }
                    break;
                case Phase.Kerb: Kerb(v); break;
                case Phase.Lot: return Cross(v);
                case Phase.Shuttle:
                    if (v.until != 0) { Farewell(v); return false; }
                    float place = 0;
                    foreach (var o in state.visitors) { if (o == v) break; if (o.phase == Phase.Shuttle) place += .62f; }
                    v.along += Math.Clamp(place - v.along, -step, step);
                    break;
            }
            return true;
        }

        Line Walking(Visitor v) => network.Path(v.from, v.to, v.epoch);

        bool Arrive(Visitor v)
        {
            v.from = v.to;
            // Finish the current path: never teleport a guest back to the last node.
            if (!v.leaving && Done(v) && !Seat(v))
            {
                if (v.goal >= 0) reserved[v.goal]--;
                ReleaseNext(v);
                Leave(v);
                return true;
            }
            if (v.goal >= 0)
            {
                v.phase = Phase.Queue;
                v.along = v.Before = queues[v.goal].Length;
                v.since = Tick;
                v.ticket = ++state.ticket;
                lines[v.goal].Add(v);
                return true;
            }
            if (v.goal == Welcome)
            {
                // Seen from the reception: a place may have come free on the way.
                if (Admitted(v)) { v.refused = false; v.goal = gate; reserved[gate]++; return Arrive(v); }
                v.mood = .15f;
                Leave(v);
                return true;
            }
            if (v.goal == Stroll)
            {
                if (v.leaving && Site.nodes[v.from].rejoinPlusOne == 0)
                {
                    Leave(v);
                    return true;
                }
                v.phase = Phase.Pause;
                v.along = 0;
                v.until = Tick + Ticks(3 + 4 * Random());
                return true;
            }
            if (v.car >= 0)
            {
                v.phase = Phase.Kerb;
                v.since = Tick;
                v.along = v.Before = kerb.Length;
                v.aside = v.Side;
                v.ticket = ++state.ticket;
                waiting.Add(v);
                return true;
            }
            if (v.car == Excursion)
            {
                state.returned++;
                Farewell(v);
                return false;
            }
            v.phase = Phase.Shuttle;
            v.along = 0;
            v.until = 0;
            return true;
        }

        void Farewell(Visitor v)
        {
            if (!v.paid) state.lost++;
            state.rating += (Math.Clamp(v.mood, 0, 1) - state.rating) * .03f;
        }

        void Start(Visitor v)
        {
            int i = v.goal;
            var f = state.facilities[i];
            var spec = Site.facilities[i];
            if (f.draining || Tick < f.readyAt || spec.batch && f.runUntil != 0) return;
            if (spec.batch && f.boardAt != 0 && Tick - f.boardAt >= BoardingTicks(i, f.speed)) return;
            var set = Set(i, f.level);
            if (active[i] >= set.Lane.Length) return;
            bool cyclic = IsCyclicRide(i);
            // Do not admit someone who would still be walking through the ride at departure.
            // Keep them at the head of the queue for the next cycle instead.
            float earliest = float.PositiveInfinity, latest = float.NegativeInfinity;
            if (cyclic && active[i] > 0)
            {
                if (f.boardAt != 0) latest = f.boardAt - Tick;
                foreach (var other in state.visitors)
                {
                    if (other.goal != i || other.phase != Phase.Access) continue;
                    float remaining = (set.Access[other.slot].Length - other.along) / step;
                    earliest = MathF.Min(earliest, remaining);
                    latest = MathF.Max(latest, remaining);
                }
            }
            // A shared ride seats the far end first: everyone in line sits down within the same two seconds. Seating the nearest
            // first closes the boarding on them, and the ride leaves almost empty in front of a full line.
            int slot = -1, free = 0;
            for (int k = 0; k < set.Lane.Length; k++)
            {
                int s = cyclic ? set.Near[k] : k;
                if ((occupied[i] & 1u << s) != 0) continue;
                free++;
                if (Tick < f.lanes[set.Lane[s]] || slot >= 0 && free > lines[i].Count) continue;
                if (latest != float.NegativeInfinity)
                {
                    float reach = set.Access[s].Length / step;
                    // One tick of margin for the visitor update order.
                    if (reach > latest + 2 * Hz - 1 || reach < earliest - 2 * Hz + 1 && f.boardAt == 0) continue;
                }
                slot = s;
                if (!cyclic) break;
            }
            if (slot < 0) return;
            if (i == gate)
            {
                // The ticket is only sold with a place: the next stop is booked now, or the counter waits.
                int next = Choose(v);
                if (next < 0) return;
                v.next = next;
                reserved[next]++;
            }
            occupied[i] |= 1u << slot;
            active[i]++;
            reserved[i]--;
            lines[i].RemoveAt(0);
            f.lanes[set.Lane[slot]] = Tick + Ticks(Headway(i, f.level, f.speed));
            f.readyAt = Tick + Ticks(.5f);
            if (spec.batch && !IsCyclicRide(i) && f.boardAt == 0) f.boardAt = Tick;
            float waited = (Tick - v.since) * StepSeconds;
            if (waited > 25) v.mood -= MathF.Min(.2f, (waited - 25) * .004f);
            v.phase = Phase.Access;
            v.slot = slot;
            v.level = f.level;
            v.along = v.Before = 0;
            v.fare = Fare(i, f.level, f.fare);
        }

        void Finish(Visitor v)
        {
            int i = v.goal;
            var f = state.facilities[i];
            var spec = Site.facilities[i];
            // The phase changes before anyone hears about the sale: a reload cannot pay twice.
            v.phase = Phase.Leave;
            v.along = v.Before = 0;
            if (IsCyclicRide(i))
            {
                var set = Set(i, v.level);
                int delay = set.LeaveDelay[v.slot];
                // The next group cannot claim this lane until the current guest has moved off it.
                if (delay > 0) f.lanes[set.Lane[v.slot]] = Math.Max(f.lanes[set.Lane[v.slot]], Tick + delay + 1);
            }
            occupied[i] &= ~(1u << v.slot);
            active[i]--;
            v.done |= 1L << i;
            v.tries = 0;
            if (spec.wear) v.dressed = true;
            switch (spec.role)
            {
                case "entrance": v.paid = true; break;
                case "activity": v.wants--; v.mood += .025f + .006f * spec.appeal + .008f * v.level; break;
                // An organised group keeps its itinerary. Take the normal draw for
                // stable replays even when the coach prevents an extra ride.
                case "food": v.hunger = 0; v.thirst *= .3f; v.mood += .03f; if (Random() < .35f && v.car != Excursion) v.wants++; break;
                case "drink": v.thirst = 0; v.mood += .02f; break;
                case "toilet": v.relief = 0; v.mood += .02f; break;
                case "rest": v.mood += .04f; if (Random() < .5f && v.car != Excursion) v.wants++; break;
                default: v.mood += .02f; break;
            }
            v.mood = Math.Clamp(v.mood, 0, 1);
            long paid = Income(v.fare);
            int bucket = (int)(Tick / BucketTicks % Buckets);
            // Observed income stays at the plain fare: neither prices nor absences follow the bonus.
            state.income[bucket] += (int)Math.Min(int.MaxValue / 4, paid);
            if (BoostTicksLeft > 0) paid *= 2;
            state.coins = checked(state.coins + paid);
            state.earned += paid;
            f.sales[bucket]++;
            f.served++;
            state.served++;
            Raise(new ParkEvent(ParkEventKind.Sale, i, paid, v.id));
        }

        // A visit has an end: once its time is over, whoever has had a ride goes home after what they are doing.
        // The length follows the car park, so that a small one empties as fast as it fills.
        bool Done(Visitor v)
        {
            if (v.car == Excursion) return false;
            var car = v.car >= 0 ? CarOf(v) : null;
            return car != null ? car.home || car.homeAt > 0 && Tick >= car.homeAt :
                Tick - v.born >= Ticks(VisitBudget(v.id));
        }

        // A long walk may use up a short visit. Whoever has reached an activity
        // with a free place takes that turn first, instead of leaving at its door.
        bool Seat(Visitor v) => v.goal >= 0 && v.paid && (v.done & 1L << v.goal) == 0 &&
            Site.facilities[v.goal].role == "activity" && Expected(v.goal) == 0;

        float Visit => Math.Clamp(Lot.stalls * 13f, 105, 300);

        // Stable group durations: identical on reload, distinct between families.
        float VisitBudget(int id) => Visit * (.85f + (id * 37L % 36) * .01f);

        void ReleaseNext(Visitor v)
        {
            if (v.next < 0) return;
            reserved[v.next]--;
            v.next = -1;
        }

        void QuitQueue(Visitor v)
        {
            lines[v.goal].Remove(v);
            reserved[v.goal]--;
            ReleaseNext(v);
            v.phase = Phase.QueueExit;
            v.since = Tick;
            v.leaving = true;
        }

        // Every guest wants what the park really offers, each activity once.
        int Program()
        {
            int open = 0;
            for (int i = 0; i < state.facilities.Length; i++)
                if (Site.facilities[i].role == "activity" && state.facilities[i].level > 0) open++;
            return open <= 1 ? 1 : open == 2 ? 1 + (int)(Random() * 2) : 2 + (int)(Random() * (open > 4 ? 2 : 1.5f));
        }

        bool Untried(Visitor v)
        {
            for (int i = 0; i < state.facilities.Length; i++)
                if (Site.facilities[i].role == "activity" && state.facilities[i].level > 0 && (v.done & 1L << i) == 0) return true;
            return false;
        }

        void Decide(Visitor v)
        {
            float elapsed = (Tick - v.since) * StepSeconds;
            // Appetites follow the length of a visit: a guest who stays a few minutes still gets hungry once.
            v.hunger = MathF.Min(1.2f, v.hunger + elapsed / 190);
            v.thirst = MathF.Min(1.2f, v.thirst + elapsed / 190);
            v.relief = MathF.Min(1.2f, v.relief + elapsed / 230);
            v.epoch = state.zones;
            // A deadline ends admissions, not a ride already under way. Even an
            // unpaid guest or a promised next activity must be able to go home.
            if (Done(v)) { ReleaseNext(v); Leave(v); return; }
            if (!v.paid)
            {
                if (Admitted(v)) { Go(v, gate); return; }
                // Full: everyone still walks up to the reception, then straight to the exit.
                v.refused = true;
                v.goal = Welcome;
                Walk(v, Site.facilities[gate].door);
                return;
            }
            if (v.next >= 0)
            {
                v.goal = v.next;      // already counted in the line since the counter
                v.next = -1;
                Walk(v, Site.facilities[v.goal].door);
                return;
            }
            if (v.wants > 0 && !Untried(v)) v.wants = 0;
            if (v.wants <= 0 && Site.strollEvery > 0 && TryStroll(v)) return;
            int best = Choose(v);
            if (v.relief > .95f || v.hunger > 1.05f) v.mood = MathF.Max(0, v.mood - .06f);
            if (best >= 0) { Go(v, best); return; }
            if (v.wants > 0 && v.tries++ < 2 && pauses.Length > 0) { Wander(v); return; }
            if (v.wants > 0) v.mood -= .12f;
            Leave(v);
        }

        bool Admitted(Visitor v) => reserved[gate] < QueuePlaces(gate) && Choose(v) >= 0;

        // People who will really have to wait: in line or on their way, less the free places.
        public int Expected(int i) => Math.Max(0, reserved[i] + active[i] - Slots(i));

        // A new attraction draws the crowd until its first guests have been, at equal waiting lines.
        bool JustOpened(int i) => Site.facilities[i].openLevel == 0 && state.facilities[i].level == 1 && state.facilities[i].served < 12;

        // A pressing need first, otherwise the compatible activity with the shortest line,
        // people on their way included; access, appeal and curiosity settle the ties.
        float reach = 55;

        int Choose(Visitor v)
        {
            int best = -1, crowd = int.MaxValue;
            float top = -.35f, tie = 0;
            int fun = -1;
            for (int i = 0; i < state.facilities.Length; i++)
            {
                if (i == gate || state.facilities[i].level == 0 || reserved[i] >= QueuePlaces(i)) continue;
                var spec = Site.facilities[i];
                bool seen = (v.done & 1L << i) != 0;
                float want;
                switch (spec.role)
                {
                    case "activity":
                        if (v.wants <= 0 || seen) continue;
                        if (Missing(v, spec.requires)) continue;
                        // Everyone wants the star attraction, but tries what is close first.
                        want = 1.1f + .1f * spec.appeal * (1 + .08f * (state.facilities[i].level - 1)) + Random() * .7f;
                        if (JustOpened(i)) want += 1.6f;      // the walk to a far corner must not hide what was just built
                        break;
                    case "change":
                        if (seen || v.wants <= 0) continue;
                        want = 2.4f;
                        break;
                    case "food": want = v.hunger < .35f ? -1 : v.hunger * 2.4f; break;
                    case "drink": want = v.thirst < .45f ? -1 : v.thirst * 1.9f; break;
                    case "toilet": want = v.relief < .55f ? -1 : v.relief * 2.3f; break;
                    case "rest": if (seen) continue; want = v.wants <= 1 ? 1.3f : .6f; break;
                    case "shop":
                        if (seen) continue;
                        // Some visitors plan a souvenir after their first stop, not after their deadline.
                        want = v.paid && (v.done & ~(1L << gate)) != 0 && v.id % 3 == 1 ? 2.4f : v.wants <= 0 ? 1.1f : .3f;
                        break;
                    default: if (seen) continue; want = v.wants <= 0 ? 1.1f : .3f; break;
                }
                if (want < 0) continue;
                var path = network.Path(v.from, spec.door, v.epoch);
                if (path == null) continue;
                float wait = 60f * reserved[i] / MathF.Max(1, PerMinute(i));
                float score = want - path.Length / (spec.role == "activity" ? reach : reach * 1.4f) - wait / 70 + Random() * .55f;
                if (spec.role != "activity" && seen) score -= .45f;
                if (spec.role != "activity") { if (score > top) { top = score; best = i; } continue; }
                int people = Expected(i);
                if (people < crowd || people == crowd && score > tie) { crowd = people; tie = score; fun = i; }
            }
            return fun >= 0 && tie > top ? fun : best;
        }

        bool Missing(Visitor v, string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            for (int i = 0; i < Site.facilities.Length; i++)
                if (Site.facilities[i].id == id) return state.facilities[i].level == 0 || (v.done & 1L << i) == 0;
            return true;
        }

        void Go(Visitor v, int facility)
        {
            v.goal = facility;
            reserved[facility]++;
            Walk(v, Site.facilities[facility].door);
        }

        void Wander(Visitor v)
        {
            int start = (int)(Random() * pauses.Length);
            for (int k = 0; k < pauses.Length; k++)
            {
                int node = pauses[(start + k) % pauses.Length];
                if (node == v.from || network.Path(v.from, node, v.epoch) == null) continue;
                v.goal = Stroll;
                Walk(v, node);
                return;
            }
            Leave(v);
        }

        int ExitNode(Visitor v) => v.car == Excursion ? Site.parking.coachNode :
                                  v.car >= 0 ? Site.parking.node : Site.parking.shuttleNode;

        // Bookings and planned rides come first. The walk can replace an
        // optional extra stop, never a service that is already reserved.
        // The saved pair (leaving, Stroll) distinguishes this walk from Wander.
        bool TryStroll(Visitor v)
        {
            if (v.phase != Phase.Leave || v.goal < 0 || v.goal == gate || v.fare <= 0 ||
                v.car == Excursion || ArrivalsClosed || v.id % Site.strollEvery != 0 || strolls.Count == 0)
                return false;
            // Only independent shuttle riders can extend their visit without
            // holding a parking space or making the rest of their group wait.
            if (v.car >= 0) return false;
            int exit = ExitNode(v), zone = Site.facilities[v.goal].zone;
            var direct = network.Path(v.from, exit, v.epoch);
            if (direct == null) return false;
            // The outward walk, pause and crossing must all finish before
            // the guest's original deadline. The final leg goes straight home.
            long available = v.born + Ticks(VisitBudget(v.id)) - Tick;
            float beforeHome = step * (available - 7 * Hz - 2);
            if (beforeHome <= 0) return false;
            // Reserve the entire 3–7 s pause and one rounding tick per walk.
            float limit = direct.Length + step * ((Site.strollExtraSeconds - 7) * Hz - 3);
            float best = float.PositiveInfinity;
            int destination = -1;
            bool Uses(int from, int to, int edge)
            {
                foreach (int i in network.Edges(from, to, v.epoch)) if (i == edge) return true;
                return false;
            }
            foreach (var s in strolls)
            {
                if (s.zone != zone || v.from == s.stop) continue;
                var outward = network.Path(v.from, s.stop, v.epoch);
                var crossing = network.Path(s.stop, s.rejoin, v.epoch);
                var home = network.Path(s.rejoin, exit, v.epoch);
                if (outward == null || crossing == null || home == null) continue;
                float length = outward.Length + crossing.Length + home.Length;
                if (outward.Length + crossing.Length > beforeHome || length > limit || length >= best) continue;
                // Crossing the same edge twice would turn the walk into a U-turn.
                if (Uses(v.from, s.stop, s.edge) || !Uses(s.stop, s.rejoin, s.edge) ||
                    Uses(s.rejoin, exit, s.edge)) continue;
                best = length;
                destination = s.stop;
            }
            if (destination < 0) return false;
            v.leaving = true;
            v.goal = Stroll;
            Walk(v, destination);
            return true;
        }

        void Leave(Visitor v)
        {
            v.leaving = true;
            v.goal = Depart;
            Walk(v, ExitNode(v));
        }

        void Walk(Visitor v, int node)
        {
            v.phase = Phase.Walk;
            v.to = node;
            v.along = v.Before = 0;
            v.since = Tick;
        }

        // ---------------------------------------------------------------- what the view draws
        public readonly struct Stance
        {
            public readonly P3 At, Facing;
            public readonly string Pose;
            public readonly bool Moving;
            public Stance(P3 at, P3 facing, string pose, bool moving) { At = at; Facing = facing; Pose = pose; Moving = moving; }
        }

        static P3 Compass(float cap)
        {
            float a = cap * MathF.PI / 180;
            return new P3(MathF.Sin(a), 0, MathF.Cos(a));
        }

        // Several guests reach the end of a line at once. They wait side by side across it, not on
        // one spot, and fall into single file as the line moves. Only the drawing changes.
        // A whole audience leaves at once: on the last metres, clear of the seats, it spreads out.
        internal bool Outside(Visitor v) =>
            v.phase == Phase.Leave && v.along > 0 && Set(v.goal, v.level).Leave[v.slot].Length - v.along < 2;

        internal P3 BesideLine(Visitor v)
        {
            if (v.goal < 0 || v.phase != Phase.Walk && v.phase != Phase.Queue) return default;
            float distance = (v.phase == Phase.Walk ? Walking(v).Length : queues[v.goal].Length) - v.along;
            if (distance >= Merge) return default;
            var q = queues[v.goal];
            P3 h = q.Heading(q.Length);
            return new P3(h.z, 0, -h.x) * ((v.id % 3 - 1) * Shoulder * (1 - MathF.Max(0, distance) / Merge));
        }

        const float Merge = 1.4f, Shoulder = .55f;

        // The gap follows them through every change of state, and Crowd eases it away.
        public Stance Where(Visitor v)
        {
            var s = Stand(v);
            return new Stance(s.At + v.Drift, s.Facing, s.Pose, s.Moving);
        }

        Stance Stand(Visitor v)
        {
            switch (v.phase)
            {
                case Phase.Walk:
                {
                    var path = Walking(v);
                    P3 h = path.Heading(v.along);
                    // Everyone gathers at a stop, but not at the crossing: there each keeps to their side.
                    int hall = Site.parking.node;
                    float edge = MathF.Min(1, MathF.Min(v.from == hall ? 9 : v.along, v.to == hall ? 9 : path.Length - v.along) / 1.4f);
                    // The chord, not the tangent: it shrinks in a sharp bend, so nobody is swung across the path.
                    float a = MathF.Min(path.Length, v.along + .8f), b = MathF.Max(0, v.along - .8f);
                    P3 chord = (path.At(a) - path.At(b)) * (1 / MathF.Max(.1f, a - b));
                    return new Stance(path.At(v.along) + new P3(chord.z, 0, -chord.x) * (v.Side * MathF.Max(0, edge)), h, "marche", true);
                }
                case Phase.Queue:
                    return new Stance(queues[v.goal].At(v.along), queues[v.goal].Heading(v.along) * -1, "debout", v.along < v.Before - .001f);
                case Phase.QueueExit:
                {
                    var q = queues[v.goal];
                    P3 h = q.Heading(v.along);
                    float a = MathF.Min(q.Length, v.along + .8f), b = MathF.Max(0, v.along - .8f);
                    P3 chord = (q.At(a) - q.At(b)) * (1 / MathF.Max(.1f, a - b));
                    float edge = Math.Clamp(MathF.Min((Tick - v.since) * step, q.Length - v.along) * .35f, 0, .48f);
                    return new Stance(q.At(v.along) + new P3(chord.z, 0, -chord.x) * edge, h, "marche", true);
                }
                case Phase.Access:
                {
                    var l = Set(v.goal, v.level).Access[v.slot];
                    return new Stance(l.At(v.along), l.Heading(v.along), "marche", true);
                }
                case Phase.Leave:
                {
                    if (v.along == 0 && IsCyclicRide(v.goal)) goto case Phase.Ride;
                    var l = Set(v.goal, v.level).Leave[v.slot];
                    return new Stance(l.At(v.along), l.Heading(v.along), "marche", true);
                }
                case Phase.Seated:
                case Phase.Ride:
                {
                    var l = Set(v.goal, v.level).Ride[v.slot];
                    var places = Site.facilities[v.goal].levels[v.level - 1].places;
                    var p = places != null && v.slot < places.Length ? places[v.slot] : null;
                    float t = v.phase == Phase.Seated ? 0 : Math.Clamp((float)(Tick - v.since) / Math.Max(1, v.until - v.since), 0, 1);
                    if (p?.mode == "elevation")
                        return new Stance(l.At(0) + new P3(0, Lift(t) * l.Length * .5f, 0), Compass(p.cap), p.pose ?? "debout", false);
                    if (p?.mode == "manege" && p.turns != 0)
                    {
                        // Rigid rotation, even between two samples of the exported path.
                        var axis = Site.facilities[v.goal].Origin + new P3(p.axisX, 0, p.axisZ);
                        var seat = l.At(0) - axis;
                        float angle = 2 * MathF.PI * p.turns * t;
                        float c = MathF.Cos(angle), s = MathF.Sin(angle);
                        var arm = new P3(seat.x * c - seat.z * s, seat.y, seat.x * s + seat.z * c);
                        var facing = new P3(-arm.z, 0, arm.x) * MathF.Sign(p.turns);
                        return new Stance(axis + arm, facing.Flat(), p.pose ?? "debout", false);
                    }
                    int laps = Math.Max(1, p?.laps ?? 1);
                    float d = laps == 1 ? t * l.Length : t * laps % 1 * l.Length;
                    string pose = p?.pose ?? "debout";
                    return new Stance(l.At(d), l.Length > .5f ? l.Heading(d) : Compass(p?.cap ?? 0), pose, pose == "marche" && l.Length > .5f && v.phase == Phase.Ride);   // before the start and after the last lap, the group stands still
                }
                case Phase.Kerb:
                case Phase.Lot:
                    return Crossing(v);
                case Phase.Shuttle:
                    return new Stance(network[Site.parking.shuttleNode] + new P3(-v.along, 0, 0), new P3(0, 0, -1), "debout", false);
                default:
                {
                    float a = v.id * 2.4f;
                    return new Stance(network[v.from] + new P3(MathF.Cos(a), 0, MathF.Sin(a)) * v.along, Compass(v.id * 71 % 360), "debout", false);
                }
            }
        }

        // A vertical round trip has zero velocity at the station and at its highest point.
        public static float Lift(float progress) => .5f - .5f * MathF.Cos(2 * MathF.PI * Math.Clamp(progress, 0, 1));

        public float RideProgress(Visitor v) => v.phase == Phase.Ride ?
            Math.Clamp((float)(Tick - v.since) / Math.Max(1, v.until - v.since), 0, 1) : 0;
    }
}
