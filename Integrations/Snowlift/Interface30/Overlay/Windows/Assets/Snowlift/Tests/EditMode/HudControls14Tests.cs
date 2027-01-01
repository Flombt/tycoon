using System;
using NUnit.Framework;
using static Snowlift.StationSimulation;

namespace Snowlift.Tests
{
    public sealed class HudControls14Tests
    {
        static StationSimulation Station(long cents, bool trial = false)
        {
            var empty = new StationSimulation(seedStation: false, unlimited: trial) { ArrivalsEnabled = false };
            var state = empty.Export();
            state.coinsCents = cents;
            // Une dépense peut faire retomber le solde une fois la fiche ouverte.
            state.tick = FirstBonusAt;
            state.bonusOfferUntil = state.tick + OfferWindow;
            return StationSimulation.Restore(state);
        }

        [Test] public void M14_DevisAuxCentimes_AnnulerNeDebiteJamais()
        {
            foreach (var cents in new[] { 0L, 149999, 150000, 428571, 428572, 1000001, long.MaxValue })
            {
                var sim = Station(cents);
                var sheet = new HudBonus(sim);
                long price = Math.Max(150000L, (long)decimal.Ceiling(cents * .35m));
                Assert.AreEqual(cents, sheet.OpeningBalanceCents);
                Assert.AreEqual(price, sheet.PriceCents);
                Assert.AreEqual(Math.Max(0, price - cents), sheet.MissingCents);
                Assert.AreEqual(cents >= price, sheet.CanConfirm(sim));
                sheet.Dismiss();
                Assert.IsFalse(sheet.TryConfirm(sim));
                Assert.AreEqual(cents, sim.CoinsCents);
                Assert.AreEqual(0, sim.SpentCents);
                Assert.AreEqual(0, sim.BonusTicksLeft);
            }
            Assert.AreEqual("3\u202f500,01", HudText.Cents(new HudBonus(Station(1000001)).PriceCents));
            Assert.AreEqual("", HudText.Shortfall(new HudBonus(Station(149999)).MissingCents));
        }

        [Test] public void M14_LeDevisAfficheResteFixePendantLesVentes()
        {
            var sim = Station(1000001);
            var sheet = new HudBonus(sim);
            sim.DispatchGroup(true, false);
            for (int i = 0; i < 800; i++) sim.Step(StepSeconds);
            long before = sim.CoinsCents;
            long tick = sim.Tick;
            Assert.Greater(sim.BonusPriceCents, sheet.PriceCents);
            Assert.AreEqual(350001, sheet.PriceCents);
            Assert.IsTrue(sheet.TryConfirm(sim));
            Assert.AreEqual(tick, sim.Tick);
            Assert.AreEqual(before - 350001, sim.CoinsCents);
            Assert.AreEqual(350001, sim.SpentCents);
            Assert.IsFalse(sheet.TryConfirm(sim));
            Assert.IsFalse(new HudBonus(sim).TryConfirm(sim));
            Assert.AreEqual(350001, sim.SpentCents);
            Assert.AreEqual(18000, sim.BonusTicksLeft);
        }

        [Test] public void M14_RetourAuSoldeSuffisant_NeDeclencheAucunAchat()
        {
            var sim = Station(149999);
            var sheet = new HudBonus(sim);
            Assert.IsFalse(sheet.TryConfirm(sim));
            sim.DispatchGroup(true, false);
            for (int i = 0; i < 800; i++) sim.Step(StepSeconds);
            Assert.AreEqual(0, sheet.MissingCents);
            Assert.IsTrue(sheet.CanConfirm(sim));
            Assert.AreEqual(0, sim.SpentCents);
            Assert.AreEqual(0, sim.BonusTicksLeft);
            Assert.IsTrue(sheet.TryConfirm(sim));
            Assert.AreEqual(150000, sim.SpentCents);
        }

        [Test] public void M14_UnAchatEnCoursInterditUnDoubleDebit()
        {
            var sim = Station(150000);
            var sheet = new HudBonus(sim);
            Assert.IsTrue(sheet.CanConfirm(sim));
            sim.Request(sim.Offer(Facility.Parking));
            Assert.IsFalse(sheet.TryConfirm(sim));
            sim.Step(StepSeconds);
            Assert.AreEqual(150000, sheet.PriceCents);
            Assert.AreEqual(15000, sheet.MissingCents);
            Assert.IsFalse(sheet.TryConfirm(sim));
            Assert.AreEqual(0, sim.BonusTicksLeft);
        }

        [Test] public void M14_ChangementDeStationOuNouveauDevis_RendLAncienInutilisable()
        {
            var sim = Station(1000000);
            var first = new HudBonus(sim);
            var other = StationSimulation.Restore(sim.Export());
            Assert.IsFalse(first.TryConfirm(other));
            var trial = Station(0, true);
            Assert.IsFalse(first.TryConfirm(trial));
            var second = new HudBonus(sim);
            Assert.IsFalse(first.TryConfirm(sim));
            Assert.IsTrue(second.TryConfirm(sim));
            Assert.AreEqual(350000, sim.SpentCents);
            Assert.AreEqual(0, other.SpentCents);
            Assert.AreEqual(0, trial.SpentCents);
        }

        [Test] public void M14_EssaiAvecSolde_FinSansRenouvellementAutomatique()
        {
            var sim = Station(150000, true);
            var sheet = new HudBonus(sim);
            Assert.IsTrue(sheet.Trial);
            Assert.AreEqual(150000, sheet.PriceCents);
            Assert.IsTrue(sheet.TryConfirm(sim));
            var timer = new HudBonus(sim);
            Assert.IsTrue(timer.StartedActive);
            Assert.IsFalse(timer.TryConfirm(sim));
            for (int i = 0; i < BonusDurationTicks; i++) sim.Step(StepSeconds);
            Assert.IsFalse(timer.Active);
            Assert.IsFalse(timer.TryConfirm(sim));
            Assert.IsFalse(sheet.TryConfirm(sim));
            Assert.AreEqual(0, sim.BonusTicksLeft);
            Assert.IsFalse(new HudBonus(sim).TryConfirm(sim));
            Assert.AreEqual(150000, sim.SpentCents);
            Assert.AreEqual(0, sim.CoinsCents);
        }

        [Test] public void M14_MinuteurJusquAuDernierTick()
        {
            Assert.AreEqual("10:00", HudBonus.Clock(HudBonus.Seconds(BonusDurationTicks)));
            Assert.AreEqual("10:00", HudBonus.Clock(HudBonus.Seconds(17971)));
            Assert.AreEqual("09:59", HudBonus.Clock(HudBonus.Seconds(17970)));
            Assert.AreEqual("01:00", HudBonus.Clock(HudBonus.Seconds(1800)));
            Assert.AreEqual("00:01", HudBonus.Clock(HudBonus.Seconds(1)));
            Assert.AreEqual("00:00", HudBonus.Clock(HudBonus.Seconds(0)));
            Assert.AreEqual("00:00", HudBonus.Clock(HudBonus.Seconds(-1)));
        }

        [Test] public void M14_MusiqueEtEffetsGardentLeurPropreVolumeMemeCoupes()
        {
            var host = new SoundHost { SoundEnabled = true, SoundVolume = .6f, MusicVolume = .4f };
            var music = new HudAudioChannel(host, true);
            var effects = new HudAudioChannel(host, false);
            Assert.IsTrue(effects.Enabled);
            Assert.IsFalse(music.Enabled);
            music.Adjust(-1);
            Assert.AreEqual(30, music.Percent);
            Assert.AreEqual(60, effects.Percent);
            Assert.IsFalse(music.Enabled);
            effects.Toggle();
            music.Toggle();
            Assert.IsFalse(effects.Enabled);
            Assert.IsTrue(music.Enabled);
            Assert.AreEqual(30, music.Percent);
            Assert.AreEqual(60, effects.Percent);
            for (int i = 0; i < 15; i++)
            {
                effects.Adjust(1);
                music.Adjust(-1);
            }
            Assert.AreEqual(100, effects.Percent);
            Assert.AreEqual(0, music.Percent);
            Assert.AreEqual(1f, host.SoundVolume);
            Assert.AreEqual(0f, host.MusicVolume);
            Assert.IsFalse(host.SoundEnabled);
            Assert.IsTrue(host.MusicEnabled);
        }

        [Test] public void M14_DeuxVariantes_AucuneCommandeDeTempsDansLeContrat()
        {
            Assert.AreEqual(2, Enum.GetValues(typeof(HudLayout)).Length);
            Assert.IsNull(typeof(IValleyHost).GetProperty("Paused"));
            Assert.IsNull(typeof(IValleyHost).GetProperty("Speed"));
            Assert.IsNull(typeof(ValleyHud).GetMethod("ShowPause"));
            Assert.IsNotNull(typeof(ValleyHud).GetMethod("ShowName"));
            Assert.IsNotNull(typeof(ValleyHud).GetMethod("ShowBonus"));
        }

        sealed class SoundHost : IValleyHost
        {
            public StationSimulation Simulation => null;
            public string StationName { get; set; }
            public bool MusicEnabled { get; set; }
            public bool SoundEnabled { get; set; }
            public float MusicVolume { get; set; }
            public float SoundVolume { get; set; }
            public bool ParticlesEnabled { get; set; }
            public bool ReducedMotion { get; set; }
            public bool HintSeen { get; set; }
            public bool CameraMoved => false;
            public int FollowId => 0;
            public int Stage => 21;
            public void SwitchProfile() => throw new NotSupportedException();
            public void Recenter() => throw new NotSupportedException();
            public void StopFollowing() => throw new NotSupportedException();
            public void FocusFacility(Facility f) => throw new NotSupportedException();
            public void Save() => throw new NotSupportedException();
        }
    }
}
