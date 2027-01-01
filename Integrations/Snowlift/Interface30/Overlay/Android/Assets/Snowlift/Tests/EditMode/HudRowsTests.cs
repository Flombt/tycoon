using NUnit.Framework;

namespace Snowlift.Tests
{
    public sealed class HudRowsTests
    {
        const Facility Entry = Facility.Tickets;
        const Facility Shop = Facility.Rental;
        const UpgradeAxis Speed = UpgradeAxis.Speed;
        const UpgradeAxis Fare = UpgradeAxis.Fare;

        static StationSimulation New(bool trial = true, long money = 0)
        {
            var sim = new StationSimulation(seedStation: false, unlimited: trial) { ArrivalsEnabled = false };
            if (trial) return sim;
            var state = sim.Export();
            state.coinsCents = money;
            return StationSimulation.Restore(state);
        }

        static void Tick(StationSimulation sim) => sim.Step(StationSimulation.StepSeconds);

        static void Tap(StationSimulation sim, HudGesture gesture, Facility f, int index, bool prices = false)
        {
            var row = new HudRowInfo(sim, f, index, prices);
            Assert.IsTrue(row.Matches(sim, f, index, prices));
            Assert.IsTrue(gesture.Begin(f, row.Axis, row.Unit, sim.Elapsed));
            if (!row.Continuous)
            {
                gesture.Update(sim.Elapsed + 4);
                Assert.IsFalse(sim.Pending, "Un stock ou un chantier ne se répète jamais.");
            }
            Assert.IsTrue(gesture.End(true));
            Assert.IsFalse(row.Matches(sim, f, index, prices));
            Tick(sim);
            Assert.IsTrue(sim.LastAccepted);
            Assert.IsFalse(row.Matches(sim, f, index, prices));
        }

        [Test]
        public void M08_Entry_OneTapPerPhysicalGate_OnlyNextConstructionIsShown()
        {
            var sim = New();
            using var g = new HudGesture(sim);
            int[] gates = { 1, 0, 2, 3, 4 };
            string[] prices = { "200", "3\u202f000", "20\u202f000", "100\u202f000" };
            for (int i = 0; i < gates.Length; i++)
            {
                if (i > 0)
                {
                    var before = new HudRowInfo(sim, Entry, i);
                    Assert.IsTrue(before.Construction);
                    Assert.AreEqual("Construire", before.Action);
                    Assert.AreEqual(prices[i - 1], before.Price);
                    Assert.AreEqual("+1 poste", before.Value);
                    Assert.AreEqual(0, before.Unit);
                    Assert.AreEqual(i + 1, HudRowInfo.Rows(sim, Entry));
                    Assert.AreEqual(-1, HudRowInfo.Index(sim, Entry, Speed, gates[i]));
                    Tap(sim, g, Entry, i);
                    var paid = new HudRowInfo(sim, Entry, i);
                    Assert.IsTrue(paid.Building);
                    Assert.IsFalse(paid.Available);
                    Assert.AreEqual("", paid.Price);
                    Assert.AreEqual("Payé", paid.Caption);
                    Assert.IsTrue(new HudRowInfo(sim, Entry, i - 1).Available);
                    for (int ticks = 0; ticks < 3 * Balance.Hz && sim.Remaining(Entry) > 0; ticks++) Tick(sim);
                    Assert.IsFalse(before.Matches(sim, Entry, i, false));
                    Assert.IsFalse(paid.Matches(sim, Entry, i, false));
                }
                Assert.AreEqual(i + 1, sim.GateCount);
                var row = new HudRowInfo(sim, Entry, i);
                Assert.AreEqual("Guichet " + (i + 1), row.Name);
                Assert.AreEqual(gates[i], row.Unit);
                Assert.AreEqual("4 s", row.Value);
                Assert.AreEqual(Speed, row.Axis);
                Assert.AreEqual("1 / 25", row.Count);
                Assert.AreEqual("40", row.Price);
                Assert.IsFalse(row.Matches(sim, Entry, i, true));
                Tap(sim, g, Entry, i);
                var faster = new HudRowInfo(sim, Entry, i);
                Assert.AreEqual(2, faster.Level);
                Assert.AreEqual("42", faster.Price);
                Assert.AreEqual("3,995 s", faster.Value);
                Assert.AreEqual(1, sim.Level(Entry, Fare, gates[i]));
                Tap(sim, g, Entry, i, true);
                var fare = new HudRowInfo(sim, Entry, i, true);
                Assert.AreEqual("20,25", fare.Value);
                Assert.AreEqual("42", fare.Price);
                Assert.AreEqual(2, sim.Level(Entry, Speed, gates[i]));
                Assert.AreEqual(i, HudRowInfo.Index(sim, Entry, Speed, gates[i]));
                Assert.AreEqual(i, HudRowInfo.Index(sim, Entry, Fare, gates[i]));
                Assert.AreEqual("20,25", new HudPageInfo(sim, Entry, faster, gates[i]).Second.Value);
            }
            Assert.AreEqual(-1, HudRowInfo.Index(sim, Entry, UpgradeAxis.Primary, 0));
            Assert.AreEqual(5, HudRowInfo.Rows(sim, Entry));
            Assert.AreEqual(0, sim.SpentCents);
        }

        [Test]
        public void M08_QualityIsEarnedBySpeed_FareCannotBuyAnAwning()
        {
            var sim = New();
            using var g = new HudGesture(sim);
            var expected = new[] { "À ciel ouvert", "Auvent en toile", "Toit en bois", "Kiosque vitré",
                "Chalet équipé", "Chalet éclairé", "Pavillon", "Prestige" };
            int[] levels = { 1, 25, 50, 75, 100, 200, 300, 400 };
            for (int i = 1; i < 50; i++) Tap(sim, g, Entry, 0, true);
            int gate = StationLayout.GateIndex(0);
            for (int i = 0; i < levels.Length; i++)
            {
                while (sim.Level(Entry, Speed, gate) < levels[i]) Tap(sim, g, Entry, 0);
                var speed = new HudRowInfo(sim, Entry, 0);
                var panel = new HudPageInfo(sim, Entry, speed, gate);
                Assert.AreEqual(i + 1, panel.Rank);
                Assert.AreEqual(8, panel.RankCount);
                Assert.AreEqual(expected[i], panel.Current);
                if (i < levels.Length - 1) StringAssert.Contains(HudPageInfo.Booth(levels[i + 1]), panel.Quality);
                if (i > 0) Assert.AreEqual(1f, speed.Fill);
                Assert.AreEqual(50, sim.Level(Entry, Fare, gate));
            }
            var max = new HudRowInfo(sim, Entry, 0);
            Assert.AreEqual("Maximum", max.Action);
            Assert.AreEqual("100 / 100", max.Count);
            Assert.IsFalse(max.Available);
            Assert.AreEqual("", max.Price);
        }

        [Test]
        public void M08_Stock_ActualInventoriesAndCents_PersistThroughRestore()
        {
            var sim = New(false, 1568000);
            int[] skis = { 12, 16, 20, 26, 32 };
            int[] boards = { 0, 2, 4, 8, 12 };
            string[] price = { "80", "600", "3\u202f000", "12\u202f000", "" };
            for (int i = 0; i < skis.Length; i++)
            {
                var row = new HudRowInfo(sim, Shop, 3);
                Assert.AreEqual(4, HudRowInfo.Rows(sim, Shop));
                Assert.AreEqual(UpgradeAxis.Stock, row.Axis);
                Assert.AreEqual(i + 1, row.Level);
                Assert.AreEqual(price[i], row.Price);
                Assert.IsFalse(row.Continuous);
                var panel = new HudPageInfo(sim, Shop, row);
                Assert.AreEqual(skis[i] + " / " + skis[i], panel.First.Value);
                Assert.AreEqual(boards[i] + " / " + boards[i], panel.Second.Value);
                if (i == skis.Length - 1) break;
                StringAssert.Contains(skis[i + 1] + " paires et " + boards[i + 1] + " planches", panel.Preview);
                using (var gesture = new HudGesture(sim)) Tap(sim, gesture, Shop, 3);
                sim = StationSimulation.Restore(sim.Export());
            }
            Assert.AreEqual(0, sim.CoinsCents);
            Assert.AreEqual(1568000, sim.SpentCents);
            Assert.IsFalse(new HudRowInfo(sim, Shop, 3).Available);
            Assert.AreEqual(1, sim.Level(Shop, Speed));
            Assert.AreEqual(1, sim.Level(Shop, Fare));
        }

        [Test]
        public void M08_Stock_SoldOutFollowsReservations_AndNewBoardsReachVisitors()
        {
            var balance = new Balance();
            balance.skiStock[0] = 1;
            var sim = new StationSimulation(seedStation: false, unlimited: true, balance: balance);
            for (int i = 0; i < 180 * Balance.Hz && !sim.StockBlocked; i++) Tick(sim);
            Assert.IsTrue(sim.StockBlocked);
            var view = new HudPageInfo(sim, Shop, new HudRowInfo(sim, Shop, 3));
            Assert.AreEqual("0 / 1", view.First.Value);
            StringAssert.Contains("Stock épuisé", view.Hint);
            using var gesture = new HudGesture(sim);
            Tap(sim, gesture, Shop, 3);
            Assert.IsFalse(sim.StockBlocked);
            for (int i = 0; i < 180 * Balance.Hz && sim.StockCommitted(GearKind.Snowboard) == 0; i++) Tick(sim);
            Assert.Greater(sim.StockCommitted(GearKind.Snowboard), 0);
            var boardOwner = sim.FindVisitor(sim.LoanOwner(GearKind.Snowboard, 1));
            Assert.IsNotNull(boardOwner);
            Assert.AreEqual("Loue une planche", HudText.Journey(boardOwner));
            var fare = new HudPageInfo(sim, Shop, new HudRowInfo(sim, Shop, 2));
            Assert.AreEqual(sim.StockAvailable(GearKind.Snowboard) + " / 2", fare.Second.Value);
            StringAssert.Contains(HudText.Cents(sim.RentalPriceCents(GearKind.Snowboard)), fare.Preview);
            StringAssert.Contains(HudText.Cents(sim.PreviewRentalCents(GearKind.Snowboard, Fare, 2)), fare.Preview);
            Assert.AreEqual(sim.RentalWaiting.ToString(), fare.Fourth.Value);
        }

        [Test]
        public void M08_OneCentMissing_DisabledRowKeepsPrice_StaleRowsCannotCrossProfiles()
        {
            var sim = New(false, 7999);
            var stock = new HudRowInfo(sim, Shop, 3);
            Assert.AreEqual("80", stock.Price);
            Assert.AreEqual("", stock.Missing);
            Assert.AreEqual(1, stock.MissingCents);
            Assert.IsTrue(stock.Insufficient);
            Assert.IsFalse(stock.Available);
            Assert.IsEmpty(new HudPageInfo(sim, Shop, stock).Hint);
            var trial = New();
            var other = New();
            var ready = new HudRowInfo(trial, Shop, 3);
            Assert.AreEqual(stock.Price, ready.Price);
            Assert.IsTrue(ready.Available);
            Assert.IsFalse(ready.Insufficient);
            Assert.IsFalse(ready.Matches(other, Shop, 3, false));
            Assert.IsFalse(ready.Matches(trial, Shop, 2, false));
            var price = new HudRowInfo(trial, Facility.Parking, 2);
            Assert.IsFalse(price.Matches(trial, Shop, 2, false));
        }

        [Test]
        public void M08_SwipeTolerance_IsShared_AndLeavesNoPendingHoldAtAnyFrameRate()
        {
            Assert.IsFalse(HudPointer.Moved(0, 8));
            Assert.IsFalse(HudPointer.Moved(-4, 6));
            Assert.IsTrue(HudPointer.Moved(0, 8.001f));
            Assert.IsTrue(HudPointer.Moved(-6, -6));
            foreach (int fps in new[] { 24, 30, 60, 90, 120 })
            {
                var sim = New();
                using var g = new HudGesture(sim);
                var speed = new HudRowInfo(sim, Entry, 0);
                Assert.IsTrue(g.Begin(Entry, speed.Axis, speed.Unit, 0));
                for (int i = 1; i <= fps && !sim.Pending; i++) g.Update(i / (double)fps);
                Assert.IsTrue(sim.Pending);
                if (HudPointer.Moved(0, -9)) g.Cancel();
                Assert.IsFalse(g.End(true));
                Tick(sim);
                Assert.IsFalse(sim.Pending);
                Assert.AreEqual(1, sim.Level(Entry, Speed, speed.Unit));
            }
        }

        [Test]
        public void M09_RowCanBeRevealed_InTheEditorAndAtLargeSizes()
        {
            // Le panneau de 360 × 270 correspond à la fenêtre paysage 640 × 480.
            // Le bandeau, la marge basse et la zone du nom laissent 146 unités.
            float offset = HudPointer.RevealOffset(0, 184, 247, 146, 385);
            Assert.AreEqual(101, offset);
            Assert.GreaterOrEqual(184 - offset, 0);
            Assert.LessOrEqual(247 - offset, 146);
            Assert.AreEqual(239, HudPointer.RevealOffset(0, 322, 385, 146, 385));
            Assert.AreEqual(184, HudPointer.RevealOffset(239, 184, 247, 146, 385));
            Assert.AreEqual(0, HudPointer.RevealOffset(0, 315, 372, 387, 372));
            Assert.AreEqual(182, HudPointer.RevealOffset(0, 489, 581, 399, 581));
            Assert.AreEqual(182, HudPointer.RevealOffset(182, 489, 581, 399, 581));
        }

        [Test]
        public void M09_LastMinuteUsesRealSales_OnlyTheRelevantService_AndExpires()
        {
            var sim = new StationSimulation(unlimited: true);
            var minute = new HudMinute(sim);
            sim.Happened += minute.Record;
            long fees = 0;
            int bookings = 0, arrivals = 0, firstSale = -1;
            sim.Happened += e =>
            {
                if (e.Kind == StationEventKind.Ticket)
                {
                    if (firstSale < 0) firstSale = (int)e.Tick;
                    fees += e.AmountCents;
                }
                if (e.Kind == StationEventKind.Rental) bookings++;
                if (e.Kind == StationEventKind.Arrived) arrivals++;
            };
            for (int i = 0; i < Balance.Hz * 50; i++)
            {
                Tick(sim);
                minute.Sync();
            }
            Assert.Greater(fees, 0);
            Assert.Greater(bookings, 0);
            Assert.Greater(arrivals, 0);
            Assert.AreEqual(fees, minute.RevenueCents(Entry));
            Assert.AreEqual(bookings, minute.Count(Shop));
            Assert.AreEqual(arrivals, minute.Count(Facility.Parking));
            Assert.AreEqual(sim.Refused, minute.Refused);
            var view = new HudPageInfo(sim, Entry, new HudRowInfo(sim, Entry, 0), StationLayout.GateIndex(0), minute);
            Assert.AreEqual("Gain/min", view.First.Name);
            Assert.AreEqual(HudText.Cents(fees), view.First.Value);
            while (sim.Tick < firstSale + 60 * Balance.Hz - 1) Tick(sim);
            minute.Sync();
            Assert.AreEqual(fees, minute.RevenueCents(Entry));
            Tick(sim);
            minute.Sync();
            Assert.Less(minute.RevenueCents(Entry), fees);
            var fresh = new HudMinute(sim);
            Assert.AreEqual(0, fresh.RevenueCents(Entry));
            Assert.AreEqual(0, fresh.Refused);
        }
    }
}
