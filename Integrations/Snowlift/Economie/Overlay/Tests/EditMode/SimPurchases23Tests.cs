using System;
using System.Collections.Generic;
using NUnit.Framework;
using S = Snowlift.StationSimulation;
using static Snowlift.Facility;
using static Snowlift.Tests.SimHighNetworkTests;

namespace Snowlift.Tests
{
    public sealed class SimPurchases23Tests
    {
        static S Station(long cents, bool trial = false)
        {
            var save = new S(420, false, trial) { ArrivalsEnabled = false }.Export();
            save.coinsCents = trial ? 0 : cents;
            return S.Restore(save);
        }

        [TestCase(0, 49000, 180000)]
        [TestCase(1, 74000, 410000)]
        public void E3DeuxNiveauxFinancesEtDeuxIdentifiantsPourLePremier(int service, int first, int next)
        {
            var f = (Facility)service;
            var game = Station(first + next);
            var paid = new List<long>();
            var refused = new List<long>();
            game.Happened += e =>
            {
                if (e.Kind == StationEventKind.Bought) paid.Add(e.Id);
                if (e.Kind == StationEventKind.Refused) refused.Add(e.Id);
            };
            var initial = game.Offer(f);
            Assert.AreEqual(first, initial.PriceCents);
            var same = game.Prepare(initial);
            Assert.AreEqual(same.Id, game.Submit(same));
            Assert.AreEqual(0, game.Submit(same));
            long other = game.Request(initial);
            Assert.Greater(other, same.Id);
            Advance(game);
            Assert.AreEqual(0, game.Submit(same));
            CollectionAssert.AreEqual(new[] { same.Id }, paid);
            CollectionAssert.AreEqual(new[] { other }, refused);
            Assert.AreEqual(first, game.SpentCents);
            Assert.AreEqual(next, game.CoinsCents);
            Assert.AreEqual(2, game.Level(f));
            Until(game, () => game.ActiveLevel(f) == 2, 4);
            Assert.AreEqual(next, game.Offer(f).PriceCents);
            Buy(game, f);
            Assert.AreEqual(2, paid.Count);
            Assert.AreEqual(3, game.ActiveLevel(f));
            Assert.AreEqual(first + next, game.SpentCents);
            Assert.AreEqual(0, game.CoinsCents);
        }

        [TestCase(49, 1, 49)]
        [TestCase(49, 0, 50)]
        [TestCase(999, 1, 999)]
        [TestCase(999, 0, 1000)]
        public void E12DevisAuCentime(int from, int shortfall, int expected)
        {
            long funds = Balance.RangeCostCents(Turquoise, UpgradeAxis.Fare, 1, from + 1) - shortfall;
            var game = Station(funds);
            for (int i=1; i<=from; ++i)
            {
                var quote=game.Offer(Turquoise, UpgradeAxis.Fare);
                Assert.AreEqual(i < from || shortfall==0, quote.CanBuy);
                game.Request(quote);
                Advance(game);
            }
            Assert.AreEqual(expected, game.Level(Turquoise, UpgradeAxis.Fare));
            Assert.AreEqual(2, game.SeatTarget(0));
            Assert.AreEqual(funds, game.SpentCents + game.CoinsCents);
        }

        [TestCase(30, false)]
        [TestCase(60, false)]
        [TestCase(30, true)]
        [TestCase(60, true)]
        public void E12ChaqueDebitDuMaintienEgaleUnePression(int fps, bool trial)
        {
            long total = Balance.RangeCostCents(Turquoise, UpgradeAxis.Fare, 1, 1000);
            S held = Station(total, trial), tapped = Station(total, trial);
            using var hold = new HudGesture(held);
            using var tap = new HudGesture(tapped);
            Assert.IsTrue(hold.Begin(Turquoise, UpgradeAxis.Fare, 0, 0));
            int purchases = 0, milestones = 0;
            for (int i = 1; i <= 65 * fps && hold.Pressed; i++)
            {
                double time = i / (double)fps;
                hold.Update(time);
                if (i * 30 / fps > (i - 1) * 30 / fps)
                {
                    bool pay = held.Pending;
                    if (pay)
                    {
                        Assert.IsTrue(tap.Begin(Turquoise, UpgradeAxis.Fare, 0, time));
                        Assert.IsTrue(tap.End(true));
                    }
                    Advance(held);
                    Advance(tapped);
                    if (pay)
                    {
                        purchases++;
                        Assert.IsTrue(held.LastAccepted && tapped.LastAccepted);
                        int level = held.Level(Turquoise, UpgradeAxis.Fare);
                        Assert.AreEqual(purchases + 1, level);
                        Assert.AreEqual(level, tapped.Level(Turquoise, UpgradeAxis.Fare));
                        Assert.AreEqual(held.CoinsCents, tapped.CoinsCents);
                        Assert.AreEqual(held.SpentCents, tapped.SpentCents);
                        if (HudGesture.Milestone(level)) milestones++;
                        if (level == 100) Assert.AreEqual(50, HudGesture.Count(level));
                        if (level == 300) Assert.AreEqual(150, HudGesture.Count(level));
                        if (level == 101 || level == 301) Assert.AreEqual(1, HudGesture.Count(level));
                    }
                }
                hold.Presented(time);
                HudGestureTests.ConfirmNext(held, hold, time);
                tap.Presented(time);
            }
            Assert.AreEqual(999, purchases);
            Assert.AreEqual(8, milestones);
            Assert.AreEqual(trial ? 0 : total, held.SpentCents);
            Assert.AreEqual(0, held.CoinsCents);
            Assert.IsFalse(held.Pending || tapped.Pending || hold.Pressed || tap.Pressed);
            Until(held, () => held.UpdatedChairs(0) == held.FleetSize(0), 90);
            foreach (var chair in held.Chairs)
            {
                Assert.AreEqual(1, chair.VisualLevel);
                Assert.AreEqual(2, chair.Capacity);
            }
        }
    }
}
