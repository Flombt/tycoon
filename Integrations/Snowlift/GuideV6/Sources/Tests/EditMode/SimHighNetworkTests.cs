using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using S = Snowlift.StationSimulation;
using static Snowlift.StationSimulation;
using static Snowlift.Facility;

namespace Snowlift.Tests
{
    public sealed class SimHighNetworkTests
    {
        internal static void Advance(S game, int ticks = 1)
        {
            for (int i = 0; i < ticks; i++) game.Step(StepSeconds);
        }

        internal static void Until(S game, Func<bool> test, int seconds = 320)
        {
            long end = game.Tick + seconds * Balance.Hz;
            while (!test() && game.Tick < end) game.Step(StepSeconds);
            Assert.IsTrue(test(), "Délai dépassé au pas " + game.Tick);
        }

        internal static S Reload(S game, Balance balance = null) =>
            S.Restore(JsonUtility.FromJson<StationSave>(JsonUtility.ToJson(game.Export())), balance);

        internal static void Buy(S game, Facility f, UpgradeAxis axis = UpgradeAxis.Primary)
        {
            var offer = game.Offer(f, axis);
            Assert.IsTrue(offer.CanBuy, offer.Reason);
            long id = game.Request(offer);
            Advance(game);
            Assert.IsTrue(game.LastAccepted && game.LastCommand == id);
            Until(game, () => game.ActiveLevel(f, axis) == offer.Target, 4);
        }

        internal static S Second(Balance balance, bool trial = true, int seed = 420)
        {
            var save = new S(seed, false, trial) { ArrivalsEnabled = false }.Export();
            save.seasonRuns[0] = save.runs[0] = 42;
            save.seasonRuns[1] = save.runs[1] = 8;
            for (int i = 0; i < 3; i++) save.active[i] = save.levels[i] = 2;
            var game = S.Restore(save);
            Buy(game, Season);
            Until(game, () => game.Occupied == 0);
            return S.Restore(game.Export(), balance);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void M18E4SaisonVerrouilleePuisAnnulationEtConfirmation(bool trial)
        {
            var game = new S(seedStation: false, unlimited: trial) { ArrivalsEnabled = false };
            var save = game.Export();
            if (!trial) save.coinsCents = 1000000;
            save.seasonRuns[0] = save.runs[0] = 42;
            save.seasonRuns[1] = save.runs[1] = 8;
            for (int i = 0; i < 3; i++) save.active[i] = save.levels[i] = 2;
            game = S.Restore(save);
            Assert.IsTrue(game.Offer(Season).CanBuy);
            foreach (var closed in new[] { Red, Black, Orange, Violet })
            {
                Assert.IsFalse(game.Offer(closed).CanBuy);
                game.Request(game.Offer(closed));
                Advance(game);
                Assert.IsFalse(game.LastAccepted);
            }
            Assert.IsFalse(game.RouteOpen(2) || game.RouteOpen(3));
            Assert.AreEqual(0, game.FleetSize(1) + game.FleetSize(2));
            game.Request(game.Offer(Season));
            game.CancelPending();
            Advance(game);
            game = Reload(game);
            Assert.AreEqual(1, game.Season);
            Assert.AreEqual(save.coinsCents, game.CoinsCents);
            Assert.IsFalse(game.Offer(Red).CanBuy || game.Offer(Black).CanBuy);
            Buy(game, Season);
            game = Reload(game);
            Assert.AreEqual(2, game.Season);
            Assert.IsFalse(game.RouteOpen(2) || game.RouteOpen(3));
            Assert.AreEqual(trial, game.Unlimited);
            Assert.AreEqual(5, game.FleetSize(1));
            Assert.AreEqual(6, game.FleetSize(2));
            Assert.IsFalse(game.Offer(Orange).CanBuy || game.Offer(Violet).CanBuy);
            Assert.IsFalse(game.Offer(Orange, UpgradeAxis.Speed).CanBuy);
            Assert.IsFalse(game.Offer(Violet, UpgradeAxis.Fare).CanBuy);
        }

        [TestCase(2, 2500000, false)]
        [TestCase(3, 25000000, false)]
        [TestCase(2, 2500000, true)]
        [TestCase(3, 25000000, true)]
        public void M18E4PrixUniqueChantierEtPremierePlace(int trail, int price, bool trial)
        {
            var rules = new Balance { trailWeight = new[] { 1, 0, 0, 0 } };
            var game = Second(rules, trial);
            var f = trail == 2 ? Red : Black;
            var lift = trail == 2 ? Orange : Violet;
            long spent = game.SpentCents;
            var before = game.Export();
            if (!trial)
            {
                before.coinsCents = price - 1;
                game = S.Restore(before, rules);
                var blocked = game.Offer(f);
                Assert.IsFalse(blocked.CanBuy);
                Assert.AreEqual(1, blocked.MissingCents);
                game.Request(blocked);
                Advance(game);
                Assert.IsFalse(game.LastAccepted);
                Assert.AreEqual(price - 1, game.CoinsCents);
                Assert.AreEqual(spent, game.SpentCents);
            }
            before.coinsCents = trial ? 0 : price;
            game = S.Restore(before, rules);
            var offer = game.Offer(f);
            Assert.AreEqual(price, offer.PriceCents);
            Assert.IsTrue(offer.CanBuy);
            game.Request(offer);
            game.Request(offer);
            Advance(game);
            Assert.IsFalse(game.LastAccepted);
            Assert.AreEqual(0, game.CoinsCents);
            Assert.AreEqual(spent + (trial ? 0 : price), game.SpentCents);
            Assert.AreEqual(1, game.Level(f));
            Assert.IsFalse(game.RouteOpen(trail));
            Assert.IsFalse(game.Offer(lift).CanBuy);
            Advance(game, Balance.OpenTrail - 1);
            game = Reload(Reload(game, rules), rules);
            Assert.IsFalse(game.RouteOpen(trail));
            Advance(game);
            Assert.IsTrue(game.RouteOpen(trail));
            Assert.IsFalse(game.RouteOpen(5 - trail));
            Assert.AreEqual(trail, game.Export().preferredTrail);
            Assert.AreEqual(trial, game.Offer(lift).CanBuy);
            Assert.IsFalse(game.Offer(f).CanBuy);
            Assert.Greater(game.DispatchGroup(true, true), 0);
            int next = game.Visitors[0].Id;
            int other = game.Visitors[1].Id;
            Until(game, () => game.FindVisitor(next).Trail >= 0);
            Assert.AreEqual(trail, game.FindVisitor(next).Trail);
            Assert.AreEqual(-1, game.Export().preferredTrail);
            Until(game, () => game.FindVisitor(other).Trail >= 0);
            Assert.AreEqual(0, game.FindVisitor(other).Trail);
            Until(game, () => game.Occupied == 0);
            Assert.AreEqual(1, game.SeasonRuns(trail));
        }

        [TestCase(2)]
        [TestCase(3)]
        public void M18E4LaTreiziemePromessePrendUneAutrePiste(int trail)
        {
            int lift = trail - 1;
            var rules = new Balance { trailWeight = new int[4] };
            rules.trailWeight[trail] = 1;
            rules.ticketDuration[0] = 15;
            var game = Second(rules);
            Buy(game, trail == 2 ? Red : Black);
            int interval = rules.liftInterval[lift];
            rules.liftInterval[lift] = 40000;
            for (int i = 0; i < 3; i++)
            {
                Until(game, () => game.PassingCar == null);
                Assert.Greater(game.DispatchGroup(true, true, true, true), 0);
            }
            Until(game, () => game.Visitors.Count == 12 && game.Visitors[11].Trail == trail);
            if (trail == 2) Until(game, () => game.LiftWaiting(0) < 11 && game.Boardings(0) >= 2);
            Until(game, () => game.PassingCar == null);
            Assert.Greater(game.DispatchGroup(true), 0);
            int extra = game.Visitors[12].Id;
            Until(game, () => game.FindVisitor(extra).Paid);
            Assert.AreEqual(-1, game.FindVisitor(extra).Trail, "Une correspondance en amont engage déjà sa place");
            game = Reload(game, rules);
            Assert.AreEqual(-1, game.FindVisitor(extra).Trail);
            rules.trailWeight[0] = 1;
            Advance(game);
            Assert.AreEqual(0, game.FindVisitor(extra).Trail);
            Until(game, () => game.LiftWaiting(lift) == 12, 240);
            Assert.AreEqual(Balance.LiftQueueSize, game.Reserved(lift + 6));
            for (int i = 0; i < 12; i++) Assert.AreEqual(trail, game.Visitors[i].Trail);
            rules.liftInterval[lift] = interval;
            Until(game, () => game.Occupied == 0);
            Assert.AreEqual(12, game.SeasonRuns(trail));
        }

        [TestCase(2, 3)]
        [TestCase(3, 2)]
        public void M18E4DeuxOrdresSansChangerUnClientDejaEnVol(int first, int next)
        {
            var rules = new Balance { trailWeight = new[] { 0, 0, 0, 0 } };
            rules.trailWeight[first] = 1;
            var game = Second(rules);
            Buy(game, first == 2 ? Red : Black);
            Assert.Greater(game.DispatchGroup(true), 0);
            int id = game.Visitors[0].Id;
            Until(game, () => game.FindVisitor(id).IsRiding);
            int chair = game.FindVisitor(id).ChairId;
            Buy(game, next == 2 ? Red : Black);
            game = Reload(game, rules);
            Assert.IsTrue(game.FindVisitor(id).IsRiding);
            Assert.AreEqual(chair, game.FindVisitor(id).ChairId);
            Assert.AreEqual(first, game.FindVisitor(id).Trail);
            Assert.AreEqual(next, game.Export().preferredTrail);
            var descents = new HashSet<long>();
            int returned = 0;
            game.Happened += e =>
            {
                if (e.Kind == StationEventKind.Descent)
                {
                    Assert.IsTrue(descents.Add(e.Id));
                    int trail = e.Id == id ? first : next;
                    Assert.AreEqual(trail == 2 ? 6300 : 10800, e.AmountCents);
                    Assert.AreEqual(trail == 2 ? Red : Black, e.Facility);
                }
                if (e.Kind == StationEventKind.Returned) returned++;
            };
            Assert.Greater(game.DispatchGroup(false), 0);
            var newcomer = game.Visitors[1];
            Until(game, () => newcomer.Trail >= 0);
            Assert.AreEqual(next, newcomer.Trail);
            Until(game, () => game.Occupied == 0);
            Assert.AreEqual(2, descents.Count);
            Assert.AreEqual(2, returned);
            Assert.AreEqual(0, game.StockCommitted(GearKind.Skis) + game.StockCommitted(GearKind.Snowboard));
        }
    }
}
