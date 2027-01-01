using System;
using System.Collections.Generic;
using NUnit.Framework;
using static Snowlift.StationSimulation;
using static Snowlift.UpgradeAxis;

namespace Snowlift.Tests
{
    public sealed class HudTransit15Tests
    {
        const Facility Parking = Facility.Parking;

        static StationSimulation Station(long cents = 0, bool trial = true, Balance balance = null)
        {
            var game = new StationSimulation(seedStation: false, unlimited: trial, balance: balance)
                { ArrivalsEnabled = false };
            var save = game.Export();
            save.coinsCents = cents;
            save.nextArrival = 10000000;
            return StationSimulation.Restore(save, balance);
        }

        static void Advance(StationSimulation game, int ticks)
        {
            for (int i = 0; i < ticks; i++) game.Step(StepSeconds);
        }

        static void Until(StationSimulation game, Func<bool> test, int seconds = 100)
        {
            long end = game.Tick + seconds * Balance.Hz;
            while (!test() && game.Tick < end) game.Step(StepSeconds);
            Assert.IsTrue(test(), "Délai dépassé au tick " + game.Tick);
        }

        static void Buy(StationSimulation game, UpgradeAxis axis)
        {
            var row = new HudRowInfo(game, axis);
            var expected = game.Offer(Parking, axis);
            long spent = game.SpentCents;
            Assert.IsTrue(row.MatchesBus(game, HudTransit.Index(axis)));
            Assert.AreEqual(HudText.Cents(expected.PriceCents), row.Price);
            Assert.IsFalse(row.Continuous);
            using var press = new HudGesture(game);
            Assert.IsTrue(press.Begin(Parking, axis, 0, 0));
            press.Update(2);
            Assert.IsFalse(game.Pending, "Un appui prolongé ne déroule pas plusieurs achats de bus.");
            Assert.IsTrue(press.End(true));
            Assert.IsTrue(game.Pending);
            Assert.IsFalse(row.MatchesBus(game, HudTransit.Index(axis)));
            Assert.IsFalse(press.Begin(Parking, axis, 0, 3));
            Advance(game, 1);
            Assert.IsTrue(game.LastAccepted, game.LastReason);
            Assert.AreEqual(expected.Target, game.Level(Parking, axis));
            Assert.IsFalse(row.MatchesBus(game, HudTransit.Index(axis)));
            Assert.AreEqual(spent + (game.Unlimited ? 0 : expected.PriceCents), game.SpentCents);
        }

        static void Open(StationSimulation game)
        {
            Buy(game, BusStop);
            Advance(game, Balance.BusStopTicks);
            Assert.IsTrue(game.BusStopReady);
        }

        [Test] public void M15_ArretEtParkingConserventLeursOffres_AnnulerResteGratuit()
        {
            var game = Station(200000, false);
            var parking = new HudRowInfo(game, Parking, 0);
            var stop = new HudRowInfo(game, BusStop);
            Assert.AreEqual("2\u202f000", stop.Price);
            Assert.AreEqual("3 s", stop.Value);
            Assert.AreEqual(BusStop, HudTransit.First(game));
            Assert.IsTrue(stop.MatchesBus(game, 0));
            Assert.IsFalse(stop.MatchesBus(Station(200000, false), 0));
            Assert.IsFalse(stop.MatchesBus(game, 1));
            Assert.IsFalse(parking.MatchesBus(game, 0));
            Assert.IsTrue(parking.Matches(game, Parking, 0, false));
            Assert.IsFalse(new HudRowInfo(game, BusStop).Matches(game, Parking, 0, false));
            using var press = new HudGesture(game);
            Assert.IsTrue(press.Begin(Parking, BusStop, 0, 0));
            press.Update(1);
            Assert.IsFalse(press.End(false));
            Assert.IsTrue(press.Begin(Parking, BusStop, 0, 2));
            Assert.IsTrue(press.End(true));
            press.Cancel();
            Advance(game, 120);
            Assert.IsFalse(game.BusStopReady);
            Assert.AreEqual(0, game.SpentCents);
            Assert.AreEqual(0, game.Level(Parking, BusStop));
            Assert.AreEqual(8, game.Capacity);
        }

        [Test] public void M15_DeuxChantiersMemeParcelle_DeuxJaugesIndependantes()
        {
            var game = Station();
            game.Request(game.Offer(Parking));
            Advance(game, 1);
            Assert.IsTrue(new HudRowInfo(game, Parking, 0).Building);
            Buy(game, BusStop);
            Advance(game, 21);
            var parking = new HudRowInfo(game, Parking, 0);
            var bus = new HudRowInfo(game, BusStop);
            Assert.IsTrue(parking.Building && bus.Building);
            Assert.AreEqual(game.Progress(Parking), parking.Fill);
            Assert.AreEqual(game.BusStopProgress, bus.Fill);
            Assert.Greater(parking.Fill, bus.Fill);
            Until(game, () => game.Capacity == 12);
            Assert.IsFalse(new HudRowInfo(game, Parking, 0).Building);
            Assert.IsTrue(new HudRowInfo(game, BusStop).Building);
            Until(game, () => game.BusStopReady);
            Assert.AreEqual(12, game.Capacity);
            Assert.AreEqual(1, game.Level(Parking, Shuttle));
        }

        [Test] public void M15_ChangementDeSaison_DevisAnciensInvalidesEtReliquatDeBonus()
        {
            var save = Station(200000).Export();
            save.tick = FirstBonusAt;
            save.seasonRuns[0] = save.runs[0] = 42;
            save.seasonRuns[1] = save.runs[1] = 8;
            for (int i = 0; i < 3; i++) save.active[i] = save.levels[i] = 2;
            var game = StationSimulation.Restore(save);
            var original = new HudRowInfo(game, BusStop);
            Open(game);
            var shuttle = new HudRowInfo(game, Shuttle);
            Assert.IsTrue(game.PresentBonusOffer());
            Assert.IsTrue(new HudBonus(game).TryConfirm(game));
            Assert.IsTrue(game.Offer(Facility.Season).CanBuy);
            game.Request(game.Offer(Facility.Season));
            Advance(game, 1);
            Assert.AreEqual(2, game.Season);
            Assert.IsFalse(original.MatchesBus(game, 0));
            Assert.IsFalse(shuttle.MatchesBus(game, 1));
            Assert.IsTrue(new HudRowInfo(game, BusStop).MatchesBus(game, 0));
            Assert.AreEqual(BonusDurationTicks - 1, game.BonusTicksLeft);
        }

        [Test] public void M15_UnCentimeManquantEtRespectDuPrixPendantLesTravaux()
        {
            var poor = Station(199999, false);
            var refused = new HudRowInfo(poor, BusStop);
            Assert.AreEqual(1, refused.MissingCents);
            Assert.AreEqual("", refused.Missing);
            Assert.IsFalse(refused.Available);
            Assert.IsEmpty(new HudPageInfo(poor, refused).Hint);
            var game = Station(200000, false);
            Buy(game, BusStop);
            Assert.AreEqual(0, game.CoinsCents);
            for (int i = 0; i < Balance.BusStopTicks; i++)
            {
                var row = new HudRowInfo(game, BusStop);
                Assert.IsTrue(row.Building);
                Assert.IsFalse(row.Available);
                Assert.AreEqual("", row.Price);
                Assert.AreEqual("Payé", row.Caption);
                Assert.AreEqual(game.BusStopProgress, row.Fill);
                Assert.IsFalse(HudTransit.Shown(game, 1));
                if (i == 45)
                {
                    Assert.AreEqual("2 s", row.Value);
                    Assert.AreEqual("50 %", row.Count);
                    game = StationSimulation.Restore(game.Export());
                }
                game.Step(StepSeconds);
            }
            Assert.IsFalse(HudTransit.Shown(game, 0));
            Assert.AreEqual(Shuttle, HudTransit.First(game));
            Assert.AreEqual(6, game.BusGroupSize(false));
            Assert.AreEqual(100, game.BusIntervalSeconds);
            Assert.AreEqual("2\u202f000", new HudRowInfo(game, Shuttle).Price);
            Assert.AreEqual("1\u202f500", new HudRowInfo(game, SchoolBus).Price);
            Assert.AreEqual("1\u202f500", new HudRowInfo(game, BusRate).Price);
            Assert.AreEqual("Ouvrir", new HudRowInfo(game, SchoolBus).Action);
            Assert.IsTrue(new HudRowInfo(game, SchoolBus).Insufficient);
            Assert.IsTrue(new HudRowInfo(game, Shuttle).Insufficient);
            Assert.IsTrue(new HudRowInfo(game, BusRate).Insufficient);
            Assert.AreEqual(8, game.Capacity);
        }

        [Test] public void M15_TousLesAchatsUneFois_AucunDebitEnEssai()
        {
            foreach (bool trial in new[] { false, true })
            {
                var game = Station(trial ? 0 : 18350000, trial);
                Open(game);
                foreach (var axis in new[] { SchoolBus, Shuttle, BusRate })
                {
                    Assert.AreEqual(axis, HudTransit.AxisAt(HudTransit.Index(axis)));
                    while (game.Level(Parking, axis) < Balance.MaxLevel(Parking, axis))
                    {
                        var row = new HudRowInfo(game, axis);
                        int next = (int)game.Effect(Parking, axis, 0, row.Level + 1);
                        StringAssert.Contains(next.ToString(), row.Forecast);
                        Buy(game, axis);
                        Assert.AreEqual(next, axis == BusRate ? game.BusIntervalSeconds : game.BusGroupSize(axis == SchoolBus));
                    }
                    var last = new HudRowInfo(game, axis);
                    Assert.IsTrue(last.Complete);
                    Assert.IsFalse(last.Available);
                    Assert.AreEqual("Maximum", last.Action);
                    Assert.AreEqual("", last.Price);
                    Assert.AreEqual("5 / 5", last.Count);
                    Assert.AreEqual(1, last.Fill);
                }
                Assert.AreEqual(0, game.CoinsCents);
                Assert.AreEqual(trial ? 0 : 18350000, game.SpentCents);
                Assert.AreEqual(12, game.BusGroupSize(true));
                Assert.AreEqual(10, game.BusGroupSize(false));
                Assert.AreEqual(40, game.BusIntervalSeconds);
            }
        }

        [Test] public void M15_NavetteEnRouteGardeSonGroupe_CarJauneEnsuite()
        {
            var game = Station();
            Open(game);
            game.ArrivalsEnabled = true;
            game.Step(StepSeconds);
            var first = game.Bus;
            Assert.AreEqual(6, first.Visitors);
            Buy(game, Shuttle);
            Buy(game, SchoolBus);
            Buy(game, BusRate);
            StringAssert.Contains("6 à bord", HudTransit.ServiceState(game));
            var upgrade = new HudRowInfo(game, Shuttle);
            Assert.AreEqual("7 → 8", upgrade.Value);
            Assert.AreEqual("Dans la navette", HudText.Journey(game.FindVisitor(first.Passengers[0])));
            Until(game, () => game.BusDelivered == 3);
            StringAssert.Contains("3/6 au sol", HudTransit.ServiceState(game));
            Until(game, () => game.BusDeparted == 1);
            var page = new HudPageInfo(game, upgrade);
            Assert.AreEqual("1", page.First.Value);
            Assert.AreEqual("6", page.Second.Value);
            Assert.AreEqual("0", page.Third.Value);
            Assert.AreEqual("6/48", page.Fourth.Value);
            Until(game, () => game.Bus != null);
            Assert.IsTrue(game.Bus.School);
            var passenger = game.FindVisitor(game.Bus.Passengers[0]);
            Assert.AreEqual("En car scolaire", HudText.Journey(passenger));
            StringAssert.Contains("8 à bord", HudTransit.ServiceState(game));
            Until(game, () => game.BusDelivered == 7);
            Assert.AreEqual("Arrive au quai des bus", HudText.Journey(passenger));
        }

        [Test] public void M15_BonusEtRepriseDesVisiteursSansVenteDeStationnement()
        {
            var save = Station(1000000, false).Export();
            save.tick = FirstBonusAt;
            var game = StationSimulation.Restore(save);
            Assert.IsTrue(game.PresentBonusOffer());
            var bonus = new HudBonus(game);
            Assert.IsTrue(bonus.TryConfirm(game));
            Open(game);
            game.ArrivalsEnabled = true;
            Until(game, () => game.BusDelivered == 4);
            game.ArrivalsEnabled = false;
            game = StationSimulation.Restore(game.Export());
            var resumed = new HudPageInfo(game, new HudRowInfo(game, Shuttle));
            Assert.AreEqual("4", resumed.Second.Value);
            Assert.AreEqual("6/48", resumed.Fourth.Value);
            Assert.IsEmpty(resumed.Hint);
            Assert.IsFalse(new HudBonus(game).TryConfirm(game));
            Until(game, () => game.BusReturned == 6, 480);
            Assert.AreEqual(0, game.Arrived);
            Assert.AreEqual(0, game.BusPassengers);
            Assert.AreEqual(48000, game.EarnedCents);
            Assert.AreEqual(498000, game.CoinsCents);
            Assert.AreEqual(BonusDurationTicks + FirstBonusAt - game.Tick, game.BonusTicksLeft);
            var final = new HudPageInfo(game, new HudRowInfo(game, SchoolBus));
            Assert.AreEqual("6", final.Third.Value);
            Assert.AreEqual("0/48", final.Fourth.Value);
        }


        [Test] public void M15_PanneauEtCompteursSuiventLesDeuxLignes()
        {
#if BENCH
            var displays = new HashSet<string>();
#endif
            void Read(StationSimulation game)
            {
                for (int i = 0; i < HudTransit.RowCount; i++)
                {
                    if (!HudTransit.Shown(game, i)) continue;
                    var row = new HudRowInfo(game, HudTransit.AxisAt(i));
                    var page = new HudPageInfo(game, row);
                    Assert.IsTrue(page.Rank >= 0 && page.Rank <= page.RankCount);
                    Assert.AreEqual(HudText.Wallet(game.BusDelivered), page.Second.Value);
                    Assert.AreEqual(HudText.Wallet(game.BusReturned), page.Third.Value);
                    Assert.AreEqual(HudText.Wallet(game.BusArrived), page.First.Value);
                    Assert.AreEqual(game.BusPassengers + "/48", page.Fourth.Value);
                    Assert.IsFalse(string.IsNullOrEmpty(page.Quality));
#if BENCH
                    displays.Add(string.Join("\t", Parking, row.Axis, row.Unit, row.Level, page.Name, page.Quality,
                        page.Preview, page.Hint, page.First.Value, page.Second.Value, page.Third.Value, page.Fourth.Value,
                        row.Name, row.Value, row.Caption, row.Count, row.Action, row.Price, row.Building, page.Current,
                        page.RankCount, page.First.Name, page.Second.Name, page.Third.Name, page.Fourth.Name));
#endif
                }
            }

            var game = Station();
            Read(game);
            Buy(game, BusStop);
            for (int i = 0; i < Balance.BusStopTicks; i++) { Read(game); Advance(game, 1); }
            foreach (var axis in new[] { Shuttle, SchoolBus, BusRate })
            {
                Read(game);
                while (game.Level(Parking, axis) < 5) { Buy(game, axis); Read(game); }
            }
            game.ArrivalsEnabled = true;
            for (int i = 0; i < 300 * Balance.Hz && game.BusDelivered < 22; i++)
            {
                game.Step(StepSeconds);
                if (game.Bus != null || i % 30 == 0) Read(game);
            }
            Assert.AreEqual(22, game.BusDelivered);
            var fares = Station();
            Open(fares);
            fares.Request(fares.Offer(Facility.Tickets));
            Advance(fares, 1);
            Until(fares, () => fares.GateCount == 2);
            foreach (int ordinal in new[] { 0, 1 })
            {
                int gate = StationLayout.GateIndex(ordinal);
                int count = ordinal == 0 ? 1 : 399;
                for (int i = 0; i < count; i++)
                {
                    fares.Request(fares.Offer(Facility.Tickets, Fare, gate));
                    Advance(fares, 1);
                }
            }
            Assert.AreEqual("Forfaits de 20,25 à 632,25", HudTransit.TicketRates(fares));
            Read(fares);
            var poor = Station(200001, false);
            Read(poor);
            Open(poor);
            Read(poor);
#if BENCH
            System.IO.File.WriteAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "HudTransit.tsv"), displays);
#endif
        }

        [Test] public void M15_Carnet_AttenteMesureeSeulementDepuisLArriveeEnFile()
        {
            var balance = new Balance();
            balance.ticketDuration[0] = 180 * Balance.Hz;
            var game = Station(balance: balance);
            Open(game);
            game.ArrivalsEnabled = true;
            Until(game, () => game.BusDelivered == 1);
            game.ArrivalsEnabled = false;
            var transit = new HudWaitingLine(game);
            Assert.AreEqual(1, transit.OnPlatform);
            Assert.IsNull(transit.Service);
            Assert.AreEqual(0, transit.Count);
            Until(game, () => new HudWaitingLine(game).Count >= 3);
            Advance(game, 60);
            var watch = new HudWaitingLine(game);
            Assert.AreEqual(Facility.Tickets, watch.Service);
            Assert.AreEqual(StationLayout.GateIndex(0), watch.Unit);
            long first = game.Tick;
            int count = 0;
            foreach (var visitor in game.Visitors)
            {
                if (visitor.State != VisitState.Queueing) continue;
                first = Math.Min(first, visitor.QueuedAt);
                count++;
            }
            Assert.AreEqual(count, watch.Count);
            Assert.AreEqual(game.Tick - first, watch.Ticks);
            StringAssert.Contains("Guichet 1", watch.Caption);
            Assert.GreaterOrEqual(watch.Ticks, 60);
        }
    }
}
