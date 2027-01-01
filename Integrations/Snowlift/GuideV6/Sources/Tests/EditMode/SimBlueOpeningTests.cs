using System;
using NUnit.Framework;
using UnityEngine;
using S = Snowlift.StationSimulation;
using static Snowlift.StationSimulation;
using static Snowlift.Facility;

namespace Snowlift.Tests
{
    public sealed class SimBlueOpeningTests
    {
        static void Wait(S game, Func<bool> test, int seconds = 320)
        {
            long end = game.Tick + seconds * Balance.Hz;
            while (!test() && game.Tick < end) game.Step(StepSeconds);
            Assert.IsTrue(test(), "Délai dépassé au pas " + game.Tick);
        }

        static S Reload(S game)
        {
            string json = JsonUtility.ToJson(game.Export());
            return S.Restore(JsonUtility.FromJson<StationSave>(json));
        }

        static S Empty() => new S(seedStation: false, unlimited: true) { ArrivalsEnabled = false };

        static void Buy(S game, Facility f, UpgradeAxis axis = UpgradeAxis.Primary)
        {
            var offer = game.Offer(f, axis);
            Assert.IsTrue(offer.CanBuy, offer.Reason);
            long id = game.Request(offer);
            game.Step(StepSeconds);
            Assert.IsTrue(game.LastAccepted && game.LastCommand == id);
            Wait(game, () => game.ActiveLevel(f, axis) == offer.Target, 4);
        }

        [TestCase(149900)]
        [TestCase(149999)]
        [TestCase(150000)]
        [TestCase(240000)]
        public void M16E3UneSeuleBleueParProfilMemeApresReprise(int cents)
        {
            var save = new S(seedStation: false) { ArrivalsEnabled = false }.Export();
            save.coinsCents = cents;
            var game = S.Restore(save);
            var offer = game.Offer(Blue);
            Assert.AreEqual(150000, offer.PriceCents);
            Assert.AreEqual(Math.Max(0, 150000 - cents), offer.MissingCents);
            Assert.AreEqual(cents >= 150000, offer.CanBuy);
            Assert.IsTrue(game.RouteOpen(0));
            Assert.IsFalse(game.RouteOpen(1));
            Assert.IsFalse(game.Offer(Blue, UpgradeAxis.Fare).CanBuy);
            int bought = 0, opened = 0, refused = 0;
            void Observe(StationEvent e)
            {
                if (e.Facility != Blue) return;
                if (e.Kind == StationEventKind.Refused) refused++;
                if (e.Kind == StationEventKind.Opened) opened++;
                if (e.Kind == StationEventKind.Bought)
                {
                    Assert.AreEqual(-150000, e.AmountCents);
                    bought++;
                }
            }
            game.Happened += Observe;
            var first = game.Prepare(offer);
            var other = game.Prepare(offer);
            Assert.AreEqual(first.Id, game.Submit(first));
            Assert.AreEqual(0, game.Submit(first));
            Assert.AreEqual(other.Id, game.Submit(other));
            game.Step(StepSeconds);
            Assert.IsFalse(game.LastAccepted);
            Assert.AreEqual(0, game.Submit(first));
            Assert.AreEqual(0, game.ActiveLevel(Blue));
            Assert.AreEqual(0, opened);
            if (cents < 150000)
            {
                Assert.AreEqual(2, refused);
                Assert.AreEqual(0, bought);
                Assert.AreEqual(cents, game.CoinsCents);
                Assert.AreEqual(0, game.SpentCents);
                Assert.AreEqual(0, game.Level(Blue));
                Assert.AreEqual(0, game.Remaining(Blue));
                Assert.AreEqual(-1, game.Export().preferredTrail);
                Assert.IsFalse(game.Upgraded);
                return;
            }
            Assert.AreEqual(1, bought);
            Assert.AreEqual(1, refused);
            Assert.AreEqual(1, game.Level(Blue));
            Assert.AreEqual(cents - 150000, game.CoinsCents);
            Assert.AreEqual(150000, game.SpentCents);
            Assert.IsFalse(game.Offer(Blue, UpgradeAxis.Bumps).CanBuy);
            long ready = game.Tick + Balance.OpenTrail;
            Assert.IsFalse(game.Offer(Blue).CanBuy);
            game.Request(game.Offer(Blue));
            game.Step(StepSeconds);
            Assert.AreEqual(2, refused);
            game = Reload(game);
            game.Happened += Observe;
            while (game.Tick < ready)
            {
                Assert.IsFalse(game.RouteOpen(1));
                Assert.IsTrue(game.RouteOpen(0));
                game.Step(StepSeconds);
            }
            Assert.IsTrue(game.RouteOpen(1));
            Assert.AreEqual(1, opened);
            Assert.AreEqual(1, game.Export().preferredTrail);
            Assert.IsFalse(game.Offer(Blue).CanBuy);
            game.Request(game.Offer(Blue));
            game.Step(StepSeconds);
            Assert.AreEqual(3, refused);
            game = Reload(game);
            Assert.AreEqual(0, game.Submit(other));
            Assert.IsTrue(game.RouteOpen(0) && game.RouteOpen(1));
            Assert.IsFalse(game.Offer(Blue).CanBuy);
            Assert.AreEqual(1, bought);
            Assert.AreEqual(1, opened);
            Assert.AreEqual(cents - 150000, game.CoinsCents);
            Assert.AreEqual(150000, game.SpentCents);
        }

        [Test] public void M16CarnetBleueSeuleDistincteDesAmeliorationsMemeSurAncienneSauvegarde()
        {
            var game = Empty();
            Assert.AreEqual(0, game.CoinsCents);
            Buy(game, Blue);
            Assert.AreEqual(0, game.SpentCents);
            Assert.IsTrue(game.RouteOpen(1));
            Assert.IsFalse(game.FirstSale);
            Assert.AreEqual(0, game.Families);
            Assert.IsFalse(game.Upgraded, "Une ouverture seule ne valide pas améliorer un service");
            var old = game.Export();
            old.upgraded = true;
            game = S.Restore(old);
            Assert.IsFalse(game.Upgraded);
            Assert.IsFalse(game.Export().upgraded);
            Assert.IsTrue(game.RouteOpen(1));
            Buy(game, Blue, UpgradeAxis.Fare);
            Assert.IsTrue(Reload(game).Upgraded);
            Assert.AreEqual(0, game.Families);
        }

        [Test] public void M16CarnetAchatsEnAvanceEtTroisFamillesDistinctes()
        {
            foreach (var axis in new[] { UpgradeAxis.Fare, UpgradeAxis.Bumps, UpgradeAxis.Slalom })
            {
                var piste = Empty();
                Buy(piste, School, axis);
                Assert.IsTrue(piste.Upgraded && Reload(piste).Upgraded);
                Assert.AreEqual(0, piste.Families);
            }
            var game = Empty();
            Buy(game, Parking, UpgradeAxis.BusStop);
            Assert.AreEqual(1, game.Families);
            Assert.IsTrue(game.Upgraded && Reload(game).Upgraded);
            Buy(game, Parking, UpgradeAxis.BusRate);
            Buy(game, Parking);
            Buy(game, Blue);
            Buy(game, Rental, UpgradeAxis.Stock);
            Buy(game, Turquoise);
            game = Reload(game);
            Assert.IsFalse(game.FirstSale);
            Assert.AreEqual(3, game.Families);
            Assert.IsTrue(game.Upgraded && game.RouteOpen(1));
            Assert.IsFalse(game.Offer(Season).CanBuy);
            Assert.Greater(game.DispatchGroup(true), 0);
            Wait(game, () => game.FirstSale);
            Assert.IsTrue(game.Upgraded && game.RouteOpen(1));
            Assert.AreEqual(3, game.Families);
            Assert.AreEqual(0, game.Descents);
        }

        [Test] public void M16DepuisVingtPiecesOuverturePuisObjectifsSansChangerLeSolde()
        {
            var game = new S(420);
            Assert.AreEqual(2000, game.CoinsCents);
            Assert.IsFalse(game.Unlimited);
            Wait(game, () => game.Offer(Blue).CanBuy, 900);
            Assert.AreEqual(0, game.SpentCents);
            Assert.AreEqual(game.CoinsCents, 2000 + game.EarnedCents);
            Assert.IsTrue(game.FirstSale);
            int before = game.Descents;
            Assert.Greater(before, 0);
            Assert.AreEqual(0, game.SeasonRuns(1));
            Buy(game, Blue);
            Assert.IsTrue(game.RouteOpen(0) && game.RouteOpen(1));
            Assert.IsFalse(game.Upgraded);
            Assert.AreEqual(150000, game.SpentCents);
            Assert.GreaterOrEqual(game.Descents, before);
            Wait(game, () => game.Descents >= 50 && game.SeasonRuns(1) >= 8, 900);
            Assert.IsFalse(game.Offer(Season).CanBuy);
            int total = game.Descents, blue = game.SeasonRuns(1);
            Buy(game, Parking, UpgradeAxis.Speed);
            Buy(game, Parking, UpgradeAxis.Fare);
            Buy(game, Rental, UpgradeAxis.Speed);
            Assert.AreEqual(2, game.Families);
            Assert.IsFalse(game.Offer(Season).CanBuy);
            Buy(game, Turquoise);
            game = Reload(game);
            Assert.IsTrue(game.Upgraded);
            Assert.AreEqual(3, game.Families);
            Assert.GreaterOrEqual(game.Descents, total);
            Assert.GreaterOrEqual(game.SeasonRuns(1), blue);
            Assert.AreEqual(game.Descents, game.Runs(0) + game.Runs(1));
            Assert.IsTrue(game.Offer(Season).CanBuy);
            Assert.AreEqual(1, game.Season);
            Assert.AreEqual(2000 + game.EarnedCents - game.SpentCents, game.CoinsCents);
        }
    }
}
