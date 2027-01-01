using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using static Snowlift.StationSimulation;

namespace Snowlift.Tests
{
    public sealed class RestaurantTests
    {
        const Facility F = Facility.Restaurant;
        static void Advance(StationSimulation sim, int ticks)
        {
            for (int i = 0; i < ticks; i++) sim.Step(StepSeconds);
        }

        static void Open(StationSimulation sim)
        {
            sim.Request(sim.Offer(F));
            Advance(sim, 91);
            Assert.AreEqual(2, sim.RestaurantSeats);
        }

        [Test]
        public void ExactPriceDoublePressAndLockedUpgrades()
        {
            var save = new StationSimulation(seedStation:false).Export();
            save.coinsCents = 400000;
            save.arrivals = false;
            var sim = Restore(save);
            Assert.IsFalse(sim.Offer(F, UpgradeAxis.Speed).CanBuy);
            Assert.IsFalse(sim.Offer(F, UpgradeAxis.Fare).CanBuy);
            var offer = sim.Offer(F);
            Assert.AreEqual(save.coinsCents, offer.PriceCents);
            sim.Request(offer);
            sim.Request(offer);
            Advance(sim, 1);
            Assert.Zero(sim.CoinsCents);
            Assert.AreEqual(400000, sim.SpentCents);
            Assert.AreEqual(1, sim.Level(F));
            Assert.Zero(sim.RestaurantSeats);
            Assert.IsFalse(sim.Offer(F, UpgradeAxis.Speed).CanBuy);
            sim = Restore(sim.Export());
            Advance(sim, 90);
            Assert.AreEqual(2, sim.RestaurantSeats);
            Assert.IsFalse(sim.Offer(F).CanBuy);
            Assert.AreEqual(3, HudRowInfo.Rows(sim, F));
        }

        [Test]
        public void LegacyGateSlotsKeepTheirValues()
        {
            var old = new StationSimulation().Export();
            old.version = 7;
            Array.Resize(ref old.levels, 11);
            Array.Resize(ref old.active, 11);
            Array.Resize(ref old.ends, 11);
            Array.Resize(ref old.durations, 11);
            old.levels[1] = old.active[1] = 4;
            old.increments = new int[56];
            old.serviceRemainders = new int[14];
            for (int i = 0; i < 3; i++)
            {
                old.increments[11 + i] = 40 + i;
                old.increments[25 + i] = 80 + i;
                old.serviceRemainders[11 + i] = 130 + i;
            }
            var restored = Restore(old);
            Assert.Zero(restored.Level(F));
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(41 + i, restored.Level(Facility.Tickets, UpgradeAxis.Speed, i + 1));
                Assert.AreEqual(81 + i, restored.Level(Facility.Tickets, UpgradeAxis.Fare, i + 1));
                Assert.AreEqual(130 + i, restored.Export().serviceRemainders[12 + i]);
            }
        }

        [Test]
        public void GuestsAreServedOnceAcrossReloadsAndReturnHome()
        {
            var sim = new StationSimulation(unlimited:true);
            Open(sim);
            bool full = false, bypass = false;
            var seen = new HashSet<VisitState>();
            var meals = new HashSet<long>();
            int departures = 0;
            void Observe(StationEvent e)
            {
                if (e.Kind == StationEventKind.Departed) departures++;
                if (e.Kind != StationEventKind.Meal) return;
                Assert.IsTrue(meals.Add(e.Id));
                Assert.AreEqual(1800, e.AmountCents);
            }
            sim.Happened += Observe;
            for (int tick = 0; tick < 18000; ++tick)
            {
                if (tick == 7600) sim.ArrivalsEnabled = false;
                sim.Step(StepSeconds);
                int seats = 0;
                bool reload = false;
                foreach (var g in sim.Visitors)
                {
                    if (g.State == VisitState.Returning && !meals.Contains(g.Id)) bypass = true;
                    if (g.State < VisitState.ToRestaurant) continue;
                    if (seen.Add(g.State)) reload = true;
                    if (g.RestaurantSeat < 0) continue;
                    int bit = 1 << g.RestaurantSeat;
                    Assert.Zero(seats & bit);
                    seats |= bit;
                    Assert.IsTrue(g.Completed && g.Paid && !g.HasLoan);
                }
                if (!full && seats == 3)
                {
                    full = true;
                    var broken = sim.Export();
                    var pair = broken.visitors.FindAll(g => g.RestaurantSeat >= 0);
                    pair[0].cover = pair[1].cover;
                    Assert.Throws<InvalidDataException>(() => Restore(broken));
                }
                if (reload)
                {
                    sim = Restore(JsonUtility.FromJson<StationSave>(JsonUtility.ToJson(sim.Export())));
                    sim.Happened += Observe;
                }
            }
            Assert.IsTrue(full && bypass);
            Assert.AreEqual(4, seen.Count);
            Assert.Greater(meals.Count, 3);
            Assert.AreEqual(meals.Count, sim.Meals);
            Assert.Greater(departures, 0);
            Assert.Zero(sim.ReservedMeals);
            Assert.Zero(sim.Occupied);
        }

        [TestCase(1,420)]
        [TestCase(2,420)]
        [TestCase(1,103)]
        [TestCase(2,103)]
        public void RushWithCarsAndCoachesClears(int season,int seed)
        {
            var sim = season == 1 ? new StationSimulation(seed,unlimited:true) : SimHighNetworkTests.Second(null,seed:seed);
            sim.ArrivalsEnabled = true;
            if (season == 2)
            {
                SimHighNetworkTests.Buy(sim, Facility.Red);
                SimHighNetworkTests.Buy(sim, Facility.Black);
            }
            for (int i = 0; i < 4; i++)
            {
                foreach (var f in new[] { F, Facility.Parking, Facility.Tickets, Facility.Rental })
                    if (sim.Offer(f).CanBuy) sim.Request(sim.Offer(f));
                sim.Request(sim.Offer(Facility.Rental, UpgradeAxis.Stock));
                Advance(sim, 82);
            }
            SimHighNetworkTests.Buy(sim, Facility.Parking, UpgradeAxis.BusStop);
            SimHighNetworkTests.Buy(sim, Facility.Parking, UpgradeAxis.SchoolBus);
            var paid = new HashSet<long>();
            int high = 0, byBus = 0, own = 0, rental = 0;
            void Observe(StationEvent e)
            {
                if (e.Kind != StationEventKind.Meal) return;
                Assert.IsTrue(paid.Add(e.Id));
                var guest = sim.FindVisitor((int)e.Id);
                Assert.IsTrue(guest.Completed && guest.AtTable && !guest.HasLoan);
                if (guest.ByBus) byBus++;
                if (guest.Equipped) own++; else rental++;
            }
            sim.Happened += Observe;
            for (int i = 0; i < 72000; ++i)
            {
                if (i == 13500) sim.ArrivalsEnabled = false;
                sim.Step(StepSeconds);
                foreach (var a in sim.Visitors)
                {
                    if (a.State < VisitState.ToRestaurant) continue;
                    foreach (var b in sim.Visitors)
                    {
                        if (a == b || !b.Visible || b.IsRiding) continue;
                        if ((a.Position - b.Position).sqrMagnitude < .34f * .34f)
                            Assert.Fail($"Passage trop étroit au pas {i} entre {a.Id} {a.State} {a.Position:F3} " +
                                $"et {b.Id} {b.State} {b.Position:F3}");
                    }
                }
                high = Math.Max(high, sim.ReservedMeals);
                Assert.LessOrEqual(high, 6);
                if (i % 613 == 0)
                {
                    sim = Restore(sim.Export());
                    sim.Happened += Observe;
                }
                if (!sim.ArrivalsEnabled && sim.Visitors.Count == 0) break;
            }
            Debug.Log($"SNOWLIFT REPAS saison {season} · graine {seed} · pointe {high}/6, bus {byBus}, équipés {own}, location {rental}, encore en visite {sim.Visitors.Count}");
            foreach(var g in sim.Visitors)
                if(g.Visible)
                    Console.WriteLine($"visite {g.Id} {g.State} {g.Position:F3} {g.Forward:F2} étape {g.waypoint} vers {(g.waypoint < g.route.Length ? g.route[g.waypoint] : Vector3.zero)} table {g.RestaurantSeat}");
            Assert.Greater(byBus, 0);
            Assert.Greater(own, 0);
            Assert.Greater(rental, 0);
            Assert.AreEqual(6, high);
            Assert.Zero(sim.ReservedMeals);
            Assert.Zero(sim.Visitors.Count);
        }

        [Test]
        public void ExtraTablesWaiterAndMenuChangeRealService()
        {
            var sim = new StationSimulation(unlimited:true);
            Open(sim);
            for (int i = 0; i < 2; i++)
            {
                sim.Request(sim.Offer(F));
                Advance(sim, 43);
                Assert.AreEqual(4 + 2 * i, sim.RestaurantSeats);
                Assert.AreEqual(2, sim.Waiters);
            }
            for (int n = 1; n < 5; n++)
            {
                sim.Request(sim.Offer(F, UpgradeAxis.Speed));
                sim.Request(sim.Offer(F, UpgradeAxis.Fare));
                Advance(sim, 1);
                Assert.Less(RestaurantLayout.Travel(2, n + 1), RestaurantLayout.Travel(2, n));
            }
            Assert.AreEqual(14000, sim.FareCents(F));
            Assert.IsFalse(sim.Offer(F, UpgradeAxis.Speed).CanBuy);
            Assert.IsFalse(sim.Offer(F, UpgradeAxis.Fare).CanBuy);
            Assert.IsFalse(sim.Offer(F).CanBuy);
            Advance(sim, 5400);
            Assert.Greater(sim.Meals, 0);
            Assert.AreEqual(sim.Meals, Restore(sim.Export()).Meals);
        }
    }
}
