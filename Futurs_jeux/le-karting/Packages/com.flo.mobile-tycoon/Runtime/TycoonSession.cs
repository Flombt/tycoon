using System;
using System.Collections.Generic;
using UnityEngine;

namespace MobileTycoon
{
    public enum VisitPhase { Approach, Queue, Service, Exit }
    public enum UpgradeKind { Capacity, Speed, Price }
    public enum SiteEventKind { Served, Purchased, Opened }

    public readonly struct Offer
    {
        public readonly int Facility, Level;
        public readonly UpgradeKind Kind;
        public readonly long Cost;
        public readonly string Reason;
        public bool Available => Reason == null;

        internal Offer(int facility, UpgradeKind kind, int level, long cost, string reason)
        {
            Facility = facility;
            Kind = kind;
            Level = level;
            Cost = cost;
            Reason = reason;
        }
    }

    public readonly struct SiteEvent
    {
        public readonly SiteEventKind Kind;
        public readonly int Facility, Visitor;
        public readonly long Cents;

        internal SiteEvent(SiteEventKind kind, int facility, int visitor = 0, long cents = 0)
        {
            Kind = kind;
            Facility = facility;
            Visitor = visitor;
            Cents = cents;
        }
    }

    // Adapted from StationSimulation, Visitors and Transactions in Snowlift Valley.
    // Tick owns all state. Views read positions and events, and never settle a payment.
    public sealed class TycoonSession
    {
        public const int Hz = 30;
        public const float StepSeconds = 1f / Hz;
        const int WindowTicks = 120 * Hz;
        const float WalkPerTick = 2.6f / Hz;
        const int MaxVisitors = 96;
        readonly RoadPath[] entries, exits;
        readonly TycoonState state;
        readonly int[] queueSizes;
        readonly Vector3[] tails;
        readonly List<Visit> visitors;
        long recentIncome;

        public SiteDefinition Site { get; }
        public long Tick => state.tick;
        public long Balance => state.balance;
        public int Served => state.served;
        public bool ReducedMotion { get => state.reducedMotion; set => state.reducedMotion = value; }
        public IReadOnlyList<Visit> Visitors => visitors;
        public long LastUtc => state.lastUtc;
        public event Action<SiteEvent> Changed;

        public TycoonSession(SiteDefinition site, TycoonState restored = null)
        {
            Site = site;
            int count = site.facilities.Length;
            state = restored ?? new TycoonState
            {
                site = site.id, balance = site.startingCents,
                facilities = Array.ConvertAll(site.facilities, f => new FacilityState
                {
                    id = f.id, level = f.initialLevel, speed = 1, price = 1, nextArrival = 18
                })
            };
            Validate();
            visitors = state.visitors;
            entries = new RoadPath[count];
            exits = new RoadPath[count];
            queueSizes = new int[count];
            tails = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                var f = site.facilities[i];
                entries[i] = new RoadPath(new[] { f.Entry, f.QueuePoint(8), f.QueuePoint(7) }, .45f);
                exits[i] = new RoadPath(new[] { f.QueuePoint(0), f.Counter + Vector3.right * 2.3f, f.Exit }, .72f);
            }
            foreach (var v in visitors)
            {
                v.Previous = v.position;
                v.PreviousDistance = v.distance;
            }
            foreach (var sale in state.sales) recentIncome += sale.cents;
            CountQueues();
        }

        public int Level(int facility, UpgradeKind kind)
        {
            var f = state.facilities[facility];
            return kind == UpgradeKind.Speed ? f.speed : kind == UpgradeKind.Price ? f.price : f.level;
        }

        public bool Building(int facility) => state.facilities[facility].finishAt != 0;
        public int Waiting(int facility) => queueSizes[facility];
        public int Capacity(int facility) => Site.facilities[facility].QueueSlots(Level(facility, UpgradeKind.Capacity));
        public long Fare(int facility) => Site.facilities[facility].fareCents * (3L + Level(facility, UpgradeKind.Price)) / 4;

        public Offer Quote(int facility, UpgradeKind kind)
        {
            var f = state.facilities[facility];
            var spec = Site.facilities[facility];
            int level = Level(facility, kind);
            long cost = f.level == 0 && kind == UpgradeKind.Capacity ? spec.buildCents : spec.upgradeCents * (long)level;
            string reason = Building(facility) ? "Travaux en cours" :
                f.level == 0 && Served < spec.unlockAfterServed ? $"Objectif · {spec.unlockAfterServed} visites" :
                f.level == 0 && kind != UpgradeKind.Capacity ? "Ouvre d’abord le bâtiment" :
                level >= (kind == UpgradeKind.Capacity ? spec.maxLevel : 5) ? "Niveau maximum" :
                Balance < cost ? "Solde insuffisant" : null;
            return new Offer(facility, kind, level, cost, reason);
        }

        public bool Buy(Offer shown)
        {
            if (!shown.Available || (uint)shown.Facility >= state.facilities.Length ||
                shown.Kind < UpgradeKind.Capacity || shown.Kind > UpgradeKind.Price) return false;
            Offer current = Quote(shown.Facility, shown.Kind);
            if (!current.Available || current.Level != shown.Level || current.Cost != shown.Cost) return false;
            var f = state.facilities[shown.Facility];
            state.balance -= current.Cost;
            switch (shown.Kind)
            {
                case UpgradeKind.Capacity:
                    f.finishAt = Tick + Duration(Site.facilities[shown.Facility].workSeconds);
                    break;
                case UpgradeKind.Speed: f.speed++; break;
                case UpgradeKind.Price: f.price++; break;
            }
            Changed?.Invoke(new SiteEvent(SiteEventKind.Purchased, shown.Facility));
            return true;
        }

        public void Step()
        {
            state.tick++;
            while (state.sales.Count > 0 && state.sales[0].tick <= Tick - WindowTicks)
            {
                recentIncome -= state.sales[0].cents;
                state.sales.RemoveAt(0);
            }

            Array.Clear(queueSizes, 0, queueSizes.Length);
            for (int i = 0; i < visitors.Count;)
            {
                if (Advance(visitors[i])) i++;
                else visitors.RemoveAt(i);
            }

            for (int i = 0; i < state.facilities.Length; i++)
            {
                var f = state.facilities[i];
                var spec = Site.facilities[i];
                if (f.finishAt != 0 && Tick >= f.finishAt)
                {
                    f.level++;
                    f.finishAt = 0;
                    Changed?.Invoke(new SiteEvent(SiteEventKind.Opened, i));
                }
                if (f.level == 0 || Tick < f.nextArrival || visitors.Count >= MaxVisitors ||
                    queueSizes[i] >= Capacity(i) ||
                    (queueSizes[i] > 0 && (tails[i] - spec.Entry).sqrMagnitude < .72f * .72f)) continue;
                // Reserve the place at dispatch. The list preserves FIFO and survives serialization.
                var v = new Visit
                {
                    id = ++state.nextId, facility = i, position = spec.Entry,
                    Previous = spec.Entry, facing = entries[i].Direction(0)
                };
                visitors.Add(v);
                queueSizes[i]++;
                tails[i] = v.position;
                f.nextArrival = Tick + Duration(spec.arrivalSeconds);
            }
        }

        bool Advance(Visit v)
        {
            v.Previous = v.position;
            v.PreviousDistance = v.distance;
            var f = Site.facilities[v.facility];
            int rank = queueSizes[v.facility];
            switch (v.phase)
            {
                case VisitPhase.Approach:
                    if (Follow(v, entries[v.facility])) v.phase = VisitPhase.Queue;
                    break;
                case VisitPhase.Queue:
                    Move(v, f.QueuePoint(rank));
                    if (rank == 0 && v.position == f.QueuePoint(0))
                    {
                        v.phase = VisitPhase.Service;
                        v.facing = Vector3.forward;
                        v.fare = Fare(v.facility);
                        v.finishAt = Tick + Duration(f.serviceSeconds * 3 / (2 + Level(v.facility, UpgradeKind.Speed)));
                    }
                    break;
                case VisitPhase.Service:
                    if (Tick >= v.finishAt)
                    {
                        // Change phase before notifying listeners. Restore cannot replay the credit.
                        v.phase = VisitPhase.Exit;
                        v.pathDistance = 0;
                        state.balance = checked(state.balance + v.fare);
                        state.served++;
                        recentIncome += v.fare;
                        state.sales.Add(new Sale { tick = Tick, cents = v.fare });
                        Changed?.Invoke(new SiteEvent(SiteEventKind.Served, v.facility, v.id, v.fare));
                    }
                    break;
                case VisitPhase.Exit:
                    return !Follow(v, exits[v.facility]);
            }
            if (v.phase != VisitPhase.Exit)
            {
                queueSizes[v.facility]++;
                tails[v.facility] = v.position;
            }
            return true;
        }

        static void Move(Visit v, Vector3 target)
        {
            var next = Vector3.MoveTowards(v.position, target, WalkPerTick);
            var delta = next - v.position;
            if (delta.sqrMagnitude > .000001f) v.facing = delta.normalized;
            v.distance += delta.magnitude;
            v.position = next;
        }

        static bool Follow(Visit v, RoadPath path)
        {
            v.pathDistance = Mathf.Min(v.pathDistance + WalkPerTick, path.Length);
            var next = path.Position(v.pathDistance);
            v.distance += Vector3.Distance(v.position, next);
            v.position = next;
            v.facing = path.Direction(v.pathDistance);
            return v.pathDistance >= path.Length;
        }

        void CountQueues()
        {
            foreach (var v in visitors)
                if (v.phase != VisitPhase.Exit) queueSizes[v.facility]++;
        }

        static int Duration(float seconds) => Mathf.Max(1, Mathf.RoundToInt(seconds * Hz));

        // Original bounded receipt estimator, expressed per half of the 120 s receipt window.
        public long CreditAbsence(long utcSeconds)
        {
            long credit = 0;
            long observed = Math.Min(Tick, WindowTicks);
            if (state.lastUtc > 0 && utcSeconds > state.lastUtc && observed >= 60 * Hz)
            {
                long seconds = Math.Min(Site.offlineLimitSeconds, utcSeconds - state.lastUtc);
                credit = (long)((decimal)recentIncome * seconds * Hz / (2 * observed));
                state.balance = checked(state.balance + credit);
            }
            MarkTime(utcSeconds);
            return credit;
        }

        public void MarkTime(long utcSeconds) => state.lastUtc = Math.Max(state.lastUtc, utcSeconds);

        internal string Snapshot() => JsonUtility.ToJson(state);

        void Validate()
        {
            if (state.schema != 1 || state.site != Site.id || state.tick < 0 || state.balance < 0 ||
                state.lastUtc < 0 || state.nextId < 0 || state.served < 0 || state.served > state.nextId ||
                state.facilities == null || state.facilities.Length != Site.facilities.Length ||
                state.sales == null || state.visitors == null || state.visitors.Count > MaxVisitors)
                throw new FormatException("Sauvegarde incompatible avec le site.");
            for (int i = 0; i < state.facilities.Length; i++)
            {
                var f = state.facilities[i];
                var spec = Site.facilities[i];
                if (f == null || f.id != spec.id || f.level < 0 || f.level > spec.maxLevel ||
                    f.speed < 1 || f.speed > 5 || f.price < 1 || f.price > 5 || f.nextArrival < 0 ||
                    (f.finishAt != 0 && (f.finishAt <= Tick || f.level == spec.maxLevel)))
                    throw new FormatException("Bâtiment incompatible avec la sauvegarde.");
            }
            int lastId = 0;
            foreach (var v in state.visitors)
            {
                if (v == null || v.id <= lastId || v.id > state.nextId ||
                    v.facility < 0 || v.facility >= state.facilities.Length || state.facilities[v.facility].level == 0 ||
                    v.phase < VisitPhase.Approach || v.phase > VisitPhase.Exit ||
                    !Finite(v.position) || !Finite(v.facing) || !float.IsFinite(v.pathDistance) ||
                    !float.IsFinite(v.distance) || v.pathDistance < 0 || v.distance < 0 ||
                    (v.phase == VisitPhase.Service && (v.finishAt <= Tick || v.fare <= 0 || v.fare > 2000000)))
                    throw new FormatException("Visite incompatible avec la sauvegarde.");
                lastId = v.id;
            }
            long lastTick = 0;
            foreach (var sale in state.sales)
            {
                if (sale == null || sale.tick < lastTick || sale.tick <= Tick - WindowTicks ||
                    sale.tick > Tick || sale.cents < 1 || sale.cents > 2000000)
                    throw new FormatException("Historique de recettes incompatible.");
                lastTick = sale.tick;
            }
        }

        static bool Finite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
    }

    [Serializable]
    public sealed class TycoonState
    {
        public int schema = 1;
        public string site;
        public long tick, balance, lastUtc;
        public int nextId, served;
        public bool reducedMotion;
        public FacilityState[] facilities;
        public List<Visit> visitors = new();
        public List<Sale> sales = new();
    }

    [Serializable]
    public sealed class FacilityState
    {
        public string id;
        public int level, speed, price;
        public long nextArrival, finishAt;
    }

    [Serializable]
    public sealed class Visit
    {
        public int id, facility;
        public VisitPhase phase;
        public long finishAt, fare;
        public Vector3 position, facing;
        public float distance, pathDistance;
        [NonSerialized] public Vector3 Previous;
        [NonSerialized] public float PreviousDistance;
    }

    [Serializable]
    public sealed class Sale
    {
        public long tick, cents;
    }
}
