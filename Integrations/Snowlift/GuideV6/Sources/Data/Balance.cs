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
        public const int UpgradeLimit = 400;
        public int arrivalDelay = 84;
        public const int ParkingLevels = 10;
        public int[] parking = { 8, 12, 16, 24, 32, 40, 48, 56, 64, StationLayout.MaxSlots };
        public int[] parkingPrice = { 150, 900, 4000, 18000, 75000, 300000, 1200000, 4800000, 19200000 };
        public int[] parkingTicks = { 42, 48, 63, 63, 108, 78, 78, 78, 78 };
        public const int BusStopTicks = 90;
        public int busStopPrice = 2000;
        public int[] schoolBusPrice = { 1500, 2500, 5000, 10000, 20000 };
        public int[] shuttlePrice = { 2000, 6000, 18000, 50000 };
        public int[] busRatePrice = { 1500, 5000, 15000, 45000 };
        public int[] busSeconds = { 100, 85, 70, 55, 40 };
        public int[] ticketPrice = { 200, 3000, 20000, 100000 };
        public int[] restaurantPrice = { 4000, 6000, 25000 };
        public int[] waiterPrice = { 300, 1200, 5000, 20000 };
        public int[] menuPrice = { 600, 1500, 6000, 20000 };
        public int[] rentalPrice = { 300, 4000, 18000 };
        public int[] stockPrice = { 80, 600, 3000, 12000 };
        public int[] skiStock = { 12, 16, 20, 26, 32 };
        public int[] boardStock = { 0, 2, 4, 8, 12 };
        public int boardExtraCents = 300;
        public int[] orangePrice = { 3000, 15000 };
        public int[] violetPrice = { 6000, 25000 };
        public int[] ticketIncome = { 20, 20, 20, 20, 20 };
        public int[] ticketDuration = { 120, 120, 120, 90, 90 };
        public int[] rentalIncome = { 12, 15, 25, 40 };
        public int[] rentalDuration = { 330, 330, 240, 240 };
        public int[] trailPrice = { 0, 1500, 25000, 250000 };
        public int[] trailIncome = { 4, 20, 42, 72 };
        public int[] trailWeight = { 2, 4, 3, 2 };
        public int[] liftCount = { 6, 5, 6 };
        public int[] liftInterval = { 390, 330, 420 };

        public static int MaxLevel(Facility f) => f switch
        {
            Facility.Parking => ParkingLevels, Facility.Tickets => StationLayout.GateCount, Facility.Rental => 4,
            Facility.Turquoise => 400, Facility.Orange => 3, Facility.Violet => 3,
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
            if (IsSeparateProject(f)) return axis == UpgradeAxis.Primary ? 1 : 0;
            if ((uint)f > (uint)Facility.Restaurant) return 0;
            if (f == Facility.Restaurant)
                return axis == UpgradeAxis.Primary ? MaxLevel(f) :
                    axis == UpgradeAxis.Speed || axis == UpgradeAxis.Fare ? 5 : 0;
            if (axis == UpgradeAxis.GroomFleet) return f == Facility.School ? 4 : 0;
            if (IsGrooming(axis)) return !IsTrail(f) ? 0 : axis == UpgradeAxis.GroomSpeed ? 5 : 3;
            if (axis == UpgradeAxis.Primary) return MaxLevel(f);
            if (axis == UpgradeAxis.Stock) return f == Facility.Rental ? 5 : 0;
            if (IsBusAxis(axis)) return f != Facility.Parking ? 0 : axis == UpgradeAxis.BusStop ? 1 : 5;
            if (f == Facility.Season) return 0;
            if (axis == UpgradeAxis.Fare) return UpgradeLimit;
            if (axis == UpgradeAxis.Speed) return IsTrail(f) ? 0 : UpgradeLimit;
            return IsTrail(f) && (axis == UpgradeAxis.Bumps || axis == UpgradeAxis.Slalom)
                ? UpgradeLimit : 0;
        }

        public static int NextMilestone(int level) =>
            level < 25 ? 25 : level < 50 ? 50 : level < 75 ? 75 : level < 100 ? 100 :
            level < 200 ? 200 : level < 300 ? 300 : UpgradeLimit;

        static (double start, double rate) Rate(Facility f, UpgradeAxis axis)
        {
            if (axis == UpgradeAxis.Bumps || axis == UpgradeAxis.Slalom) return f switch
            {
                Facility.School => (6, .10), Facility.Blue => (30, .20),
                Facility.Red => (60, .40), _ => (110, .60)
            };
            return f switch
            {
                Facility.Tickets => (20, .25), Facility.Rental => (12, .20),
                Facility.Turquoise => (10, .12),
                Facility.Orange or Facility.Violet => (20, .12),
                Facility.School => (4, .15), Facility.Blue => (20, .30),
                Facility.Red => (42, .60), _ => (72, .90)
            };
        }

        public static bool SeatMilestone(Facility f, UpgradeAxis axis, int level) =>
            f == Facility.Turquoise && axis == UpgradeAxis.Primary &&
            (level == 99 || level == 199 || level == 299);

        static int Nice(double c)
        {
            if (c < 2000) return (int)Math.Round(c / 10) * 10;
            double m = Math.Pow(10, Math.Floor(Math.Log10(c)) - 1);
            return checked((int)(Math.Round(c / m / .5) * .5 * m));
        }

        // Les sommes préfixées évitent de recalculer la puissance et les
        // arrondis à chaque image. Un gros palier remplace un seul achat.
        static readonly int[,,] totals = MakeTotals();
        static int[,,] MakeTotals()
        {
            var result = new int[StationSave.Facilities, (int)UpgradeAxis.Slalom + 1, UpgradeLimit + 1];
            for (int i = 0; i < result.GetLength(0); i++)
            for (int j = 0; j < result.GetLength(1); j++)
            {
                var f = (Facility)i;
                var axis = (UpgradeAxis)j;
                if (MaxLevel(f, axis) != UpgradeLimit) continue;
                var (start, rate) = Rate(f, axis);
                int points = 0;
                for (int n = 1; n < UpgradeLimit; n++)
                {
                    if (n > 1) points += n <= 25 ? 1 : n <= 50 ? 2 : n <= 75 ? 3 :
                        n <= 100 ? 4 : n <= 200 ? 5 : n <= 300 ? 7 : 10;
                    double x = n - 1;
                    double passages = Math.Min(60, 2 + .08 * x + .0015 * x * x);
                    double coins = f == Facility.Parking
                        ? 6 * Math.Pow(1.02, x)
                        : passages * (start + rate * points);
                    int price = SeatMilestone(f, axis, n)
                        ? n == 99 ? 3000000 : n == 199 ? 30000000 : 200000000
                        : Nice(100 * coins);
                    result[i, j, n + 1] = checked(result[i, j, n] + price);
                }
            }
            return result;
        }

        public static int StepCostCents(Facility f, UpgradeAxis axis, int level) =>
            level >= 1 && level < UpgradeLimit ? RangeCostCents(f, axis, level, level + 1) : 0;

        public static int RangeCostCents(Facility f, UpgradeAxis axis, int level, int goal)
        {
            if ((uint)f >= StationSave.Facilities || (uint)axis > (uint)UpgradeAxis.Slalom ||
                level < 1 || level >= goal || goal > UpgradeLimit) return 0;
            return totals[(int)f, (int)axis, goal] - totals[(int)f, (int)axis, level];
        }

        public int Price(Facility f, int current) => PriceCents(f, UpgradeAxis.Primary, current) / 100;

        static readonly int[] lessonPrices = {6000,250,350,450,600,1200,1600,2000,2500,3000,4000,6500};
        static readonly int[] pupilPrices = {0,200,300,450,800};
        static readonly int[] coachPrices = {0,1200,4000};
        internal static readonly int[][] SledPrices = {
            new[] {10000,5000,10000}, new[] {600,800,1000,1200}, new[] {1200,1400,1600,1800},
            new[] {3600}, new[] {1800,3200}
        };
        internal static readonly int[][] ParkPrices = {
            new[] {55000,19500,42000}, new[] {2400,2700,3000,3600}, new[] {2400,3000,3600,4200},
            new[] {6600}, new[] {1500,1950}, new[] {1800,4800,12000}
        };
        // Le tarif s'applique au niveau suivant le niveau actuellement payé.
        public int PriceCents(Facility f, UpgradeAxis axis, int current)
        {
            if (current >= MaxLevel(f, axis)) return 0;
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
                    axis == UpgradeAxis.Speed ? waiterPrice[current - 1] : menuPrice[current - 1]);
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
            if (axis != UpgradeAxis.Primary || f == Facility.Turquoise) return StepCostCents(f, axis, current);
            int whole = f switch
            {
                Facility.Parking => parkingPrice[current - 1],
                Facility.Tickets => ticketPrice[current - 1],
                Facility.Rental => rentalPrice[current - 1],
                Facility.Orange => orangePrice[current - 1],
                Facility.Violet => violetPrice[current - 1],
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

        public static int Variant(int lift, int level) =>
            lift == 0 ? Math.Max(1, level / 100 * 100) : level;

        public static int VisualLevel(int lift, int level) =>
            lift != 0 || level >= 100 ? Variant(lift, level) : Math.Max(1, level / 25 * 25);

        public static int VisualIndex(int lift, int level) => lift != 0 ? level - 1 :
            level < 100 ? level / 25 : 3 + level / 100;

        public static int Seats(int lift, int variant)
        {
            if (lift == 2) return 2 + variant * 2;
            if (lift == 1) return 1 + variant;
            return variant >= 300 ? 6 : variant >= 200 ? 4 : variant >= 100 ? 3 : 2;
        }

        public static float Speed(int lift, int level)
        {
            if (lift != 0) return 1f + .2f * (level - 1f) / (UpgradeLimit - 1);
            return 1f + .15f * (level <= 100 ? (level - 1f) / 99f : level / 100f);
        }
    }
}
