using System;

namespace Snowlift
{
    public sealed partial class StationSimulation
    {
        // Un emplacement par équipement, plus les trois guichets physiques supplémentaires.
        // Un entier égal à zéro désigne une amélioration encore au niveau initial.
        static int Subject(Facility f, int unit) => f == Facility.Tickets && unit != 0
            ? StationSave.Facilities + unit - 1 : (int)f;

        static int Index(Facility f, UpgradeAxis axis, int unit) =>
            ((int)axis - 1) * StationSave.AxisWidth + Subject(f, unit);

        static bool Supported(Facility f, UpgradeAxis axis, int unit) =>
            Balance.MaxLevel(f, axis) > 0 && (unit == 0 || f == Facility.Tickets && (uint)unit < StationLayout.GateCount);

        public int Level(Facility f, UpgradeAxis axis, int unit = 0)
        {
            if (!Supported(f, axis, unit)) return 0;
            if (axis == UpgradeAxis.Fare && (int)f >= StationSave.Facilities)
                return 1 + s.activityRanks[(int)f - StationSave.Facilities];
            if (f == Facility.Pool) return s.pool.Paid(axis);
            if (f == Facility.Lessons) return Lessons.Paid(axis);
            if (Balance.IsActivity(f)) return Activity(f).Paid(axis);
            if (axis == UpgradeAxis.GroomFleet) return GroomerCount;
            if (Balance.IsGrooming(axis))
            {
                var pack = Snow(0);
                return axis == UpgradeAxis.GroomSpeed ? pack.speed : pack.width;
            }
            if (axis == UpgradeAxis.Stock) return s.stockLevel;
            if (Balance.IsBusAxis(axis)) return BusLevel(axis);
            return axis == UpgradeAxis.Primary ? Level(f) : 1 + s.increments[Index(f, axis, unit)];
        }

        public int ActiveLevel(Facility f, UpgradeAxis axis, int unit = 0)
        {
            if (!Supported(f, axis, unit)) return 0;
            if (axis == UpgradeAxis.Fare) return Level(f,axis,unit);
            if (f == Facility.Pool) return s.pool.Current(axis);
            if (f == Facility.Lessons) return Lessons.Current(axis);
            if (Balance.IsActivity(f)) return Activity(f).Current(axis);
            if (axis == UpgradeAxis.BusStop) return BusStopReady ? 1 : 0;
            return axis == UpgradeAxis.Primary ? ActiveLevel(f) : Level(f, axis, unit);
        }

        public bool GateBuilt(int unit)
        {
            for (int i = 0; i < GateCount; i++)
                if (StationLayout.GateIndex(i) == unit) return true;
            return false;
        }

        // Les durées cibles sont rationnelles. La fraction d'un tick non consommée reprend
        // au prochain client du même guichet. Aucun échange de temps entre les postes.
        const int TimeScale = 10000;

        // The special opening cadence runs on completed arrivals, not on wall time or road speed.
        // Every generation (including barrier demand) and every rate preview uses the same base.
        int ParkingArrivalDelay(int primary)
        {
            if (!s.gradualCareer || s.arrived < 1 || s.arrived > 10) return balance.arrivalDelay;
            int seconds = s.arrived switch
            {
                1 => 5,
                2 => 27,
                3 => 29,
                4 or 5 or 6 => 31,
                7 => 30,
                8 => 12,
                9 => 8,
                _ => 5
            };
            // A completed parking expansion halves the remaining startup surcharge on future
            // arrivals. Speed upgrades still use the same historical rational multiplier below.
            int extra = Math.Max(0, seconds * Balance.Hz - balance.arrivalDelay);
            int expansionScale = 1 << Math.Min(10, Math.Max(0, primary - 1));
            return balance.arrivalDelay + extra / expansionScale;
        }

        int ScaledTime(Facility f, int speed, int primary)
        {
            int initial = f switch
            {
                Facility.Parking => ParkingArrivalDelay(primary),
                Facility.Tickets => balance.ticketDuration[0],
                Facility.Rental => balance.rentalDuration[primary - 1],
                _ => 0
            };
            return Math.Max(TimeScale, checked(initial * AlpineEconomy.ServiceScale(speed)));
        }

        double ServiceTime(Facility f, int speed, int primary) =>
            f > Facility.Rental ? 0 : ScaledTime(f, speed, primary) / (double)TimeScale;

        int NextDelay(Facility f, int unit = 0, bool board = false)
        {
            int index = Subject(f, unit);
            int raw = ScaledTime(f, Level(f, UpgradeAxis.Speed, unit), ActiveLevel(f));
            if (board) raw = checked((raw * 11 + 5) / 10);
            raw += s.serviceRemainders[index];
            s.serviceRemainders[index] = raw % TimeScale;
            return raw / TimeScale;
        }

        static int TrailIndex(Facility f) => f == Facility.School ? 0 : 1 + (int)f - (int)Facility.Blue;

        public static int ObstacleCount(int level) =>
            Math.Max(0, Math.Min(AlpineEconomy.MarkerLimit,level) - 1);

        public int BumpsCount(int trail) => s.installedBumps[trail];
        public int SlalomCount(int trail) => s.installedSlalom[trail];

        // Le tarif acheté est immédiat. Le terrain ne change sous aucun skieur.
        // Les numéros restent stables pour retrouver le premier emplacement libre après reprise.
        bool markersPending;
        const float MarkerMargin = 1.1f;

        bool PlaceMarkers(int trail, bool slalom)
        {
            int[] installed = slalom ? s.installedSlalom : s.installedBumps;
            var axis = slalom ? UpgradeAxis.Slalom : UpgradeAxis.Bumps;
            int target = ObstacleCount(Level(TrailFacility(trail), axis));
            while (installed[trail] < target)
            {
                float center = DomainLayout.MarkerDistance(trail, installed[trail], slalom);
                float reach = MarkerMargin + DomainLayout.MarkerInfluence(trail, slalom);
                foreach (var g in s.visitors)
                    if (g.IsSkiing && g.trail == trail && Math.Abs(g.slopeDistance - center) <= reach)
                        return false;
                var pack=Snow(trail);
                if(!slalom && pack.Working && !pack.HeadingOut && !pack.HeadingHome &&
                    Math.Abs(pack.Distance(trail)-center)<reach+1.5f)return false;
                installed[trail]++;
            }
            return true;
        }

        void InstallMarkers()
        {
            markersPending = false;
            for (int i = 0; i < 4; i++)
            {
                if (!PlaceMarkers(i, false)) markersPending = true;
                if (!PlaceMarkers(i, true)) markersPending = true;
            }
        }

        public static int Points(int level) => AlpineEconomy.Add(Facility.School,level);
        static int TrailBonus(int level, int installed) => 65 * installed;
        // Kept for historical passenger records. Empty seats never generate income.
        public static int SeatComfortCents(int n) => 0;
        static bool ValidComfort(int amount,int level) => amount == 0;

        int ArrivalCents(Facility trail, int comfortCents) =>
            SaleCents(trail, Level(trail, UpgradeAxis.Fare), ActiveLevel(trail),
                comfortCents: trail == Facility.Black ? 0 : comfortCents);

        public int PreviewArrivalCents(Facility trail, int placesLevel) =>
            Balance.IsTrail(trail) && placesLevel >= 1 && placesLevel <= Balance.UpgradeLimit
                ? ArrivalCents(trail, SeatComfortCents(placesLevel)) : 0;

        int SaleCents(Facility f, int fare, int primary, int bumps = 0, int slalom = 0, int comfortCents = 0)
        {
            int plus = AlpineEconomy.Add(f,fare);
            int value;
            if (Balance.IsTrail(f))
            {
                int trail = TrailIndex(f);
                value = balance.trailIncome[trail] * 100 + plus + comfortCents
                    + (bumps > 0 ? TrailBonus(bumps, ObstacleCount(bumps))
                        : TrailBonus(Level(f, UpgradeAxis.Bumps), BumpsCount(trail)))
                    + (slalom > 0 ? TrailBonus(slalom, ObstacleCount(slalom))
                        : TrailBonus(Level(f, UpgradeAxis.Slalom), SlalomCount(trail)));
            }
            else value = f switch
            {
                Facility.Restaurant => 1250 + plus,
                Facility.Parking => 30 + plus,
                Facility.Tickets => balance.ticketIncome[0] * 100 + plus,
                Facility.Rental => balance.rentalIncome[primary - 1] * 100 + plus,
                Facility.Turquoise => 110 + plus,
                Facility.Orange => 840 + plus,
                Facility.Violet => 1670 + plus,
                _ => 0
            };
            return SeasonCents(value);
        }

        int SeasonCents(int cents) => checked((cents * (Season + 1) + 1) / 2);

        public int BusFareCents(bool school, int level) => level < 1 || level > 5 ? 0 :
            SeasonCents((school ? 1500 : 1000) << (level - 1));

        public int FareCents(Facility f, int unit = 0) => Supported(f, UpgradeAxis.Fare, unit)
            ? PreviewFareCents(f,UpgradeAxis.Fare,unit,Level(f,UpgradeAxis.Fare,unit)) : 0;

        public int PreviewFareCents(Facility f, UpgradeAxis axis, int unit, int level)
        {
            if (!Supported(f, UpgradeAxis.Fare, unit) || !Supported(f, axis, unit)
                || level < 1 || level > Balance.MaxLevel(f, axis)) return 0;
            if ((int)f >= StationSave.Facilities)
            {
                int main = axis == UpgradeAxis.Primary ? level : ActiveLevel(f);
                if (main == 0) return 0;
                int next = axis == UpgradeAxis.Fare ? level : Level(f,UpgradeAxis.Fare);
                int cents;
                if (f==Facility.Pool) cents = PoolState.Fare(main,axis==UpgradeAxis.PoolTime ? level : s.pool.time);
                else if (f==Facility.Lessons) cents = LessonBase(main);
                else if (f==Facility.Sorbiers) cents = 100*SorbiersLine.Fare(1,
                    axis==UpgradeAxis.CabinSize?level:s.sorbiers.size,axis==UpgradeAxis.Terminals?level:s.sorbiers.terminals);
                else
                {
                    var a = Activity(f);
                    cents = ActivityBase(f,main,axis==UpgradeAxis.Ride?level:a.ride,axis==UpgradeAxis.Stands?level:a.stands);
                }
                return SeasonCents(checked(cents+AlpineEconomy.Add(f,next)));
            }
            return SaleCents(f, axis == UpgradeAxis.Fare ? level : Level(f, UpgradeAxis.Fare, unit),
                axis == UpgradeAxis.Primary ? level : ActiveLevel(f),
                axis == UpgradeAxis.Bumps ? level : 0, axis == UpgradeAxis.Slalom ? level : 0);
        }

        public double Effect(Facility f, UpgradeAxis axis, int unit, int level)
        {
            if (!Supported(f, axis, unit) || level <= 0 || level > Balance.MaxLevel(f, axis)) return 0;
            if (axis == UpgradeAxis.Fare) return PreviewFareCents(f,axis,unit,level) / 100d;
            if (SurfaceLine.Is(f)) return axis==UpgradeAxis.Primary?SurfaceLine.Get(f,level).capacity:SurfaceLine.Places[level].Length;
            if (f == Facility.Pool) return axis switch
            {
                UpgradeAxis.Primary => PoolFare(level, s.pool.time) / 100d, UpgradeAxis.PoolPlaces => PoolState.Baths(level),
                UpgradeAxis.PoolTime => PoolState.Seconds(level), UpgradeAxis.PoolHeat => PoolState.Degrees(level),
                UpgradeAxis.PoolQueue => PoolState.Queue(level), _ => level
            };
            if (f == Facility.Lessons)
                return axis == UpgradeAxis.Primary ? LessonFare(level)/100d : axis == UpgradeAxis.Pupils ? level+1 : level;
            if (f == Facility.Restaurant && axis == UpgradeAxis.Primary) return 2 * level;
            if (f == Facility.Restaurant && axis == UpgradeAxis.Speed) return RestaurantLayout.Speed(level);
            if (axis == UpgradeAxis.GroomSpeed) return Snowpack.MetersPerSecond(level)*Snowpack.BladeEfficiency(Snow(0).width);
            if (axis == UpgradeAxis.GroomWidth) return Snowpack.Coverage(TrailNumber(f), level);
            if (axis == UpgradeAxis.Stock)
                return StockCapacity(GearKind.Skis, level) + StockCapacity(GearKind.Snowboard, level);
            if (Balance.IsBusAxis(axis)) return BusEffect(axis, level);
            if (axis == UpgradeAxis.Speed)
                return Balance.IsLift(f) ? Balance.Speed((int)f - (int)Facility.Turquoise, level)
                    : ServiceTime(f, level, ActiveLevel(f)) / Balance.Hz;
            if (axis == UpgradeAxis.Bumps || axis == UpgradeAxis.Slalom) return ObstacleCount(level);
            if (Balance.IsLift(f))
            {
                int lift = (int)f - (int)Facility.Turquoise;
                return Balance.Seats(lift, Balance.Variant(lift, level));
            }
            if (f == Facility.Parking) return ParkingCapacity(level);
            if (f == Facility.Rental) return level == 1 ? 1 : level == 4 ? 3 : 2;
            return level;
        }
    }
}
