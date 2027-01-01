using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Snowlift.Tests
{
    public sealed class HudServiceTests
    {
        static void Tick(StationSimulation sim)
        {
            sim.Step(StationSimulation.StepSeconds);
        }

        static void Tap(StationSimulation sim, HudGesture gesture, Facility facility)
        {
            Assert.IsTrue(gesture.Begin(facility, sim.Elapsed), facility.ToString());
            Assert.IsTrue(gesture.End(true));
            Tick(sim);
            Assert.IsTrue(sim.LastAccepted);
        }

        [Test]
        public void Cards_OneGateSeparateFromStatus_ExactBalanceAndWaiting()
        {
            var sim = new StationSimulation();
            var card = new HudServiceInfo(sim, Facility.Tickets);
            Assert.AreEqual("Guichets", card.Name);
            Assert.AreEqual("1 ouvert", card.Capacity);
            Assert.AreEqual("200", card.Cost);
            Assert.AreEqual("4 s par forfait", card.ServiceTime);
            Assert.AreEqual("Après travaux", card.OfferLabel);
            Assert.AreEqual("2 guichets ouverts", card.Offer);
            Assert.AreEqual("Forfait à 20 pièces", card.FutureRate);
            Assert.AreEqual("", card.Count);
            Assert.AreEqual("", card.Footnote);
            Assert.IsFalse(card.Available);
            using var gesture = new HudGesture(sim);
            Assert.IsFalse(gesture.Begin(Facility.Tickets, 0));
            Assert.IsFalse(sim.Pending);
            var save = sim.Export();
            save.coins = 200;
            var exact = StationSimulation.Restore(save);
            using var g = new HudGesture(exact);
            Tap(exact, g, Facility.Tickets);
            card = new HudServiceInfo(exact, Facility.Tickets);
            Assert.AreEqual(0, exact.Coins - exact.Earned);
            Assert.AreEqual("1 ouvert", card.Capacity);
            Assert.AreEqual("Travaux en cours", card.Action);
            StringAssert.EndsWith("NIV. 1 SUR 5", card.Heading);
            StringAssert.EndsWith(" %", card.Count);
            StringAssert.StartsWith("Payé", card.Footnote);
            Assert.AreEqual("2 guichets ouverts", card.Offer);
            Assert.AreEqual("Forfait à 20 pièces", card.FutureRate);
            Assert.IsFalse(card.Available);
            Assert.AreEqual("", card.Cost);
            while (exact.Remaining(Facility.Tickets) > 0) Tick(exact);
            card = new HudServiceInfo(exact, Facility.Tickets);
            Assert.AreEqual("2 ouverts", card.Capacity);
            StringAssert.EndsWith("NIV. 2 SUR 5", card.Heading);
            Assert.AreEqual("3 guichets ouverts", card.Offer);
            Assert.AreEqual("Forfait à 20 pièces", card.FutureRate);
            Assert.AreEqual("3\u202f000", card.Cost);
            Assert.IsTrue(card.Insufficient);
        }

        [Test]
        public void Cards_OnlyTheOpenCounterChangesTodaysTariffAndDuration()
        {
            foreach (var f in new[] { Facility.Tickets, Facility.Rental })
            {
                var sim = new StationSimulation(unlimited: true);
                using var gesture = new HudGesture(sim);
                for (int level = 1; level < Balance.MaxLevel(f); level++)
                {
                    var before = new HudServiceInfo(sim, f);
                    Assert.AreEqual("Après travaux", before.OfferLabel);
                    Assert.IsTrue(before.Available);
                    int rate = f == Facility.Tickets ? sim.TicketIncome : sim.RentalIncome;
                    StringAssert.StartsWith("Tarif " + rate + " pièces", before.Footnote);
                    Tap(sim, gesture, f);
                    while (sim.Remaining(f) > 0)
                    {
                        var during = new HudServiceInfo(sim, f);
                        Assert.AreEqual(before.Heading, during.Heading);
                        Assert.AreEqual(before.Capacity, during.Capacity);
                        Assert.AreEqual(before.ServiceTime, during.ServiceTime);
                        Assert.AreEqual(before.Offer, during.Offer);
                        Assert.AreEqual(before.FutureRate, during.FutureRate);
                        Assert.IsFalse(during.Available);
                        Tick(sim);
                    }
                    var after = new HudServiceInfo(sim, f);
                    int paid = f == Facility.Tickets ? sim.TicketIncome : sim.RentalIncome;
                    StringAssert.EndsWith("à " + paid + " pièces", before.FutureRate);
                    StringAssert.StartsWith("Tarif " + paid + " pièces", after.Footnote);
                    StringAssert.EndsWith("NIV. " + (level + 1) + " SUR " + Balance.MaxLevel(f), after.Heading);
                    if (level + 1 == Balance.MaxLevel(f))
                    {
                        Assert.AreEqual("En service", after.OfferLabel);
                        Assert.AreEqual("Niveau maximal", after.Action);
                        Assert.IsFalse(after.Available);
                    }
                }
            }
        }

        [Test]
        public void Cards_CostsAndCaps_AllSixServices_BothSeasons()
        {
            var cases = new HashSet<string>();
            var sim = new StationSimulation(unlimited: true);
            using var g = new HudGesture(sim);
            void Read(Facility f)
            {
                var v = new HudServiceInfo(sim, f);
                var offer = sim.Offer(f);
                if (offer.CanBuy)
                {
                    Assert.AreEqual(HudText.Cents(offer.PriceCents), v.Cost);
                    if (f == Facility.Turquoise) Assert.AreEqual("Améliorer", v.Action);
                }
                Assert.IsFalse(v.Insufficient);
                if (offer.Level == Balance.MaxLevel(f) && sim.ActiveLevel(f) == offer.Level)
                {
                    Assert.IsFalse(v.Available);
                    Assert.AreEqual("Niveau maximal", v.Action);
                    Assert.AreEqual(1f, v.Fraction);
                    Assert.AreEqual("", v.Cost);
                }
                cases.Add(string.Join("\t", v.Name, v.Capacity, v.Heading, v.Observation, v.Offer,
                    v.Count, v.Action, v.Cost, v.Footnote, v.ServiceTime, v.OfferLabel, v.FutureRate));
            }

            void BuyAll(Facility f)
            {
                Read(f);
                for (int level = 2; level <= Balance.MaxLevel(f); level++)
                {
                    Tap(sim, g, f);
                    Read(f);
                    while (sim.Remaining(f) > 0) Tick(sim);
                    Read(f);
                }
            }

            for (int season = 1; season <= 2; season++)
            {
                BuyAll(Facility.Tickets);
                BuyAll(Facility.Rental);
                BuyAll(Facility.Parking);
                BuyAll(Facility.Turquoise);
                Assert.AreEqual(0, sim.Spent);
                if (season == 2) break;
                Tap(sim, g, Facility.Blue);
                for (int i = 0; i < 30 * 1800 && !sim.Offer(Facility.Season).CanBuy; i++) Tick(sim);
                Tap(sim, g, Facility.Season);
                Assert.AreEqual(2, sim.Season);
            }

            Read(Facility.Violet);
            Read(Facility.Orange);
            Tap(sim, g, Facility.Black);
            while (sim.Remaining(Facility.Black) > 0) Tick(sim);
            BuyAll(Facility.Violet);
            Tap(sim, g, Facility.Red);
            while (sim.Remaining(Facility.Red) > 0) Tick(sim);
            BuyAll(Facility.Orange);
            Assert.AreEqual(0, sim.Spent);
#if BENCH
            System.IO.File.WriteAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "ServiceMetrics.tsv"), cases);
#endif
        }

        [Test]
        public void M10_OneStepPerTickAtFullSpeed_NoBacklogOnHitch()
        {
            int target = 0, early = 0;
            foreach (int fps in new[] { 30, 60, 120 })
            foreach (int speed in new[] { 1, 2, 4 })
            {
                var sim = new StationSimulation(seedStation: false, unlimited: true) { ArrivalsEnabled = false };
                using var g = new HudGesture(sim);
                Assert.IsTrue(g.Begin(Facility.Turquoise, 0));
                double start = 0, end = 0;
                for (int frame = 1; frame <= fps * 9; frame++)
                {
                    int level = sim.Level(Facility.Turquoise);
                    double t = frame / (double)fps;
                    g.Update(t);
                    // La simulation n'a pas nécessairement un pas à chaque affichage.
                    int ticks = frame * 30 * speed / fps - (frame - 1) * 30 * speed / fps;
                    for (int n = 0; n < ticks; n++) Tick(sim);
                    g.Presented(t);
                    int current = sim.Level(Facility.Turquoise);
                    Assert.LessOrEqual(current, level + 1);
                    if (frame == fps)
                    {
                        if (early == 0) early = current;
                        Assert.AreEqual(early, current, "Même démarrage en temps réel avant le premier palier");
                    }
                    if (current == level) continue;
                    HudGestureTests.ConfirmNext(sim, g, t);
                    if (current == 120) start = t;
                    if (current == 170) end = t;
                }
                Assert.AreEqual(1d / 30, (end - start) / 50, .0008, $"{fps} Hz ×{speed}");
                int before = sim.Level(Facility.Turquoise);
                if (target == 0) target = before;
                // À 9 s, cinq pauses sont comptées depuis la première image du palier.
                // Leur présentation varie d'au plus un tick par palier selon la cadence.
                Assert.LessOrEqual(Math.Abs(target - before), 4, $"{fps} Hz ×{speed}");
                g.Update(9.5); Tick(sim); g.Presented(9.5);
                Assert.AreEqual(before + 1, sim.Level(Facility.Turquoise));
                g.Update(9.53); Tick(sim); g.Presented(9.53);
                Assert.AreEqual(before + 1, sim.Level(Facility.Turquoise));
            }
        }
    }
}
