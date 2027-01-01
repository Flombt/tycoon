using NUnit.Framework;

namespace Snowlift.Tests
{
    public sealed class HudSeatReading25Tests
    {
        [Test]
        public void M25_LeProchainPalierSansCoutCumule()
        {
            const Facility line = Facility.Turquoise;
            var sim = new StationSimulation(seedStation: false, unlimited: true) { ArrivalsEnabled = false };
            foreach (int level in new[] { 1, 2, 24, 25, 50, 75, 99, 100, 101, 199, 200, 299, 300, 399, 400 })
            {
                while (sim.Level(line) < level)
                {
                    sim.Request(sim.Offer(line));
                    sim.Step(StationSimulation.StepSeconds);
                    Assert.IsTrue(sim.LastAccepted, sim.LastReason);
                }
                // Pendant une pose, le comptage des sièges équipés est prioritaire.
                long end = sim.Tick + 180 * Balance.Hz;
                while (sim.UpdatedChairs(0) < sim.FleetSize(0) && sim.Tick < end)
                    sim.Step(StationSimulation.StepSeconds);
                var row = new HudRowInfo(sim, line, 0);
                var page = new HudPageInfo(sim, line, row);
                Assert.IsFalse(page.LiftChanging, "Pose inachevée au niveau " + level);
                if (level == 400)
                {
                    Assert.IsEmpty(row.Price);
                    StringAssert.DoesNotContain("+1", page.Hint);
                    StringAssert.Contains("Express", page.Preview);
                    continue;
                }
                string goal = level < 100 ? "3 places au niv. 100\nGros palier : 30\u202f000 pièces" :
                    level < 200 ? "4 places au niv. 200\nGros palier : 300\u202f000 pièces" :
                    level < 300 ? "6 places au niv. 300\nGros palier : 2\u202f000\u202f000 pièces" : "Express au niv. 400";
                Assert.AreEqual("Confort · +" + HudText.Cents(StationSimulation.SeatComfortCents(level+1)
                    - StationSimulation.SeatComfortCents(level)) + " à l\u2019arrivée", page.Description);
                Assert.IsEmpty(page.Hint);
                Assert.AreEqual(goal, page.Preview);
                Assert.AreEqual(goal, row.Forecast);
                Assert.AreEqual("Améliorer", row.Action);
                Assert.AreEqual("Confort", page.Third.Name);
            }
        }
    }
}
