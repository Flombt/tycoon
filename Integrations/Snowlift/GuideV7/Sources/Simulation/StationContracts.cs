using System;
using System.Collections.Generic;

namespace Snowlift
{
    // Ordre stable dans le format de sauvegarde.
    public enum Facility
    {
        Parking = 0, Tickets = 1, Rental = 2, Turquoise = 3, Orange = 4,
        Violet = 5, Blue = 6, Red = 7, Black = 8, Season = 9, School = 10, Restaurant = 11, Luge = 12, Snowpark = 13, Sorbiers = 14, Lessons = 15,
        Carpet = 16, Rope = 17, Tow = 18, Pool = 19, Pisteurs = 20, SpruceTow = 21
    }

    public enum UpgradeAxis
    {
        Primary = 0, Speed = 1, Fare = 2, Bumps = 3, Slalom = 4, Stock = 5,
        BusStop = 6, SchoolBus = 7, Shuttle = 8, BusRate = 9, GroomSpeed = 10, GroomWidth = 11, GroomFleet = 12, Line = 13, SecondDesk = 14, Ride = 15,
        Stands = 18,
        CabinSize = 19, CabinCount = 20, CableSpeed = 21, CabinQueue = 22, Gates = 23, CabinFare = 24, Terminals = 25,
        Pupils = 16, Coaches = 17,
        PoolPlaces = 26, PoolTime = 27, PoolHeat = 28, PoolDesks = 29, PoolQueue = 30
    }
    public enum LoopPhase { None, Approach, Waiting, Towing, Traverse, Encore, Finished }
    public enum GearKind { None = 0, Skis = 1, Snowboard = 2 }

    public enum StationEventKind
    {
        Arrived, Departed, Ticket, Rental, Boarded, Unloaded, Descent, Returned,
        Bought, Refused, Opened, Replaced, Season, BusArrived, BusDeparted, Meal, Trick, ActivityTicket, LessonPaid
    }

    public readonly struct StationEvent
    {
        public readonly long Sequence, Tick, Id, AmountCents;
        public long Amount => AmountCents / 100;
        public readonly StationEventKind Kind;
        public readonly Facility Facility;
        public readonly UpgradeAxis Axis;
        public readonly int Level, Unit;

        internal StationEvent(long sequence, long tick, StationEventKind kind, Facility facility,
            long id, long amountCents, int level, UpgradeAxis axis = UpgradeAxis.Primary, int unit = 0)
        {
            Sequence = sequence; Tick = tick; Kind = kind; Facility = facility;
            Id = id; AmountCents = amountCents; Level = level; Axis = axis; Unit = unit;
        }
    }

    public readonly struct Offer
    {
        public readonly Facility Facility;
        public readonly UpgradeAxis Axis;
        public readonly int Level, Target, PriceCents, Unit;
        public readonly int GuideAidCents;
        public int PlayerPriceCents => PriceCents - GuideAidCents;
        public int Price => PriceCents / 100;
        public readonly string Reason;
        public readonly long MissingCents;
        public long Missing => (MissingCents + 99) / 100;
        public bool CanBuy => string.IsNullOrEmpty(Reason) && Owner != null;
        internal readonly StationSimulation Owner;
        internal readonly long Tick;
        internal readonly int Season;

        internal Offer(StationSimulation owner, Facility facility, UpgradeAxis axis, int unit,
            int level, int target, int priceCents, string reason, long missingCents, int guideAidCents = 0)
        {
            Owner = owner; Tick = owner.Tick; Season = owner.Season;
            Facility = facility; Level = level; Target = target;
            Axis = axis; Unit = unit; PriceCents = priceCents; Reason = reason; MissingCents = missingCents;
            GuideAidCents = guideAidCents;
        }
    }

    public readonly struct PurchaseCommand
    {
        public readonly long Id;
        public readonly int Gesture;
        public readonly Offer Offer;
        public long Tick => Offer.Tick;
        public int Season => Offer.Season;
        internal PurchaseCommand(long id, Offer offer, int gesture)
        {
            Id = id; Offer = offer; Gesture = gesture;
        }
    }

    // Vue en lecture valable jusqu'au prochain pas, sans recopie des listes à chaque image.
    public readonly struct StationSnapshot
    {
        public readonly long Tick, Coins, CoinsCents, SpentCents, EarnedCents;
        public readonly int Occupied, Capacity, Waiting, Season;
        public readonly IReadOnlyList<StationSimulation.Car> Cars;
        public readonly IReadOnlyList<StationSimulation.Visitor> Visitors;
        public readonly IReadOnlyList<StationSimulation.Chair> Chairs;
        internal StationSnapshot(StationSimulation sim)
        {
            Tick = sim.Tick; Coins = sim.Coins; Occupied = sim.Occupied; Capacity = sim.Capacity;
            CoinsCents = sim.CoinsCents; SpentCents = sim.SpentCents; EarnedCents = sim.EarnedCents;
            Waiting = sim.Waiting; Season = sim.Season;
            Cars = sim.Cars; Visitors = sim.Visitors; Chairs = sim.Chairs;
        }
    }
}
