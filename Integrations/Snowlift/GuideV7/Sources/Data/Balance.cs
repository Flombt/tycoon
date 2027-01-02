using System;

namespace Snowlift
{
    // Les durées de jeu sont toujours en ticks. Le maintien de l'interface reste en temps réel.
    [Serializable]
    public sealed class Balance
    {
        public const int Hz = 30;
        public const int LiftQueueSize = 12;
        public const int DeskQueueSize = 6;
        public const int SpeedRamp = 36;
        public const int OpenTrail = 24;
        public const int PisteursPrice = 500, SpruceTowPrice = 3000;
        public const int PisteursTicks = 42, SpruceTowTicks = 90;
        public const int BoardingTicks = 27;
        public const int UnloadingTicks = 22;
        public const long OpeningFunds = 20; // Historic scenarios and season renewal.
        public const long CareerOpeningFunds = 100;
        public const int ParkingInitial = 8;
        public const int UpgradeLimit = AlpineEconomy.Limit;
        public int arrivalDelay = 84;
        public const int ParkingLevels = 10;
        public int[] parking = { 8, 12, 16, 24, 32, 40, 48, 56, 64, StationLayout.MaxSlots };
        public int[] parkingPrice = { 490, 1800, 6200, 15500, 35000, 71000, 139000, 243000, 398000 };
        public int[] parkingTicks = { 42, 48, 63, 63, 108, 78, 78, 78, 78 };
        public const int BusStopTicks = 90;
        public int busStopPrice = 3650;
        public int[] schoolBusPrice = { 2350, 5900, 14800, 35400, 80600 };
        public int[] shuttlePrice = { 3250, 11200, 30200, 82500 };
        public int[] busRatePrice = { 2750, 8900, 24200, 61500 };
        public int[] busSeconds = { 100, 85, 70, 55, 40 };
        public int[] ticketPrice = { 740, 4100, 16800, 68000 };
        public int[] restaurantPrice = { 2380, 9400, 34500 };
        public int[] waiterPrice = { 890, 2590, 9200, 29500 };
        public int[] rentalPrice = { 610, 3700, 15900 };
        public int[] stockPrice = { 325, 1420, 5600, 19600 };
        public int[] skiStock = { 12, 16, 20, 26, 32 };
        public int[] boardStock = { 0, 2, 4, 8, 12 };
        public int boardExtraCents = 300;
        public int[] ticketIncome = { 12, 12, 12, 12, 12 };
        public int[] ticketDuration = { 120, 120, 120, 90, 90 };
        public int[] rentalIncome = { 7, 9, 14, 21 };
        public int[] rentalDuration = { 330, 330, 240, 240 };
        public int[] trailPrice = { 0, 1840, 14100, 48600 };
        public int[] trailIncome = { 3, 14, 28, 54 };
        public int[] trailWeight = { 2, 4, 3, 2 };
        public int[] liftCount = { 6, 5, 6 };
        public int[] liftInterval = { 390, 330, 420 };

        public static int MaxLevel(Facility f) => f switch
        {
            Facility.Parking => ParkingLevels, Facility.Tickets => StationLayout.GateCount, Facility.Rental => 4,
            Facility.Turquoise => 7, Facility.Orange => 7, Facility.Violet => 3,
            Facility.Carpet or Facility.Rope or Facility.Tow => 5,
            Facility.Pool => 5, Facility.Lessons => 12, Facility.Luge or Facility.Snowpark => 3, Facility.Restaurant => 3, Facility.Season => 2, _ => 1
        };

        public static bool IsSeparateProject(Facility f) => f == Facility.Pisteurs || f == Facility.SpruceTow;
        public static bool IsActivity(Facility f) => f == Facility.Luge || f == Facility.Snowpark || f == Facility.Sorbiers || SurfaceLine.Is(f);
        public static bool IsTrail(Facility f) => f == Facility.School || f >= Facility.Blue && f <= Facility.Black;
        public static bool IsLift(Facility f) => f >= Facility.Turquoise && f <= Facility.Violet;
        public static bool IsGrooming(UpgradeAxis axis) => axis == UpgradeAxis.GroomSpeed || axis == UpgradeAxis.GroomWidth;
        public static bool IsBusAxis(UpgradeAxis axis) => axis >= UpgradeAxis.BusStop && axis <= UpgradeAxis.BusRate;

        public static int MaxLevel(Facility f, UpgradeAxis axis)
        {
            if ((uint)f >= StationSave.ServiceCount) return 0;
            if (IsSeparateProject(f)) return axis == UpgradeAxis.Primary ? 1 : 0;
            if (axis == UpgradeAxis.Fare) return f == Facility.Season ? 0 : UpgradeLimit;
            if (axis == UpgradeAxis.CabinFare) return 0; // retained only as a legacy archive key
            if (SurfaceLine.Is(f)) return axis is UpgradeAxis.Primary or UpgradeAxis.Line ? 5 : 0;
            if (f == Facility.Pool) return PoolState.Max(axis);
            if (f==Facility.Sorbiers) return SorbiersLine.Max(axis);
            if (f == Facility.Lessons) return axis switch
            {
                UpgradeAxis.Primary => MaxLevel(f), UpgradeAxis.Pupils => 5, UpgradeAxis.Coaches => 3, _ => 0
            };
            if (IsActivity(f)) return axis switch
            {
                UpgradeAxis.Primary or UpgradeAxis.Ride => 3,
                UpgradeAxis.Stands when f == Facility.Snowpark => 3,
                UpgradeAxis.Line or UpgradeAxis.Speed => 5,
                UpgradeAxis.SecondDesk => 1, _ => 0
            };
            if ((uint)f > (uint)Facility.Restaurant) return 0;
            if (f == Facility.Restaurant)
                return axis == UpgradeAxis.Primary ? MaxLevel(f) :
                    axis == UpgradeAxis.Speed ? 5 : 0;
            if (axis == UpgradeAxis.GroomFleet) return f == Facility.School ? 4 : 0;
            if (IsGrooming(axis)) return !IsTrail(f) ? 0 : axis == UpgradeAxis.GroomSpeed ? 5 : 3;
            if (axis == UpgradeAxis.Primary) return MaxLevel(f);
            if (axis == UpgradeAxis.Stock) return f == Facility.Rental ? 5 : 0;
            if (IsBusAxis(axis)) return f != Facility.Parking ? 0 : axis == UpgradeAxis.BusStop ? 1 : 5;
            if (f == Facility.Season) return 0;
            if (axis == UpgradeAxis.Speed) return IsTrail(f) ? 0 : AlpineEconomy.SpeedLimit;
            return IsTrail(f) && (axis == UpgradeAxis.Bumps || axis == UpgradeAxis.Slalom)
                ? AlpineEconomy.MarkerLimit : 0;
        }

        public static int NextMilestone(int level) => AlpineEconomy.Next(level);
        public static bool SeatMilestone(Facility f, UpgradeAxis axis, int level) =>
            AlpineEconomy.Required(f, axis, level) != 0;

        public static int StepCostCents(Facility f, UpgradeAxis axis, int level) =>
            AlpineEconomy.ContinuousPrice(f, axis, level);

        public static long TotalCents(Facility f, UpgradeAxis axis, int level, int goal)
        {
            if (level < 1 || goal > MaxLevel(f,axis)) return 0;
            long total = 0;
            for (int n=level; n<goal; n++) total = checked(total + StepCostCents(f,axis,n));
            return total;
        }
        public static long RangeCostCents(Facility f, UpgradeAxis axis, int level, int goal) =>
            TotalCents(f,axis,level,goal);

        public int Price(Facility f, int current) => PriceCents(f, UpgradeAxis.Primary, current) / 100;

        static readonly int[] lessonPrices = {1580,460,680,940,1390,1980,2760,3950,5200,7400,10800,15200};
        static readonly int[] pupilPrices = {0,920,2150,4650,9600};
        static readonly int[] coachPrices = {0,3200,13600};
        internal static readonly int[][] SledPrices = {
            new[] {4160,8600,18700}, new[] {680,1260,2270,3920}, new[] {1530,3220,6500,12100},
            new[] {3600}, new[] {1800,3200}
        };
        internal static readonly int[][] ParkPrices = {
            new[] {22800,46800,98600}, new[] {3470,6200,10600,18700}, new[] {5560,12400,26800,52500},
            new[] {6600}, new[] {1500,1950}, new[] {1800,4800,12000}
        };
        // Le tarif s'applique au niveau suivant le niveau actuellement payé.
        public int PriceCents(Facility f, UpgradeAxis axis, int current)
        {
            if (current < 0 || current >= MaxLevel(f, axis)) return 0;
            if (current == 0 && axis != UpgradeAxis.SecondDesk && axis != UpgradeAxis.Stands &&
                axis != UpgradeAxis.SchoolBus && axis != UpgradeAxis.BusStop &&
                (axis != UpgradeAxis.Primary || f <= Facility.Violet || f == Facility.School))
                return 0;
            if (axis == UpgradeAxis.Fare || IsLift(f) || axis == UpgradeAxis.Bumps || axis == UpgradeAxis.Slalom)
                return StepCostCents(f,axis,current);
            if (f == Facility.Pool) return checked(100 * PoolState.Price(axis, current));
            if (f == Facility.Lessons)
                return 100 * (axis == UpgradeAxis.Primary ? lessonPrices : axis == UpgradeAxis.Pupils ? pupilPrices : coachPrices)[current];
            if (SurfaceLine.Is(f))
            {
                var next=SurfaceLine.Get(f,current+1);
                return 100*(axis==UpgradeAxis.Primary?next.cost:next.lineCost);
            }
            if (f==Facility.Sorbiers)return SorbiersLine.Price(axis,current)*100;
            if (IsActivity(f))
            {
                int row = ActivityState.Index(axis);
                int i = current - (axis is UpgradeAxis.Primary or UpgradeAxis.SecondDesk or UpgradeAxis.Stands ? 0 : 1);
                var prices = f == Facility.Luge ? SledPrices : ParkPrices;
                return i < 0 ? 0 : checked(prices[row][i] * 100);
            }
            if (f == Facility.Restaurant)
                return 100 * (axis == UpgradeAxis.Primary ? restaurantPrice[current] :
                    waiterPrice[current - 1]);
            if (axis == UpgradeAxis.GroomFleet) return current switch { 1 => 250000, 2 => 1000000, _ => 4000000 };
            if (axis == UpgradeAxis.GroomSpeed) return 20000 << (2 * (current - 1));
            if (axis == UpgradeAxis.GroomWidth) return 100 * (current == 1 ? 500 : 3000);
            if (IsBusAxis(axis))
            {
                if (f != Facility.Parking || current < 0) return 0;
                int cost = axis switch
                {
                    UpgradeAxis.BusStop => busStopPrice,
                    UpgradeAxis.SchoolBus => schoolBusPrice[current],
                    UpgradeAxis.Shuttle when current > 0 => shuttlePrice[current - 1],
                    UpgradeAxis.BusRate when current > 0 => busRatePrice[current - 1],
                    _ => 0
                };
                return checked(cost * 100);
            }
            if (axis == UpgradeAxis.Stock) return checked(stockPrice[current - 1] * 100);
            if (axis != UpgradeAxis.Primary) return StepCostCents(f, axis, current);
            int whole = f switch
            {
                Facility.Parking => parkingPrice[current - 1],
                Facility.Tickets => ticketPrice[current - 1],
                Facility.Rental => rentalPrice[current - 1],
                Facility.Blue => trailPrice[1], Facility.Red => trailPrice[2],
                Facility.Black => trailPrice[3], Facility.Pisteurs => PisteursPrice, Facility.SpruceTow => SpruceTowPrice, _ => 0
            };
            return checked(whole * 100);
        }

        public int BuildTicks(Facility f, int current) => f switch
        {
            Facility.Parking => parkingTicks[current - 1],
            Facility.Lessons => LessonState.WorkTicks, Facility.Tickets => 36, Facility.Rental => 42,
            Facility.Restaurant => current == 0 ? 75 : 42,
            Facility.Blue => OpenTrail, Facility.Red => OpenTrail, Facility.Black => OpenTrail, Facility.Pisteurs => PisteursTicks, Facility.SpruceTow => SpruceTowTicks,
            _ => 0
        };

        public static int Variant(int lift, int level) => level;
        public static int VisualLevel(int lift, int level) => level;
        public static int VisualIndex(int lift, int level) => level-1;
        public static int Seats(int lift, int variant) => lift==2 ? 2+2*variant : 1+variant;
        public static float Speed(int lift, int level) => AlpineEconomy.LiftSpeed(lift,level);
    }
}
