using System;
using System.Collections.Generic;

namespace MobileTycoon.Mechanics
{
    public enum TransportUpgrade { Capacity, Cadence, Cafe }
    public enum TransportPhase { Waiting, Boarding, Outbound, Travelling, Inbound, Servicing, Takeoff, Finished }

    public readonly struct TransportPose
    {
        public readonly int Id;
        public readonly string From, To;
        public readonly float Progress;
        public readonly TransportPhase Phase;
        public readonly int Passengers, Direction;

        internal TransportPose(int id, string from, string to, float progress, TransportPhase phase, int passengers, int direction)
        {
            Id = id;
            From = from;
            To = to;
            Progress = progress;
            Phase = phase;
            Passengers = passengers;
            Direction = direction;
        }
    }

    /// <summary>A deterministic, in-memory transport simulation stepped independently of rendering.</summary>
    public abstract class TransportPrototype
    {
        public const int TicksPerSecond = 30;
        public static IReadOnlyList<string> Modes { get; } = Array.AsReadOnly(new[] { "marina", "ferroviaire", "aeroport" });

        readonly List<TransportPose> poses = new List<TransportPose>();
        readonly bool[] bought = new bool[3];
        // Each admitted party orders one drink tray independently of boarding.
        // The price is agreed on admission, including for a queued order.
        readonly Queue<int> drinkTickets = new Queue<int>();
        const int Preparation = 3 * TicksPerSecond / 2;
        int readyAt;
        int nextId;

        protected readonly List<Vehicle> Vehicles = new List<Vehicle>();
        public IReadOnlyList<TransportPose> Poses { get; }
        public string Mode { get; }
        public string Title { get; }
        public int Tick { get; private set; }
        public int Coins { get; private set; } = 24;
        public int Completed { get; private set; }
        public abstract int Waiting { get; }

        internal int DemandLimit { get; set; } = int.MaxValue;
        internal int Accepted { get; private set; }
        internal int Delivered { get; private set; }
        public int Revenue { get; private set; } // Transport only, as in the original comparison.
        public int CafeRevenue { get; private set; }
        public int CafeSales { get; private set; }
        public int CafeOrders { get; private set; }
        public int CafePrice => Has(TransportUpgrade.Cafe) ? 2 : 1;
        public int CafeQueue => drinkTickets.Count;
        public float CafeProgress => CafeQueue == 0 ? 0 : 1 - (readyAt - Tick) / (float)Preparation;
        public string CafeName => Mode == "marina" ? "Café du port" : Mode == "ferroviaire" ? "Café de la gare" : "Café du terminal";
        internal int Spent { get; private set; }
        internal int CorridorUses { get; private protected set; }

        TransportPrototype(string mode, string title)
        {
            Mode = mode;
            Title = title;
            Poses = poses.AsReadOnly();
        }

        public static TransportPrototype Create(string mode)
        {
            TransportPrototype simulation = mode switch
            {
                "marina" => new Marina(),
                "ferroviaire" => new Rail(),
                "aeroport" => new Airport(),
                _ => throw new ArgumentException("Mécanique inconnue", nameof(mode))
            };
            simulation.RefreshPoses();
            return simulation;
        }

        // The playable scene opens on the first journey. The individual
        // transport checks still use Create() and start before boarding.
        public static TransportPrototype OpenForVisitors(string mode)
        {
            var simulation = Create(mode);
            int initial = simulation.Coins;
            // The second wave reaches all three scenes at or before 4 s.
            // Move past the exact leg boundary at tick 121, where a new
            // segment has just been reserved and its progress is still zero.
            int opening = Seconds(4) + 4;
            while (simulation.Tick < opening) simulation.Step();
            if (simulation.Completed != 0 || simulation.Revenue != 0)
                throw new InvalidOperationException("Trajet terminé avant l’ouverture du scénario.");
            // Leave all riders, reservations and pending orders in place.
            // The till only records sales made during the playable minute.
            simulation.Coins = initial;
            simulation.CafeRevenue = simulation.CafeSales = 0;
            simulation.CafeOrders = simulation.CafeQueue;
            return simulation;
        }

        public int Cost(TransportUpgrade upgrade) => upgrade switch
        {
            TransportUpgrade.Capacity => 24,
            TransportUpgrade.Cadence => 20,
            TransportUpgrade.Cafe => 12,
            _ => throw new ArgumentOutOfRangeException(nameof(upgrade))
        };

        // Upgrade labels describe the change before the player spends.
        public string Label(TransportUpgrade upgrade) =>
            upgrade == TransportUpgrade.Cafe ? CafeName : TransportLabel(upgrade);
        protected abstract string TransportLabel(TransportUpgrade upgrade);
        public bool Has(TransportUpgrade upgrade) => bought[(int)upgrade];
        public bool CanBuy(TransportUpgrade upgrade) => Coins >= Cost(upgrade) && !Has(upgrade);

        public bool Buy(TransportUpgrade upgrade)
        {
            if (!CanBuy(upgrade)) return false;
            int price = Cost(upgrade);
            Coins -= price;
            Spent += price;
            bought[(int)upgrade] = true;
            OnPurchase(upgrade);
            RefreshPoses();
            return true;
        }

        public void Step()
        {
            Tick++;
            Advance();
            if (drinkTickets.Count > 0 && Tick >= readyAt)
            {
                int payment = drinkTickets.Dequeue();
                CafeRevenue += payment;
                CafeSales++;
                Coins += payment;
                if (drinkTickets.Count > 0) readyAt = Tick + Preparation;
            }
            RefreshPoses();
        }

        void RefreshPoses()
        {
            poses.Clear();
            foreach (Vehicle vehicle in Vehicles)
                poses.Add(vehicle.Pose(Tick));
        }

        protected abstract void Advance();
        protected virtual void OnPurchase(TransportUpgrade upgrade) { }
        protected static int Seconds(int count) => count * TicksPerSecond;

        protected Vehicle AddVehicle(string anchor)
        {
            var vehicle = new Vehicle(++nextId, anchor);
            Vehicles.Add(vehicle);
            return vehicle;
        }

        protected int Admit(int requested, int room)
        {
            int admission = Math.Min(Math.Min(requested, room), DemandLimit - Accepted);
            if (admission <= 0) return 0;
            Accepted += admission;
            if (drinkTickets.Count == 0) readyAt = Tick + Preparation;
            drinkTickets.Enqueue(CafePrice);
            CafeOrders++;
            return admission;
        }

        protected void OpenContract(Vehicle vehicle, int load)
        {
            if (vehicle.Load != 0 || load <= 0) throw new InvalidOperationException("Embarquement incohérent");
            vehicle.Load = load;
        }

        protected void Settle(Vehicle vehicle, int price, bool perPassenger = false)
        {
            if (vehicle.Load == 0) throw new InvalidOperationException("Trajet déjà encaissé");
            int income = perPassenger ? price * vehicle.Load : price;
            Delivered += vehicle.Load;
            vehicle.Load = 0;
            Revenue += income;
            Coins += income;
            Completed++;
        }

        protected sealed class Vehicle
        {
            readonly int id;
            (string anchor, int duration)[] route = Array.Empty<(string, int)>();
            int started, end;

            public Vehicle(int id, string anchor)
            {
                this.id = id;
                Anchor = anchor;
            }

            public int Id => id;
            public string Anchor { get; private set; }
            public int Load, Due, Direction = 1, Position, Destination, Track;
            public TransportPhase Phase;

            public void Move(int tick, TransportPhase phase, params (string anchor, int duration)[] legs)
            {
                Phase = phase;
                route = legs;
                started = tick;
                end = tick;
                foreach (var leg in legs) end += leg.duration;
            }

            public bool Reached(int tick)
            {
                if (tick < end) return false;
                if (route.Length > 0) Anchor = route[route.Length - 1].anchor;
                route = Array.Empty<(string, int)>();
                return true;
            }

            public TransportPose Pose(int tick)
            {
                string from = Anchor;
                int legStart = started;
                foreach (var leg in route)
                {
                    if (tick < legStart + leg.duration)
                        return new TransportPose(id, from, leg.anchor, (tick - legStart) / (float)leg.duration,
                            Phase, Load, Direction);
                    legStart += leg.duration;
                    from = leg.anchor;
                }
                return new TransportPose(id, from, from, 0, Phase, Load, Direction);
            }
        }

        /// <summary>Acquire every requested resource together or leave their ownership unchanged.</summary>
        sealed class Reservations
        {
            readonly int[] owners;

            public Reservations(int count) => owners = new int[count];

            public bool IsFree(int resource) => owners[resource] == 0;

            public bool Reserve(int owner, params int[] resources)
            {
                foreach (int resource in resources)
                    if (owners[resource] != 0 && owners[resource] != owner) return false;
                foreach (int resource in resources) owners[resource] = owner;
                return true;
            }

            public void Release(int owner, int resource)
            {
                if (owners[resource] != owner) throw new InvalidOperationException("Libération sans réservation");
                owners[resource] = 0;
            }
        }

        sealed class Marina : TransportPrototype
        {
            readonly Reservations channel = new Reservations(1);
            int waiting;
            int nextGroup = 1;

            public Marina() : base("marina", "Marina") => AddVehicle("ponton-1");
            public override int Waiting => waiting;
            protected override string TransportLabel(TransportUpgrade upgrade) => upgrade == TransportUpgrade.Capacity ? "Second ponton" : "Entretien rapide";

            protected override void OnPurchase(TransportUpgrade upgrade)
            {
                if (upgrade == TransportUpgrade.Capacity) AddVehicle("ponton-2");
            }

            protected override void Advance()
            {
                if (Tick >= nextGroup)
                {
                    waiting += Admit(1, 24 - waiting);
                    nextGroup = Tick + Seconds(3);
                }

                Vehicle request = null;
                foreach (Vehicle yacht in Vehicles)
                {
                    switch (yacht.Phase)
                    {
                        case TransportPhase.Waiting when waiting > 0:
                            // The yacht and its berth stay assigned through loading, sailing and recovery.
                            OpenContract(yacht, 1);
                            waiting--;
                            yacht.Phase = TransportPhase.Boarding;
                            yacht.Due = Tick + Seconds(2);
                            break;
                        case TransportPhase.Outbound when yacht.Reached(Tick):
                            channel.Release(yacht.Id, 0);
                            CorridorUses--;
                            yacht.Phase = TransportPhase.Travelling;
                            yacht.Due = Tick + Seconds(4);
                            break;
                        case TransportPhase.Inbound when yacht.Reached(Tick):
                            channel.Release(yacht.Id, 0);
                            CorridorUses--;
                            Settle(yacht, 10);
                            yacht.Phase = TransportPhase.Servicing;
                            yacht.Due = Tick + Seconds(Has(TransportUpgrade.Cadence) ? 2 : 7);
                            break;
                        case TransportPhase.Servicing when Tick >= yacht.Due:
                            yacht.Phase = TransportPhase.Waiting;
                            break;
                    }
                    if ((yacht.Phase == TransportPhase.Boarding || yacht.Phase == TransportPhase.Travelling) &&
                        Tick >= yacht.Due && (request == null || yacht.Due < request.Due))
                        request = yacht;
                }

                if (request == null || !channel.Reserve(request.Id, 0)) return;
                CorridorUses++;
                if (request.Phase == TransportPhase.Boarding)
                    request.Move(Tick, TransportPhase.Outbound, ("chenal", Seconds(2)), ($"large-{request.Id}", Seconds(3)));
                else
                    request.Move(Tick, TransportPhase.Inbound, ("chenal", Seconds(3)), ($"ponton-{request.Id}", Seconds(2)));
            }
        }

        sealed class Rail : TransportPrototype
        {
            const int West = 0, East = 1, WestJunction = 4, FirstTrack = 6;
            readonly Reservations railway = new Reservations(8);
            readonly int[] waiting = new int[2];
            int nextGroup = 1;

            public Rail() : base("ferroviaire", "Chemin de fer")
            {
                SetOnPlatform(AddVehicle(Platform(0)), 0);
                SetOnPlatform(AddVehicle(Platform(2)), 2);
            }

            public override int Waiting => waiting[West] + waiting[East];
            protected override string TransportLabel(TransportUpgrade upgrade) => upgrade == TransportUpgrade.Capacity ? "Doubler la voie" : "Embarquement rapide";
            static string Side(int index) => index == West ? "ouest" : "est";
            static string Platform(int index) => $"gare-{Side(index / 2)}-{1 + index % 2}";
            static string TrackEnd(int direction, int track) => $"voie-{Side(direction)}-{track + 1}";

            void SetOnPlatform(Vehicle train, int platform)
            {
                if (!railway.Reserve(train.Id, platform)) throw new InvalidOperationException("Quai déjà occupé");
                train.Position = platform;
            }

            protected override void Advance()
            {
                if (Tick >= nextGroup)
                {
                    waiting[West] += Admit(3, 24 - waiting[West]);
                    waiting[East] += Admit(3, 24 - waiting[East]);
                    nextGroup = Tick + Seconds(4);
                }

                foreach (Vehicle train in Vehicles)
                {
                    int origin = train.Position / 2, destination = 1 - origin;
                    switch (train.Phase)
                    {
                        case TransportPhase.Outbound when train.Reached(Tick):
                            railway.Release(train.Id, train.Position);
                            railway.Release(train.Id, WestJunction + origin);
                            train.Move(Tick, TransportPhase.Travelling, (TrackEnd(destination, train.Track), Seconds(5)));
                            break;
                        case TransportPhase.Travelling when train.Reached(Tick) && railway.Reserve(train.Id, WestJunction + destination):
                            train.Move(Tick, TransportPhase.Inbound, (Platform(train.Destination), Seconds(2)));
                            break;
                        case TransportPhase.Inbound when train.Reached(Tick):
                            railway.Release(train.Id, WestJunction + destination);
                            railway.Release(train.Id, FirstTrack + train.Track);
                            CorridorUses--;
                            train.Position = train.Destination;
                            Settle(train, 3, perPassenger: true);
                            train.Phase = TransportPhase.Waiting;
                            train.Due = Tick + Seconds(Has(TransportUpgrade.Cadence) ? 2 : 6);
                            break;
                    }
                }

                // Preserve waiting order after a busy junction. Assign tracks by direction once the second track is ready.
                Vehicle first = Vehicles[0], second = Vehicles[1];
                if (second.Due < first.Due) (first, second) = (second, first);
                Dispatch(first);
                Dispatch(second);
            }

            void Dispatch(Vehicle train)
            {
                int origin = train.Position / 2, destination = 1 - origin;
                if (train.Phase != TransportPhase.Waiting || Tick < train.Due || waiting[origin] == 0) return;
                int track = origin == East && Has(TransportUpgrade.Capacity) ? 1 : 0;
                for (int platform = destination * 2; platform < destination * 2 + 2; platform++)
                {
                    if (!railway.Reserve(train.Id, FirstTrack + track, WestJunction + origin, platform)) continue;
                    train.Track = track;
                    train.Destination = platform;
                    train.Direction = origin == West ? 1 : -1;
                    int boardingLimit = Has(TransportUpgrade.Cadence) ? 6 : 4;
                    int passengers = Math.Min(boardingLimit, waiting[origin]);
                    waiting[origin] -= passengers;
                    OpenContract(train, passengers);
                    CorridorUses++;
                    train.Move(Tick, TransportPhase.Outbound, (TrackEnd(origin, track), Seconds(2)));
                    return;
                }
            }
        }

        sealed class Airport : TransportPrototype
        {
            const int Runway = 2;
            readonly Reservations terminal = new Reservations(3);
            int waiting, nextFlight = 1;

            public Airport() : base("aeroport", "Aéroport") { }

            public override int Waiting => waiting;
            protected override string TransportLabel(TransportUpgrade upgrade) => upgrade == TransportUpgrade.Capacity ? "Seconde porte" : "Équipe au sol";

            protected override void Advance()
            {
                if (Tick >= nextFlight)
                {
                    waiting += Admit(1, 24 - waiting);
                    nextFlight = Tick + Seconds(4);
                }

                Vehicle ready = null;
                for (int i = Vehicles.Count - 1; i >= 0; i--)
                {
                    Vehicle plane = Vehicles[i];
                    if (plane.Phase == TransportPhase.Inbound && plane.Reached(Tick))
                    {
                        terminal.Release(plane.Id, Runway);
                        CorridorUses--;
                        plane.Phase = TransportPhase.Servicing;
                        plane.Due = Tick + Seconds(Has(TransportUpgrade.Cadence) ? 4 : 10);
                    }
                    else if (plane.Phase == TransportPhase.Takeoff && plane.Reached(Tick))
                    {
                        terminal.Release(plane.Id, Runway);
                        terminal.Release(plane.Id, plane.Position);
                        CorridorUses--;
                        Settle(plane, 12);
                        Vehicles.RemoveAt(i);
                        continue;
                    }
                    if (plane.Phase == TransportPhase.Servicing && Tick >= plane.Due &&
                        (ready == null || plane.Due < ready.Due))
                        ready = plane;
                }

                if (ready != null && terminal.Reserve(ready.Id, Runway))
                {
                    CorridorUses++;
                    ready.Move(Tick, TransportPhase.Takeoff, ("bretelle", Seconds(2)), ("seuil-piste", Seconds(2)), ("envol", Seconds(2)));
                    return;
                }

                if (waiting == 0 || CorridorUses != 0) return;
                int gates = Has(TransportUpgrade.Capacity) ? 2 : 1;
                for (int gate = 0; gate < gates; gate++)
                {
                    // A plane still at a gate may be ready for take-off. Keep that gate reserved until the departure clears it.
                    if (!terminal.IsFree(gate)) continue;
                    Vehicle arrival = AddVehicle("approche");
                    if (!terminal.Reserve(arrival.Id, gate, Runway)) throw new InvalidOperationException("Arrivée sans réservation");
                    CorridorUses++;
                    arrival.Position = gate;
                    waiting--;
                    OpenContract(arrival, 1);
                    arrival.Move(Tick, TransportPhase.Inbound, ("seuil-piste", Seconds(2)), ("bretelle", Seconds(2)), ($"poste-{gate + 1}", Seconds(2)));
                    return;
                }
            }

        }
    }
}
