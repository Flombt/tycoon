using System;
using NUnit.Framework;
using static Snowlift.Facility;
using static Snowlift.UpgradeAxis;
using S = Snowlift.StationSimulation;

namespace Snowlift.Tests
{
    public sealed class BalanceLot3Tests
    {
        [Test] public void PricesAndPointsMatchReference()
        {
            int[] levels = { 1, 25, 47, 50, 99, 100, 200, 300, 399 };
            void Check(Facility f, UpgradeAxis a, params int[] prices)
            {
                for (int i = 0; i < levels.Length; i++)
                    Assert.AreEqual(prices[i], Balance.StepCostCents(f, a, levels[i]), $"{f} {a} {levels[i]}");
            }
            Check(School, Fare, 800, 3650, 12500, 14500, 99000, 100000, 700000, 1350000, 2200000);
            Check(Blue, Fare, 4000, 13000, 36000, 40000, 225000, 235000, 1450000, 2750000, 4500000);
            Check(Red, Fare, 8400, 27000, 73500, 82500, 460000, 470000, 2950000, 5450000, 9050000);
            Check(Black, Fare, 14500, 45000, 120000, 130000, 710000, 730000, 4500000, 8250000, 13500000);
            foreach (var axis in new[] { Bumps, Slalom })
                Check(Blue, axis, 6000, 16500, 38500, 42500, 190000, 195000, 1100000, 1900000, 3100000);
            foreach (var axis in new[] { Fare, Speed })
            {
                Check(Parking, axis, 600, 970, 1490, 1580, 4200, 4250, 31000, 225000, 1600000);
                Check(Tickets, axis, 4000, 12500, 33000, 36500, 195000, 205000, 1250000, 2300000, 3800000);
                Check(Rental, axis, 2400, 8050, 22500, 25500, 150000, 150000, 970000, 1800000, 3000000);
                Check(Turquoise, axis, 2000, 6150, 16000, 18000, 95500, 98000, 600000, 1100000, 1800000);
            }
            Check(Turquoise, Primary, 2000, 6150, 16000, 18000, 3000000, 98000, 600000, 1100000, 1800000);
            Assert.AreEqual(5717700, Balance.RangeCostCents(Turquoise, Primary, 1, 100));
            int[] steps = { 1, 25, 50, 75, 100, 200, 300, 400 };
            CollectionAssert.AreEqual(new[] { 0, 24, 74, 149, 249, 749, 1449, 2449 }, Array.ConvertAll(steps, S.Points));
        }

        [Test] public void TrailGainsCostAtLeastOnePointNineDescentsInSeasonOne()
        {
            var game = new S(seedStation: false);
            Assert.AreEqual(1, game.Season);
            foreach (var trail in new[] { School, Blue, Red, Black })
            for (int level = 1; level < Balance.UpgradeLimit; level++)
            {
                int gain = game.PreviewFareCents(trail, Fare, 0, level);
                int cost = Balance.StepCostCents(trail, Fare, level);
                Assert.Positive(gain);
                Assert.GreaterOrEqual(10L * cost, 19L * gain, $"{trail} {level}");
            }
        }

        [Test] public void ActivityFaresInSeasonOne()
        {
            var game = new S(seedStation: false);
            int[] sled = { 1500, 3000, 6000 }, park = { 6000, 12000, 24000 }, bonus = { 0, 500, 1500 };
            for (int level = 1; level <= 3; level++)
            for (int ride = 1; ride <= 3; ride++)
            {
                Assert.AreEqual(sled[level - 1] + bonus[ride - 1], game.ActivityFare(Luge, level, ride));
                Assert.AreEqual(park[level - 1], game.ActivityFare(Snowpark, level, ride));
            }
        }

        [Test] public void EveryPriceAndCumulativeCostFitsInt32()
        {
            long largest = 0;
            var balance = new Balance();
            foreach (Facility f in Enum.GetValues(typeof(Facility)))
            foreach (UpgradeAxis axis in Enum.GetValues(typeof(UpgradeAxis)))
            {
                int limit = Balance.MaxLevel(f, axis);
                if (limit != 400) continue;
                long total = 0;
                for (int level = 1; level < limit; level++)
                {
                    int price = balance.PriceCents(f, axis, level);
                    Assert.Positive(price);
                    total += price;
                    Assert.AreEqual(total, Balance.RangeCostCents(f, axis, 1, level + 1));
                }
                largest = Math.Max(largest, total);
            }
            Assert.AreEqual(2002613000L, largest);
            Assert.Less(largest, int.MaxValue);
        }

        [Test] public void FixedPricesInCents()
        {
            var balance = new Balance();
            void Check(Facility f, UpgradeAxis axis, int first, params int[] coins)
            {
                Assert.AreEqual(Balance.MaxLevel(f, axis), first + coins.Length);
                long total = 0;
                foreach (int value in coins)
                {
                    int price = balance.PriceCents(f, axis, first++);
                    Assert.AreEqual(value * 100, price);
                    total += price;
                    if (f==Parking && axis==Primary && first==7)
                        Assert.Less(total,int.MaxValue); // les sept niveaux historiques
                }
                if(f==Parking && axis==Primary)
                    Assert.AreEqual(2559805000L,total); // le portefeuille cumulé est un long
                else Assert.Less(total, int.MaxValue);
            }
            Check(Parking, Primary, 1, 150, 900, 4000, 18000, 75000, 300000, 1200000, 4800000, 19200000);
            Check(Luge,Primary,0,10000,5000,10000);
            Check(Luge,Line,1,600,800,1000,1200);
            Check(Luge,Speed,1,1200,1400,1600,1800);
            Check(Luge,SecondDesk,0,3600);
            Check(Luge,Ride,1,1800,3200);
            Check(Snowpark,Primary,0,55000,19500,42000);
            Check(Snowpark,Line,1,2400,2700,3000,3600);
            Check(Snowpark,Speed,1,2400,3000,3600,4200);
            Check(Snowpark,SecondDesk,0,6600);
            Check(Snowpark,Ride,1,1500,1950);
            Check(Parking, BusStop, 0, 2000);
            Check(Parking, SchoolBus, 0, 1500, 2500, 5000, 10000, 20000);
            Check(Parking, Shuttle, 1, 2000, 6000, 18000, 50000);
            Check(Parking, BusRate, 1, 1500, 5000, 15000, 45000);
            Check(Tickets, Primary, 1, 200, 3000, 20000, 100000);
            Check(Rental, Primary, 1, 300, 4000, 18000);
            Check(Rental, Stock, 1, 80, 600, 3000, 12000);
            Check(Restaurant, Primary, 0, 4000, 6000, 25000);
            Check(Restaurant, Speed, 1, 300, 1200, 5000, 20000);
            Check(Restaurant, Fare, 1, 600, 1500, 6000, 20000);
            Check(School, GroomSpeed, 1, 200, 800, 3200, 12800);
            Check(School, GroomWidth, 1, 500, 3000);
            Check(School, GroomFleet, 1, 2500, 10000, 40000);
            Check(Blue, Primary, 0, 1500);
            Check(Red, Primary, 0, 25000);
            Check(Black, Primary, 0, 250000);
            Check(Orange, Primary, 1, 3000, 15000);
            Check(Violet, Primary, 1, 6000, 25000);
        }

        [TestCase(99, 3000000)]
        [TestCase(199, 30000000)]
        [TestCase(299, 200000000)]
        public void HeldPressRequiresNewGesture(int from, int cost)
        {
            var snapshot = new S(seedStation:false) { ArrivalsEnabled = false }.Export();
            snapshot.coinsCents = 498875700;
            var game = S.Restore(snapshot);
            for (int i = 1; i < from - 1; i++)
            {
                game.Request(game.Offer(Turquoise));
                game.Step(S.StepSeconds);
                Assert.IsTrue(game.LastAccepted);
            }
            using var hold = new HudGesture(game);
            Assert.IsTrue(hold.Begin(Turquoise, 0));
            for (int i = 1; i <= 90; i++)
            {
                hold.Update(i / 30d);
                game.Step(S.StepSeconds);
                hold.Presented(i / 30d);
            }
            Assert.AreEqual(from, game.Level(Turquoise));
            Assert.IsFalse(hold.Pressed || hold.Waiting || hold.End(true));
            Assert.AreEqual(cost, game.Offer(Turquoise).PriceCents);
            long before = game.CoinsCents;
            Assert.IsTrue(hold.Begin(Turquoise, 4));
            Assert.IsTrue(hold.End(true));
            game.Step(S.StepSeconds);
            Assert.AreEqual(from + 1, game.Level(Turquoise));
            Assert.AreEqual(before - cost, game.CoinsCents);
        }
    }
}
