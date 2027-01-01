using System;
using NUnit.Framework;
using KeyCode = UnityEngine.KeyCode;

namespace Snowlift.Tests
{
    public sealed class HudGestureTests
    {
        const Facility Lift = Facility.Turquoise;

        static void Tick(StationSimulation sim)
        {
            sim.Step(StationSimulation.StepSeconds);
        }

        static StationSimulation Empty(int budget, bool trial = false, int cents = 0)
        {
            var sim = new StationSimulation(seedStation: false, unlimited: trial) { ArrivalsEnabled = false };
            if (trial) return sim;
            var save = sim.Export();
            save.coinsCents = budget * 100L + cents;
            return StationSimulation.Restore(save);
        }

        static void Tap(StationSimulation sim, HudGesture gesture, int n)
        {
            for (int i = 0; i < n; i++)
            {
                Assert.IsTrue(gesture.Begin(Lift, i));
                Assert.IsTrue(gesture.End(true));
                Tick(sim);
                Assert.IsTrue(sim.LastAccepted);
            }
        }

        [Test]
        public void E12_FirstStepAfter320ms_NoCatchUp_NoDelayedCharge()
        {
            var sim = Empty(20);
            using var g = new HudGesture(sim);
            Assert.IsTrue(g.Begin(Lift, 0));
            g.Update(.319);
            Tick(sim);
            Assert.AreEqual(20, sim.Coins);
            g.Update(.320);
            Assert.IsTrue(g.Waiting);
            Assert.IsFalse(g.End(true));
            Tick(sim);
            Assert.AreEqual(20, sim.Coins, "Une levée avant le tick a annulé l'intention");
            Assert.IsTrue(g.Begin(Lift, 1));
            g.Update(9);
            g.Update(10);
            Tick(sim);
            Assert.AreEqual(0, sim.CoinsCents, "L'image lente ne crée aucune dette");
            g.Cancel();
            for (int i = 0; i < 10; i++) { g.Update(10 + i); Tick(sim); }
            Assert.AreEqual(0, sim.CoinsCents);
        }

        [Test]
        public void E12_TapOnlyOnRelease_AllOtherFacilitiesRequireFreshGesture()
        {
            var sim = Empty(500);
            using var g = new HudGesture(sim);
            Assert.IsTrue(g.Begin(Lift, 0));
            Assert.IsFalse(g.End(false));
            Assert.IsFalse(sim.Pending);
            Assert.IsTrue(g.Begin(Lift, .2));
            Assert.IsFalse(sim.Pending);
            Assert.IsTrue(g.End(true));
            Assert.IsFalse(g.Begin(Lift, .21));
            Assert.IsFalse(g.End(true));
            Tick(sim);
            Assert.AreEqual(48000, sim.CoinsCents);
            Assert.IsTrue(g.Begin(Facility.Tickets, 1));
            g.Update(10);
            Assert.IsFalse(sim.Pending);
            Assert.IsTrue(g.End(true));
            Tick(sim);
            Assert.AreEqual(28000, sim.CoinsCents);
            Assert.AreEqual(1, sim.GateCount);
            Assert.IsFalse(g.Begin(Facility.Tickets, 11));
            for (int i = 0; i < 60; i++) { g.Update(12 + i); Tick(sim); }
            Assert.AreEqual(2, sim.GateCount);
            Assert.AreEqual(28000, sim.CoinsCents);
        }

        // Barème de référence indépendant pour les axes de ce scénario.
        internal static int Price(UpgradeAxis axis, int from)
        {
            if (axis == UpgradeAxis.Primary) return Price(axis, from, 10, .12);
            if (axis == UpgradeAxis.Bumps || axis == UpgradeAxis.Slalom) return Price(axis, from, 6, .10);
            return Price(axis, from, 20, .25);
        }

        internal static int Price(UpgradeAxis axis, int from, double start, double rate)
        {
            if (axis == UpgradeAxis.Primary)
            {
                if (from == 99) return 3000000;
                if (from == 199) return 30000000;
                if (from == 299) return 200000000;
            }
            int x = from - 1;
            int points = x + Math.Max(0, from - 25) + Math.Max(0, from - 50) +
                Math.Max(0, from - 75) + Math.Max(0, from - 100) +
                2 * Math.Max(0, from - 200) + 3 * Math.Max(0, from - 300);
            double raw = 100 * (Math.Min(60, 2 + .08 * x + .0015 * x * x) * (start + rate * points));
            double quantum = raw < 2000 ? 10 : 5 * Math.Pow(10, Math.Floor(Math.Log10(raw)) - 2);
            return (int)(Math.Round(raw / quantum) * quantum);
        }

        internal static void ConfirmNext(StationSimulation game, HudGesture hold, double time)
        {
            int n = game.Level(Lift);
            if (n != 99 && n != 199 && n != 299 || hold.Pressed && !hold.Repeating) return;
            if (hold.Pressed && hold.Repeating && hold.Waiting) return;
            // Une pression volontaire peut désormais rester enfoncée sur le palier.
            Assert.IsFalse(hold.Pressed || game.Pending);
            Assert.IsFalse(hold.End(true));
            Assert.IsTrue(hold.Begin(Lift, time));
        }

        static int Total(int to)
        {
            int sum = 0;
            for (int i = 1; i < to; i++) sum += Price(UpgradeAxis.Primary, i);
            return sum;
        }

        [Test]
        public void E12_BalanceAtEachGate_NoJump_NoRestart()
        {
            foreach (int target in new[] { 25, 50, 75, 100, 200, 300, 400 })
            foreach (int missing in new[] { 0, 1 })
            {
                var sim = Empty(0, cents: Total(target) - missing);
                using var g = new HudGesture(sim);
                Tap(sim, g, target - 2);
                Assert.AreEqual(Price(UpgradeAxis.Primary, target - 1) - missing, sim.CoinsCents);
                bool allowed = g.Begin(Lift, 500);
                Assert.AreEqual(missing == 0, allowed);
                if (!allowed) Assert.AreEqual("", new HudServiceInfo(sim, Lift).Footnote);
                for (int i = 0; i < 90; i++)
                {
                    double now = 500 + i / 30d;
                    g.Update(now); Tick(sim); g.Presented(now);
                }
                Assert.AreEqual(target - missing, sim.Level(Lift));
                Assert.IsFalse(g.Pressed);
                Assert.IsFalse(g.End(true));
                if (target == 100 && allowed)
                {
                    sim.ArrivalsEnabled = true;
                    for (int i = 0; i < 3000 && sim.CoinsCents == 0; i++) { g.Update(504 + i / 30d); Tick(sim); }
                    Assert.Greater(sim.CoinsCents, 0);
                    g.Update(610);
                    Tick(sim);
                    Assert.AreEqual(100, sim.Level(Lift), "Une vente ne réactive pas le geste");
                }
            }
        }

        [Test]
        public void M10_ReleaseBeforeAndAfterEveryMilestone_CancelsOnlyUnpaidSteps()
        {
            foreach (int speed in new[] { 1, 2, 4 })
            {
                var sim = Empty(0, cents: Total(400));
                using var hold = new HudGesture(sim);
                foreach (int target in new[] { 25, 50, 75, 100, 200, 300, 400 })
                {
                    Tap(sim, hold, target - sim.Level(Lift) - 1);
                    double t = target * 10d;
                    Assert.IsTrue(hold.Begin(Lift, t));
                    hold.Update(t + .320);
                    Assert.IsTrue(hold.Waiting);
                    Assert.IsFalse(hold.End(true));
                    for (int i = 0; i < speed; i++) Tick(sim);
                    Assert.AreEqual(target - 1, sim.Level(Lift));
                    Assert.AreEqual(Total(target - 1), sim.SpentCents);

                    Assert.IsTrue(hold.Begin(Lift, t + 1));
                    hold.Update(t + 1.320);
                    for (int i = 0; i < speed; i++) Tick(sim);
                    // La première présentation arrive 80 ms après la demande.
                    // Le délai part de cette image. La centaine garde le compteur plein 300 ms.
                    double delay=target%100==0?.300:.200;
                    hold.Presented(t + 1.400);
                    hold.Update(t + 1.400 + delay - .001);
                    Assert.IsFalse(sim.Pending);
                    Assert.AreEqual(target, sim.Level(Lift));
                    Assert.AreEqual(HudGesture.Span(target), HudGesture.Count(target));
                    hold.Update(t + 1.400 + delay);
                    Assert.AreEqual(target < 400, hold.Waiting);
                    Assert.IsFalse(hold.End(true));
                    hold.Update(t + 1.7);
                    for (int i = 0; i < speed; i++) Tick(sim);
                    Assert.AreEqual(target, sim.Level(Lift));
                    Assert.AreEqual(Total(target), sim.SpentCents);
                    Assert.IsFalse(sim.Pending);
                    Assert.IsFalse(hold.Pressed);
                }
            }
        }

        [Test]
        public void M10_TimeTo25_100_400_SinglePaidStepPerFrame()
        {
            foreach (int fps in new[] { 30, 60, 120 })
            foreach (int speed in new[] { 1, 2, 4 })
            {
                var sim = Empty(0, cents: Total(400));
                using var hold = new HudGesture(sim);
                Assert.IsTrue(hold.Begin(Lift, 0));
                double t25 = 0, t100 = 0, t400 = 0, last = 0, pause = double.MaxValue;
                int steps = 0;
                for (int i = 1; i <= 25 * fps && hold.Pressed; i++)
                {
                    double now = i / (double)fps;
                    int previous = sim.Level(Lift);
                    hold.Update(now);
                    int ticks = i * 30 * speed / fps - (i - 1) * 30 * speed / fps;
                    for (int j = 0; j < ticks; j++) Tick(sim);
                    hold.Presented(now);
                    if (sim.Level(Lift) != previous) ConfirmNext(sim, hold, now);
                    int current = sim.Level(Lift);
                    if (current == previous) continue;
                    Assert.AreEqual(previous + 1, current);
                    if (HudGesture.Milestone(previous)) pause = Math.Min(pause, now - last);
                    if (current == 25) t25 = now;
                    if (current == 100) t100 = now;
                    if (current == 400) t400 = now;
                    steps++;
                    last = now;
                }
                string report = $"M10 {fps} Hz ×{speed} · 25 {t25:0.000} s · 100 {t100:0.000} s · 400 {t400:0.000} s · pause min {pause:0.000} s · {steps} achats";
#if BENCH
                Console.WriteLine(report);
#else
                TestContext.WriteLine(report);
#endif
                Assert.AreEqual(1.800, t25, 1d / 30 + 1e-8, report);
                Assert.AreEqual(5.100, t100, 1d / 30 + 1e-8, report);
                Assert.AreEqual(17.900, t400, 1d / 30 + 1e-8, report);
                Assert.AreEqual(399, steps, report);
                Assert.AreEqual(Total(400), sim.SpentCents, report);
                Assert.GreaterOrEqual(pause, HudGesture.MilestoneDelay - 1e-8, report);
                Assert.IsFalse(hold.End(true));
                Assert.IsFalse(sim.Pending);
            }
        }

        [Test]
        public void E12_ConfirmedMilestonesAndUnitPrices_24To120Hz_NormalAndTrial()
        {
            foreach (int fps in new[] { 24, 30, 45, 60, 90, 120 })
            foreach (int speed in new[] { 1, 2, 4 })
            foreach (bool trial in new[] { false, true })
            {
                int total = Total(400);
                var sim = Empty(0, trial, total);
                using var g = new HudGesture(sim);
                Assert.IsTrue(g.Begin(Lift, 0));
                double last = 0, firstPair = 0, fastStart = 0, highSpeed = 0;
                int count = 0, milestones = 0;
                for (int i = 1; i <= 45 * fps && g.Pressed; i++)
                {
                    int oldLevel = sim.Level(Lift);
                    long coins = sim.CoinsCents;
                    double now = i / (double)fps;
                    g.Update(now);
                    int ticks = i * 30 * speed / fps - (i - 1) * 30 * speed / fps;
                    for (int nTick = 0; nTick < ticks; nTick++) Tick(sim);
                    g.Presented(now);
                    if (sim.Level(Lift) != oldLevel) ConfirmNext(sim, g, now);
                    int n = sim.Level(Lift);
                    if (n == oldLevel) continue;
                    count++;
                    Assert.AreEqual(oldLevel + 1, n);
                    Assert.AreEqual(trial ? 0 : Price(UpgradeAxis.Primary, oldLevel), coins - sim.CoinsCents);
                    if (HudGesture.Milestone(oldLevel))
                    {
                        Assert.GreaterOrEqual(now - last, (oldLevel%100==0?.280:.200) - 1e-8);
                        Assert.AreEqual(1, HudGesture.Count(n));
                    }
                    if (HudGesture.Milestone(n))
                    {
                        milestones++;
                        Assert.AreEqual(n <= 100 ? 25 : 100, HudGesture.Count(n));
                    }
                    if (n == 2) Assert.GreaterOrEqual(now, HudGesture.Delay - 1e-8);
                    if (n == 3) firstPair = now - last;
                    if (n == 120) fastStart = now;
                    if (n == 170) highSpeed = (now - fastStart) / 50;
                    last = now;
                }
                string log = $"{fps} Hz ×{speed}, essai {trial}, début {firstPair:0.000} s, moyenne rapide {highSpeed * 1000:0.00} ms, niveau 400 en {last:0.000} s";
#if BENCH
                Console.WriteLine(log);
#else
                TestContext.WriteLine(log);
#endif
                Assert.Greater(firstPair, highSpeed * 2);
                Assert.AreEqual(Math.Max(1d / 30, 1d / fps), highSpeed, .0009, log);
                Assert.AreEqual(399, count);
                Assert.AreEqual(7, milestones);
                Assert.AreEqual(trial ? 0 : total, sim.SpentCents);
                Assert.AreEqual(0, sim.CoinsCents);
                Assert.IsFalse(sim.Pending);
                Assert.IsFalse(g.Begin(Lift, 50));
            }
        }

        [Test]
        public void E12_SpaceAndEnterCannotRestartUponRefocusOrTransferToAnotherCard()
        {
            foreach (var key in new[] { KeyCode.Space, KeyCode.Return, KeyCode.KeypadEnter })
            {
                var sim = Empty(50);
                var keys = new HudActivationKeys();
                using var first = new HudGesture(sim);
                Assert.IsTrue(keys.Press(key, true));
                Assert.IsTrue(first.Begin(Lift, 0));
                first.Update(.32);
                Tick(sim);
                Assert.AreEqual(2, sim.Level(Lift));
                first.Update(.52);
                Assert.IsTrue(first.Waiting);
                // Blur, second contact ou fermeture avant le prochain tick.
                first.Cancel();
                Tick(sim);
                Assert.AreEqual(2, sim.Level(Lift));
                Assert.AreEqual(3000, sim.CoinsCents);
                using var second = new HudGesture(sim);
                for (int frame = 0; frame < 60; frame++)
                {
                    keys.Observe(key, true, false);
                    if (keys.Press(key, false)) second.Begin(Lift, 1 + frame / 30d);
                    second.Update(1 + frame / 30d);
                    Tick(sim);
                }
                Assert.IsFalse(second.End(true));
                Tick(sim);
                Assert.AreEqual(3000, sim.CoinsCents);
                keys.Release(key);
                Assert.IsFalse(keys.Any);
                Assert.IsTrue(keys.Press(key, true));
                Assert.IsTrue(second.Begin(Lift, 4));
                keys.Release(key);
                Assert.IsTrue(second.End(true));
                Tick(sim);
                Assert.AreEqual(3, sim.Level(Lift));
                Assert.AreEqual(900, sim.CoinsCents);
            }
        }

        [Test]
        public void E12_OverlappingKeysAndLostKeyUpRequireANewPhysicalPress()
        {
            var keys = new HudActivationKeys();
            Assert.IsFalse(keys.Press(KeyCode.Tab, true));
            Assert.IsFalse(keys.Any);
            Assert.IsTrue(keys.Press(KeyCode.Space, true));
            Assert.IsFalse(keys.Press(KeyCode.Return, true));
            keys.Release(KeyCode.Space);
            Assert.IsFalse(keys.Press(KeyCode.Return, false));
            keys.Observe(KeyCode.Return, false, true);
            Assert.IsFalse(keys.Any);
            Assert.IsTrue(keys.Press(KeyCode.Space, false));
            // La levée a eu lieu pendant la suspension. Un événement répété n'est pas un front.
            keys.Observe(KeyCode.Space, false, false);
            Assert.IsFalse(keys.Press(KeyCode.Space, false));
            keys.Observe(KeyCode.Space, false, false);
            Assert.IsTrue(keys.Press(KeyCode.Space, true));
            Assert.IsFalse(keys.Press(KeyCode.Space, true));
            keys.Release(KeyCode.Space);
            Assert.IsFalse(keys.Any);
        }

        [Test]
        public void E12_CadenceIsRealTimeAndNotScaledBySimulationSpeed()
        {
            Assert.AreEqual(.320, HudGesture.Delay);
            Assert.AreEqual(.200, HudGesture.MilestoneDelay);
            Assert.GreaterOrEqual(HudGesture.HundredDelay,.280);
            Assert.AreEqual(.170, HudGesture.Cadence(.320), 1e-8);
            Assert.AreEqual(.0675, HudGesture.Cadence(1.070), 1e-8);
            Assert.AreEqual(1d / 30, HudGesture.Cadence(1.820), 1e-8);
            Assert.AreEqual(1d / 30, HudGesture.Cadence(10), 1e-8);
            int baseline = -1;
            foreach (int speed in new[] { 1, 2, 4 })
            {
                var sim = Empty(0, true);
                using var g = new HudGesture(sim);
                g.Begin(Lift, 0);
                for (int frame = 1; frame <= 180; frame++)
                {
                    g.Update(frame / 30d);
                    for (int i = 0; i < speed; i++) Tick(sim);
                    g.Presented(frame / 30d);
                }
                if (baseline < 0) baseline = sim.Level(Lift);
                Assert.AreEqual(baseline, sim.Level(Lift));
                g.End(true);
                Tick(sim);
                Assert.AreEqual(baseline, sim.Level(Lift));
            }
        }

        [Test]
        public void E12_ProfileSwitchAndDismissCannotReplayPendingInput()
        {
            var trial = Empty(0, true);
            var normal = Empty(20);
            using (var g = new HudGesture(trial))
            {
                g.Begin(Lift, 1);
                g.Update(1.32);
                Assert.IsTrue(trial.Pending);
            }
            Tick(trial); Tick(normal);
            Assert.AreEqual(1, trial.Level(Lift));
            using var press = new HudGesture(normal);
            press.Begin(Lift, 2);
            press.End(true);
            press.Cancel();
            Tick(normal);
            Assert.IsFalse(normal.Pending);
            Assert.AreEqual(20, normal.Coins);
        }

        [Test]
        public void NamesRejectControlMarkupAndOverlongText_PreserveAccentsAndSpacing()
        {
            foreach (var bad in new[] { "", "   ", "<b>Sale</b>", "Val\n", "A\tB", "A\u200bB",
                        "Ski\u2028B", "Val Très Très Très Long", "\u0001Nom" })
                Assert.IsFalse(HudText.TryName(bad, out _, out _), bad);

            Assert.IsTrue(HudText.TryName("  Val d’Éte\u0301-Est  ", out string name, out _));
            Assert.AreEqual("Val d’Été-Est", name);
            Assert.IsTrue(HudText.TryName("L'Arc  1900", out name, out _));
            Assert.AreEqual("L'Arc  1900", name);
            Assert.IsTrue(HudText.TryName("123456789012345678", out _, out _));
            Assert.IsFalse(HudText.TryName("1234567890123456789", out _, out _));
            Assert.AreEqual("1\u202f998", HudText.Coins(1998));
        }
    }
}
