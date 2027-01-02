using System;
using System.Collections.Generic;

namespace Snowlift
{
    // Les liens entre voyageurs, véhicules et sièges sont tous des identifiants.
    [Serializable]
    public sealed class StationSave
    {
        public const int CurrentVersion = 20;
        internal const int SeparateProjectsVersion = 19;
        internal const int Alpine19ActivityCount = 8;
        public Tycoon.Commerce.GuestWallet wallet = new Tycoon.Commerce.GuestWallet();
        // Les largeurs historiques des matrices de service ne changent pas.
        public ActivityState luge = new ActivityState();
        public ActivityState park = new ActivityState();
        public ActivityState sorbiers = new ActivityState { isSorbiers = true };
        public SorbiersFleet fleet = new SorbiersFleet();
        public LessonState lessons = new LessonState();
        public PoolState pool = new PoolState();
        internal const int ServiceCount = 22;
        // Independent purchases: do not grow the twelve historical level matrices.
        public MountainProject pisteurs, spruceTow;

        [Serializable]
        public struct MountainProject
        {
            public int paid, active, duration;
            public long end;

            internal MountainProject Complete() => new MountainProject { paid = paid, active = paid, duration = duration };
        }
        internal static ActivityState[] NewSurface()=>new[]{new ActivityState{surface=true},new ActivityState{surface=true},new ActivityState{surface=true}};
        public ActivityState[] surface=NewSurface();
        internal ActivityState[] CopySurface()
        {
            if(version<12 || surface==null)return NewSurface();
            return Array.ConvertAll(surface,a=>{var copy=a.Copy();copy.surface=true;return copy;});
        }
        internal const int Facilities = 12, Queues = 6 + StationLayout.GateCount,
            AxisWidth = Facilities + StationLayout.GateCount - 1;
        internal const int AxisSlots = AxisWidth * 4;
        public int version = CurrentVersion;
        public long linkClock;
        public int extraRuns;
        public long tick, coins, spent, earned, lastUtc, observedTicks;
        public long bonusThrough, bonusOfferUntil, bonusPeakCents;
        public int bonusLength;
        // Les clés en pièces de la v1 restent lisibles. Le moteur n'opère qu'en centimes.
        public int coinFraction, spentFraction, earnedFraction;
        public long coinsCents
        {
            get => checked(100 * coins + coinFraction);
            set { coins = value / 100; coinFraction = (int)(value % 100); }
        }
        public long spentCents
        {
            get => checked(100 * spent + spentFraction);
            set { spent = value / 100; spentFraction = (int)(value % 100); }
        }
        public long earnedCents
        {
            get => checked(100 * earned + earnedFraction);
            set { earned = value / 100; earnedFraction = (int)(value % 100); }
        }
        public long sequence, nextCommand, lastProcessed, nextQueue, nextArrival;
        public int nextId = 1, rng, appearanceRng, routeRng;
        public bool unlimited, arrivals = true, departures = true, preferExit;
        // Exclusive to a real new career; absent in earlier saves and deterministic scenarios.
        public bool gradualCareer;
        public int admitted, rentals, arrived, departed, refused, directedRental, directedSlopes;
        public int meals, groomers;
        [Serializable]
        public struct Regular
        {
            public int id, coat, visits;
            public float pace;
            public bool equipped;
        }
        public List<Regular> regulars=new List<Regular>();
        public int nextDeparture, directVisits;
        public int preferredTrail = -1, preferredParking;
        public int[] levels = { 1, 1, 1, 1, 1, 1, 0, 0, 0, 1, 1, 0 };
        public int[] active = { 1, 1, 1, 1, 1, 1, 0, 0, 0, 1, 1, 0 };
        public int[] durations = new int[Facilities], runs = new int[4], seasonRuns = new int[4];
        public long[] ends = new long[Facilities], waitTicks = new long[Queues];
        public int[] served = new int[Queues], increments = new int[AxisSlots];
        public int[] activityRanks = new int[ServiceCount - Facilities];
        public int[] serviceRemainders = new int[AxisWidth];
        public int stockLevel = 1, rentalRotation, legacySkiLimit;
        public Snowpack[] snow = Snowpack.NewSeason();
        public int[] installedBumps = new int[4], installedSlalom = new int[4];
        public bool firstSale, upgraded;
        public int guideAidStops, guideAidUsed;
        public List<Receipt> receipts = new List<Receipt>();
        public List<long> freeArrivals = new List<long>();
        public List<long> recentRefusals = new List<long>();
        public List<StationSimulation.Car> cars = new List<StationSimulation.Car>();
        public List<StationSimulation.Car> barrierCars = new List<StationSimulation.Car>();
        public int[] armTicks = new int[2];
        public int garageArm;
        public StationSimulation.BusNetwork bus = new StationSimulation.BusNetwork();
        public List<StationSimulation.Visitor> visitors = new List<StationSimulation.Visitor>();
        public List<StationSimulation.Chair> chairs = new List<StationSimulation.Chair>();
        public Line[] lines = { new Line(), new Line(), new Line() };

        [Serializable]
        public struct Receipt
        {
            public long tick, amount;
            public int fraction;
            public bool doubled, busFare;
            // Une clé nulle indique une vente d'une ancienne version sans détail par service.
            public int serviceKey, unit;
            public long amountCents
            {
                get => checked(amount * 100 + fraction);
                set { amount = value / 100; fraction = (int)(value % 100); }
            }
        }

        [Serializable]
        public sealed class Line
        {
            public double phase;
            public float speed = 1, startSpeed = 1, targetSpeed = 1;
            public long rampStart;
            public int boardings, seatsOffered;
            internal Line Copy() => (Line)MemberwiseClone();
        }

        internal StationSave UpgradeFromV1()
        {
            var old = (StationSave)MemberwiseClone();
            old.increments = new int[AxisSlots];
            old.serviceRemainders = new int[AxisWidth];
            var c = old.Copy();
            Array.Resize(ref c.levels, Facilities);
            Array.Resize(ref c.active, Facilities);
            Array.Resize(ref c.durations, Facilities);
            Array.Resize(ref c.ends, Facilities);
            Array.Resize(ref c.served, Queues);
            Array.Resize(ref c.waitTicks, Queues);
            c.levels[(int)Facility.School] = c.active[(int)Facility.School] = 1;
            c.coinFraction = c.earnedFraction = c.spentFraction = 0;
            c.version = 2;
            foreach (var g in c.visitors)
            {
                g.price = checked(g.price * 100);
                g.bumpsLevel = g.slalomLevel = 1;
            }
            return c;
        }

        // Jusqu'en v8 les trois guichets supplémentaires suivaient l'école.
        // Insérer une case dans chaque axe sans déplacer les achats d'un poste à l'autre.
        internal StationSave AddRestaurant()
        {
            var c = (StationSave)MemberwiseClone();
            Array.Resize(ref c.levels, Facilities);
            Array.Resize(ref c.active, Facilities);
            Array.Resize(ref c.durations, Facilities);
            Array.Resize(ref c.ends, Facilities);
            const int split = (int)Facility.Restaurant;
            int[] Expand(int[] source, int rows)
            {
                var result = new int[AxisWidth * rows];
                for (int i = 0; i < rows; ++i)
                {
                    int old = i * 14, next = i * AxisWidth;
                    Array.Copy(source, old, result, next, split);
                    Array.Copy(source, old + split, result, next + split + 1, 3);
                }
                return result;
            }
            c.increments = Expand(increments, 4);
            c.serviceRemainders = Expand(serviceRemainders, 1);
            return c;
        }

        internal StationSave WithoutUnusedExtension()
        {
            if (levels.Length != 13 || active?.Length != 13 || durations?.Length != 13 || ends?.Length != 13 ||
                levels[12] != 0 || active[12] != 0 || durations[12] != 0 || ends[12] != 0 ||
                increments?.Length != 64 || serviceRemainders?.Length != 16 || serviceRemainders[12] != 0 ||
                visitors == null || visitors.Exists(v => v == null || v.loop != LoopPhase.None))
                throw new System.IO.InvalidDataException("Partie spécifique aux Épicéas");
            var c = (StationSave)MemberwiseClone();
            Array.Resize(ref c.levels, Facilities);
            Array.Resize(ref c.active, Facilities);
            Array.Resize(ref c.durations, Facilities);
            Array.Resize(ref c.ends, Facilities);
            // Les guichets auxiliaires se trouvaient après les treize services.
            c.increments = new int[60];
            for (int row = 0; row < 4; row++)
            {
                if (increments[row * 16 + 12] != 0)
                    throw new System.IO.InvalidDataException("Amélioration spécifique aux Épicéas");
                Array.Copy(increments, row * 16, c.increments, row * 15, 12);
                Array.Copy(increments, row * 16 + 13, c.increments, row * 15 + 12, 3);
            }
            c.serviceRemainders = new int[15];
            Array.Copy(serviceRemainders, c.serviceRemainders, 12);
            Array.Copy(serviceRemainders, 13, c.serviceRemainders, 12, 3);
            return c;
        }

        // En v9-v12 chaque axe contenait 12 services et 3 guichets supplémentaires.
        internal StationSave AddFifthGate()
        {
            var c = (StationSave)MemberwiseClone();
            Array.Resize(ref c.served, Queues);
            Array.Resize(ref c.waitTicks, Queues);
            if (increments?.Length == 60 && serviceRemainders?.Length == 15)
            {
                c.increments = new int[AxisSlots];
                for (int row = 0; row < 4; row++)
                    Array.Copy(increments, row * 15, c.increments, row * AxisWidth, 15);
                Array.Resize(ref c.serviceRemainders, AxisWidth);
            }
            return c;
        }

        internal StationSave WithActivityRanks(bool alpine19)
        {
            var copy = (StationSave)MemberwiseClone();
            copy.activityRanks = new int[ServiceCount - Facilities];
            if (alpine19) Array.Copy(activityRanks, copy.activityRanks, Alpine19ActivityCount);
            return copy;
        }

        internal StationSave Copy()
        {
            var c = (StationSave)MemberwiseClone();
            c.wallet = wallet?.Copy();
            c.regulars=regulars==null?new List<Regular>():new List<Regular>(regulars);
            c.lessons = lessons?.Copy() ?? new LessonState();
            c.pool = pool?.Copy() ?? new PoolState();
            c.surface = CopySurface();
            c.park = park?.Copy() ?? new ActivityState();
            c.sorbiers = sorbiers?.Copy() ?? new ActivityState();
            c.sorbiers.isSorbiers = true;
            c.fleet = fleet?.Copy() ?? new SorbiersFleet();
            c.luge = luge?.Copy() ?? new ActivityState();
            c.levels = (int[])levels.Clone(); c.active = (int[])active.Clone();
            c.increments = (int[])increments.Clone();
            c.activityRanks = (int[])activityRanks.Clone();
            c.serviceRemainders = (int[])serviceRemainders.Clone();
            c.snow = snow == null ? Snowpack.NewSeason() : Array.ConvertAll(snow, pack => pack?.Copy());
            c.installedBumps = installedBumps == null ? new int[4] : (int[])installedBumps.Clone();
            c.installedSlalom = installedSlalom == null ? new int[4] : (int[])installedSlalom.Clone();
            c.durations = (int[])durations.Clone(); c.ends = (long[])ends.Clone();
            c.runs = (int[])runs.Clone(); c.seasonRuns = (int[])seasonRuns.Clone();
            c.waitTicks = (long[])waitTicks.Clone(); c.served = (int[])served.Clone();
            c.receipts = new List<Receipt>(receipts);
            c.freeArrivals=freeArrivals==null?new List<long>():new List<long>(freeArrivals);
            c.recentRefusals=recentRefusals==null?new List<long>():new List<long>(recentRefusals);
            c.cars = cars.ConvertAll(item => item.Copy());
            c.barrierCars = barrierCars?.ConvertAll(item => item.Copy()) ?? new List<StationSimulation.Car>();
            c.armTicks = armTicks == null ? new int[2] : (int[])armTicks.Clone();
            c.bus = bus?.Copy() ?? new StationSimulation.BusNetwork();
            c.visitors = visitors.ConvertAll(item => item.Copy());
            c.chairs = chairs.ConvertAll(item => item.Copy());
            c.lines = Array.ConvertAll(lines, item => item.Copy());
            return c;
        }
    }
}
