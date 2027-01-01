using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Snowlift.Tests
{
    public sealed class HudAxesTests
    {
        const Facility Gate = Facility.Tickets;
        const Facility School = Facility.School;
        const Facility Lift = Facility.Turquoise;
        const UpgradeAxis Main = UpgradeAxis.Primary;
        const UpgradeAxis Speed = UpgradeAxis.Speed;
        const UpgradeAxis Fare = UpgradeAxis.Fare;

        static void Tick(StationSimulation sim)
        {
            sim.Step(StationSimulation.StepSeconds);
        }

        static StationSimulation Empty(int budget, bool trial)
        {
            var sim = new StationSimulation(seedStation: false, unlimited: trial) { ArrivalsEnabled = false };
            if (trial) return sim;
            var state = sim.Export();
            state.coinsCents = budget;
            return StationSimulation.Restore(state);
        }

        static void Buy(StationSimulation sim, HudGesture gesture, Facility f, UpgradeAxis a = Main, int unit = 0)
        {
            Assert.IsTrue(gesture.Begin(f, a, unit, sim.Elapsed), $"{f} {a} poste {unit} · {gesture.Refusal}");
            Assert.IsTrue(gesture.End(true));
            Tick(sim);
            Assert.IsTrue(sim.LastAccepted);
        }

        static void WaitForOpening(StationSimulation sim, Facility f)
        {
            for (int i = 0; i < Balance.Hz * 4 && sim.Remaining(f) > 0; i++) Tick(sim);
            Assert.AreEqual(sim.Level(f), sim.ActiveLevel(f));
        }

        [Test]
        public void M07_CentsForWalletAndNextPrice_NoRoundingOfShortfall()
        {
            Assert.AreEqual("1", HudText.Cents(100));
            Assert.AreEqual("1,10", HudText.Cents(110));
            Assert.AreEqual("0,01", HudText.Cents(1));
            Assert.AreEqual("1\u202f600,01", HudText.WalletCents(160001));
            Assert.AreEqual("1\u202f000\u202f000,01", HudText.WalletCents(100000001));
            Assert.AreEqual("59", HudText.Cents(Balance.StepCostCents(Lift, Main, 24)));
            Assert.AreEqual("61,50", HudText.Cents(Balance.StepCostCents(Lift, Main, 25)));
            var sim = Empty(4099, false);
            using var g = new HudGesture(sim);
            Buy(sim, g, Lift);
            var card = new HudServiceInfo(sim, Lift);
            Assert.AreEqual(2099, sim.CoinsCents);
            Assert.AreEqual("21", card.Cost);
            Assert.IsTrue(card.Insufficient);
            Assert.AreEqual("", card.Footnote);
            Assert.IsFalse(g.Begin(Lift, 2));
            Assert.IsFalse(sim.Pending);
        }

        [Test]
        public void M07_UnitPricesAndHolds_OnAllFiveAxes_30And60_NormalAndTrial()
        {
            foreach (var axis in new[] { Main, Speed, Fare, UpgradeAxis.Bumps, UpgradeAxis.Slalom })
            foreach (int fps in new[] {30, 60})
            foreach (bool trial in new[] {false, true})
            {
                var f = axis == Main ? Lift : axis == Speed || axis == Fare ? Gate : School;
                int unit = f == Gate ? StationLayout.GateIndex(0) : 0;
                int budget = 0;
                for (int i = 1; i < 400; i++) budget += HudGestureTests.Price(axis, i);
                var sim = Empty(budget, trial);
                using var g = new HudGesture(sim);
                Assert.IsTrue(g.Begin(f, axis, unit, 0));
                double last = 0;
                int milestones = 0, paid = 0;
                for (int frame = 1; frame <= fps * 24 && g.Pressed; frame++)
                {
                    long coins = sim.CoinsCents;
                    int level = sim.Level(f, axis, unit);
                    int price = HudGestureTests.Price(axis, level);
                    double t = frame / (double)fps;
                    g.Update(t);
                    if (frame % (fps / 30) == 0) Tick(sim);
                    g.Presented(t);
                    int current = sim.Level(f, axis, unit);
                    if (level == current) continue;
                    if (axis == Main) HudGestureTests.ConfirmNext(sim, g, t);
                    paid++;
                    Assert.AreEqual(level + 1, current);
                    Assert.AreEqual(trial ? 0 : price, coins - sim.CoinsCents);
                    var card = new HudServiceInfo(sim, f, axis, unit);
                    Assert.AreEqual(current, card.Level);
                    Assert.AreEqual(current == 400 ? "" : HudText.Cents(HudGestureTests.Price(axis, current)), card.Cost);
                    if (level <= 100 && level % 25 == 0 || level % 100 == 0)
                    {
                        Assert.GreaterOrEqual(t - last, .200 - 1e-8);
                        Assert.AreEqual(current <= 100 ? "1 / 25" : "1 / 100", card.Count);
                    }
                    if (current <= 100 && current % 25 == 0 || current % 100 == 0)
                    {
                        milestones++;
                        Assert.AreEqual(current <= 100 ? "25 / 25" : "100 / 100", card.Count);
                        Assert.AreEqual(1, card.Fraction);
                    }
                    if (axis != Main) Assert.AreEqual(1, sim.Level(f));
                    if (axis != Speed && !Balance.IsTrail(f)) Assert.AreEqual(1, sim.Level(f, Speed, unit));
                    if (axis != Fare) Assert.AreEqual(1, sim.Level(f, Fare, unit));
                    last = t;
                }
                Assert.AreEqual(399, paid);
                Assert.AreEqual(7, milestones);
                Assert.AreEqual(0, sim.CoinsCents);
                Assert.AreEqual(trial ? 0 : budget, sim.SpentCents);
                Assert.IsFalse(g.End(true));
                Tick(sim);
                Assert.AreEqual(400, sim.Level(f, axis, unit));
                Assert.IsFalse(sim.Pending);
                string report = $"M07 {axis}, {fps} i/s, essai {trial}, {paid} crans, coût affiché total {HudText.Cents(budget)}, débit {HudText.Cents(sim.SpentCents)}, {last:0.000} s";
#if BENCH
                Console.WriteLine(report);
#else
                TestContext.WriteLine(report);
#endif
            }
        }

        [Test]
        public void M07_OneGateAtATime_WorkAndHoldCannotCrossUnits()
        {
            var sim = Empty(0, true);
            using var g = new HudGesture(sim);
            int[] physical = { 1, 0, 2, 3, 4 };
            for (int i = 0; i < physical.Length; i++)
            {
                int unit = physical[i];
                Assert.AreEqual(i + 1, HudServiceInfo.GateNumber(unit));
                if (i > 0)
                {
                    Assert.IsFalse(g.Begin(Gate, Speed, unit, 0));
                    Assert.IsFalse(g.Begin(Gate, Fare, unit, 0));
                    Buy(sim, g, Gate);
                    Assert.IsFalse(sim.GateBuilt(unit));
                    Assert.IsTrue(sim.GateBuilt(physical[0]));
                    Assert.IsTrue(sim.Offer(Gate, Speed, physical[0]).CanBuy);
                    Assert.AreEqual("Travaux en cours", new HudServiceInfo(sim, Gate).Action);
                    WaitForOpening(sim, Gate);
                }
                Assert.IsTrue(sim.GateBuilt(unit));
                Assert.AreEqual(i + 1, sim.GateCount);
                for (int n = 0; n <= i; n++) Buy(sim, g, Gate, Speed, unit);
                for (int n = 0; n < 4 - i; n++) Buy(sim, g, Gate, Fare, unit);
            }
            Assert.IsFalse(sim.Offer(Gate).CanBuy);
            for (int i = 0; i < physical.Length; i++)
            {
                int unit = physical[i];
                var speed = new HudServiceInfo(sim, Gate, Speed, unit);
                var fare = new HudServiceInfo(sim, Gate, Fare, unit);
                Assert.AreEqual(i + 2, speed.Level);
                Assert.AreEqual(5 - i, fare.Level);
                Assert.AreEqual(unit, speed.Unit);
                Assert.AreEqual(unit, fare.Unit);
                Assert.AreEqual(HudText.Cents(HudGestureTests.Price(Speed, i + 2)), speed.Cost);
                Assert.AreEqual(HudText.Cents(HudGestureTests.Price(Fare, 5 - i)), fare.Cost);
                Assert.AreEqual(2000 + (4 - i) * 25, sim.FareCents(Gate, unit));
            }
            Assert.IsTrue(g.Begin(Gate, Speed, 1, 0));
            g.Update(.32);
            Assert.IsTrue(g.Waiting);
            g.Cancel();
            Buy(sim, g, Gate, Fare, 3);
            Assert.AreEqual(2, sim.Level(Gate, Speed, 1));
            Assert.AreEqual(3, sim.Level(Gate, Fare, 3));
        }

        [Test]
        public void M07_Office_UsesTheSameTransactionAsTheTrailAndRespectsSeason()
        {
            var sim = Empty(0, true);
            using var g = new HudGesture(sim);
            foreach (var f in new[] { Facility.Blue, Facility.Red, Facility.Black })
            {
                var preview = new HudOfficeOffer(sim, f, 7);
                var later = new HudOfficeOffer(sim, f, 19);
                Assert.IsTrue(preview.Locked);
                Assert.IsFalse(preview.Available);
                Assert.AreEqual(f == Facility.Blue, later.Available);
                Assert.AreEqual(HudText.Cents(sim.Offer(f).PriceCents), preview.Cost);
                Assert.AreEqual(HudText.Cents(sim.Offer(f).PriceCents), later.Cost);
            }
            Assert.IsTrue(sim.Offer(School, Fare).CanBuy);
            Assert.IsFalse(sim.Offer(Facility.Blue, Fare).CanBuy);
            Assert.IsTrue(new HudOfficeOffer(sim, Facility.Blue, 16).Available);
            Assert.IsFalse(new HudOfficeOffer(sim, Facility.Red, 16).Available);
            Buy(sim, g, Facility.Blue);
            var paid = new HudOfficeOffer(sim, Facility.Blue, 16);
            Assert.IsTrue(paid.Purchased);
            Assert.IsFalse(paid.Available);
            Assert.IsFalse(paid.Open);
            Assert.IsFalse(g.Begin(Facility.Blue, 1));
            WaitForOpening(sim, Facility.Blue);
            Assert.IsTrue(new HudOfficeOffer(sim, Facility.Blue, 16).Open);
            Assert.IsFalse(g.Begin(Facility.Blue, 3));
            Buy(sim, g, Facility.Blue, Fare);
            Assert.AreEqual(2, sim.Level(Facility.Blue, Fare));
            Assert.AreEqual(1, sim.Level(Facility.Blue));
            var normal = Empty(119999, false);
            var missing = new HudOfficeOffer(normal, Facility.Blue, 16);
            Assert.IsTrue(missing.Insufficient);
            Assert.AreEqual(1, normal.Offer(Facility.Blue).MissingCents);
            Assert.AreEqual("1\u202f200", missing.Cost);
            Assert.IsFalse(missing.Available);
        }

        [Test]
        public void M07_Panels_AllServicesAndTrails_TwoSeasons()
        {
            var sim = new StationSimulation(unlimited: true) { ArrivalsEnabled = false };
            using var g = new HudGesture(sim);
            var minute = new HudMinute(sim);
            sim.Happened += minute.Record;
#if BENCH
            var words = new HashSet<string>();
            var displays = new HashSet<string>();
#endif
            void Read(Facility f, UpgradeAxis axis, int unit)
            {
                var card = new HudServiceInfo(sim, f, axis, unit);
                var offer = sim.Offer(f, axis, card.Unit);
                Assert.AreEqual(offer.CanBuy, card.Available);
                if (card.Available) Assert.AreEqual(HudText.Cents(offer.PriceCents), card.Cost);
                Assert.IsFalse(card.Insufficient);
                if (f != Gate || axis != Main || sim.GateCount < StationLayout.GateCount)
                {
                    int i = HudRowInfo.Index(sim, f, axis, unit);
                    var row = new HudRowInfo(sim, f, i, axis == Fare);
                    minute.Sync();
                    var page = new HudPageInfo(sim, f, row, unit, minute);
                    Assert.AreEqual(card.Axis, row.Axis);
                    Assert.AreEqual(card.Unit, row.Unit);
                    Assert.AreEqual(card.Level, row.Level);
                    Assert.AreEqual(card.Cost, row.Price);
                    Assert.AreEqual(card.Available, row.Available);
                    Assert.IsTrue(row.Fill >= 0 && row.Fill <= 1);
                    Assert.IsTrue(page.Rank >= 1 && page.Rank <= page.RankCount);
                    if (row.Continuous) Assert.AreEqual(card.Count, row.Count);
                    if (row.Complete) Assert.AreEqual("", row.Price);
                    if (row.Available) Assert.IsTrue(row.Matches(sim, f, i, axis == Fare));
#if BENCH
                    displays.Add(string.Join("\t", f, axis, row.Unit, row.Level, page.Name, page.Quality,
                        page.Preview, page.Hint, page.First.Value, page.Second.Value, page.Third.Value, page.Fourth.Value,
                        row.Name, row.Value, row.Caption, row.Count, row.Action, row.Price, row.Building, page.Current,
                        page.RankCount, page.First.Name, page.Second.Name, page.Third.Name, page.Fourth.Name));
#endif
                }
                if (card.Continuous)
                {
                    Assert.AreEqual(HudGesture.Count(card.Level) + " / " + HudGesture.Span(card.Level), card.Count);
                    if (axis == Fare || axis == UpgradeAxis.Bumps || axis == UpgradeAxis.Slalom)
                    {
                        StringAssert.StartsWith(HudText.Cents(sim.FareCents(f, unit)), card.Offer);
                        if (card.Available)
                            StringAssert.Contains(HudText.Cents(sim.PreviewFareCents(f, axis, unit, offer.Target)), card.Offer);
                    }
                }
#if BENCH
                words.Add(string.Join("\t", f, axis, unit, card.Level, card.Name, card.Heading, card.Capacity,
                    card.Observation, card.ServiceTime, card.Offer, card.OfferLabel, card.FutureRate, card.Count,
                    card.Action, card.Cost, card.Footnote, card.Continuous));
#endif
            }

            void All(Facility f, int unit = 0)
            {
                for (int i = 0; i < HudServiceInfo.AxisCount(f); i++)
                {
                    var axis = HudServiceInfo.AxisAt(f, i);
                    int target = f == Gate && axis != Main ? unit : 0;
                    Read(f, axis, unit);
                    while (sim.Level(f, axis, target) < Balance.MaxLevel(f, axis))
                    {
                        Buy(sim, g, f, axis, target);
                        if (axis == Main && sim.Remaining(f) > 0)
                        {
                            Read(f, axis, unit);
                            WaitForOpening(sim, f);
                        }
                        Read(f, axis, unit);
                    }
                    var end = new HudServiceInfo(sim, f, axis, unit);
                    Assert.IsFalse(end.Available);
                    Assert.AreEqual("Niveau maximal", end.Action);
                    Assert.AreEqual("", end.Cost);
                }
                for (int i = 0; i < HudServiceInfo.AxisCount(f); i++) Read(f, HudServiceInfo.AxisAt(f, i), unit);
            }

            for (int season = 1; season <= 2; season++)
            {
                All(Facility.Parking);
                for (int i = 0; i < StationLayout.GateCount; i++) All(Gate, StationLayout.GateIndex(i));
                All(Facility.Rental);
                All(Lift);
                All(School);
                if (sim.ActiveLevel(Facility.Blue) == 0)
                {
                    Buy(sim, g, Facility.Blue);
                    WaitForOpening(sim, Facility.Blue);
                }
                All(Facility.Blue);
                if (season == 2) break;
                sim.ArrivalsEnabled = true;
                for (int i = 0; i < Balance.Hz * 1800 && !sim.Offer(Facility.Season).CanBuy; i++) Tick(sim);
                Buy(sim, g, Facility.Season);
                sim.ArrivalsEnabled = false;
                Assert.AreEqual(2, sim.Season);
                Assert.AreEqual(1, sim.ActiveLevel(Facility.Blue));
            }
            // La Noire peut être construite avant la Rouge, dans les deux catalogues.
            foreach (var f in new[] { Facility.Black, Facility.Red })
            {
                Assert.IsFalse(new HudOfficeOffer(sim, f, 16).Available);
                Assert.IsTrue(new HudOfficeOffer(sim, f, 19).Available);
                Buy(sim, g, f);
                WaitForOpening(sim, f);
                All(f);
                All(f == Facility.Black ? Facility.Violet : Facility.Orange);
            }
            Assert.AreEqual(0, sim.SpentCents);
#if BENCH
            System.IO.File.WriteAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "HudAxes.tsv"), words);
            System.IO.File.WriteAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "HudRows.tsv"), displays);
            Console.WriteLine(words.Count + " fiches et " + displays.Count + " lignes relevées");
#endif
        }
    }
}
