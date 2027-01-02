using System;
using System.Collections.Generic;

namespace MobileTycoon.Park
{
    public enum Phase { Walk, Queue, Access, Seated, Ride, Leave, Pause, Shuttle, Kerb, Lot, QueueExit }
    public enum CarPhase { Arriving, Parked, Leaving }
    public enum Upgrade { Level, Speed, Fare, Zone, Parking }
    public enum ParkEventKind { Sale, Purchased, Opened, Goal, Season, Started }

    [Serializable]
    public sealed class ParkState
    {
        public const int CurrentSchema = 3;
        public Tycoon.Commerce.GuestWallet wallet = new Tycoon.Commerce.GuestWallet();
        public long coachArrival, coachEnd, nextPassenger;
        public int delivered, returned;
        public int schema = CurrentSchema;
        public string site;
        public long tick, coins, earned, lastUtc, ticket;
        public int nextVisitor, nextCar, openedAt, served, lost, full, season, zones = 1, goal, parkingLevel = 1;
        public long parkingAt, shuttleAt, nextCarAt, boostThrough;
        public long nextBusArrival;      // absolute admission cooldown, not the return timetable
        public long busTurn;             // the rotation decided last, and who is aboard: nobody to drop nor to take, no stop
        public int busLoad;
        public bool busSkips, opening;   // opening: the very first car is already near the car park
        public long carAt;               // when the last car came, so that the road never looks closed
        public float turnover;           // seconds a car keeps its place, learnt from those that left
        public uint seed = 2463534242;
        public float rating = .45f;
        public bool reducedMotion, hintSeen;
        public string name;
        public int[] income = new int[ParkSession.Buckets];
        public FacilityState[] facilities;
        public int[] stocks = Array.Empty<int>();       // one per good of the site
        public long[] made = Array.Empty<long>();       // since the first day, for the journal
        public List<Visitor> visitors = new List<Visitor>();
        public List<Car> cars = new List<Car>();
    }

    [Serializable]
    public sealed class FacilityState
    {
        public string id;
        public int level, speed = 1, fare = 1, served;
        public long finishAt, readyAt, boardAt, runUntil;
        public long[] lanes = Array.Empty<long>();
        public int[] sales = new int[ParkSession.Buckets];
        public bool draining;
    }

    [Serializable]
    public sealed class Visitor
    {
        public int id, look, car = -1, goal, slot = -1, level, from, to, epoch, fare, wants, tries;
        public int next = -1;            // place booked at the counter, before the ticket is paid
        public long done, until, since, ticket, born;
        public Phase phase;
        public float along, aside, walked, hunger, thirst, relief, mood = .42f;
        public bool paid, dressed, leaving, refused;
        [NonSerialized] public float Side, Before;
        [NonSerialized] public bool Placed;
        [NonSerialized] public int File;      // which side of the queue, never the side of the person ahead
    }

    [Serializable]
    public sealed class Car
    {
        public int id, stall, look, group, toDrop, away, wants;
        public bool home;                // the lot is full: this group finishes what it is doing, then goes back to its car
        public CarPhase phase;
        public long since, until, nextDrop, homeAt;
    }

    public readonly struct ParkEvent
    {
        public readonly ParkEventKind Kind;
        public readonly int Index, Visitor;
        public readonly long Coins;
        public readonly Upgrade Upgrade;
        public ParkEvent(ParkEventKind kind, int index, long coins = 0, int visitor = 0, Upgrade upgrade = Upgrade.Level)
        { Kind = kind; Index = index; Coins = coins; Visitor = visitor; Upgrade = upgrade; }
    }

    public readonly struct ParkOffer
    {
        public readonly Upgrade Kind;
        public readonly int Index, Level;
        public readonly long Cost;
        public readonly string Reason;
        public bool Max => Cost < 0;
        public bool Available => Reason == null;
        public ParkOffer(Upgrade kind, int index, int level, long cost, string reason)
        { Kind = kind; Index = index; Level = level; Cost = cost; Reason = reason; }
    }
}
