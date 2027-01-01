#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object=UnityEngine.Object;

namespace Snowlift.Tests
{
    public sealed class StationStoragePlay
    {
        sealed class TimeProbe:IValleyClock {public long Seconds{get;set;}=1000;}
        StationEntrance host;
        TimeProbe probe;
        string folder;

        [UnitySetUp]public IEnumerator StartLive()
        {
            yield return SceneManager.LoadSceneAsync("ValDesPins");
            yield return null;
            host=Object.FindFirstObjectByType<StationEntrance>();
            host.enabled=false;
            probe=new TimeProbe();
            folder=Path.Combine(Path.GetTempPath(),"SnowliftFocus-"+Guid.NewGuid().ToString("N"));
            host.AttachTestStorage(folder,probe);
            Assert.IsTrue(host.Simulation.Unlimited);
        }
        [UnityTearDown]public IEnumerator Release()
        {
            if(host)host.DetachTestStorage();
            if(!string.IsNullOrEmpty(folder)&&Directory.Exists(folder))
            {
                foreach(string file in Directory.GetFiles(folder))File.Delete(file);
                Directory.Delete(folder);
            }
            yield return null;
        }
        [UnityTest]
        public IEnumerator ResetReplacesOnlyTheSelectedProfileAndSurvivesReopening()
        {
            host.StationName = "Forêt";
            host.SwitchProfile();
            host.StationName = "La Tour";
            host.ReducedMotion = true;
            host.SoundVolume = .2f;
            var old = host.Simulation;
            for (int i = 0; i < 10 * Balance.Hz && old.CoinsCents < 4000; i++)
                host.Advance(StationSimulation.StepSeconds);
            old.Request(old.Offer(Facility.Tickets, UpgradeAxis.Speed, StationLayout.GateIndex(0)));
            host.Advance(.1);
            Assert.Greater(old.SpentCents,0);
            host.Save();
            host.TestStorage.BeforePublish = _ => throw new IOException("Disque indisponible");
            Assert.IsFalse(host.ResetProgress(old));
            Assert.AreSame(old,host.Simulation);
            host.TestStorage.BeforePublish = null;
            Assert.IsTrue(host.ResetProgress(old));
            Assert.IsFalse(host.ResetProgress(old));
            host.AttachTestStorage(folder,probe);
            Assert.IsFalse(host.Simulation.Unlimited);
            Assert.AreEqual(Balance.OpeningFunds*100, host.Simulation.CoinsCents);
            Assert.AreEqual(0,host.Simulation.SpentCents);
            Assert.IsTrue(host.ReducedMotion);
            Assert.AreEqual(.2f,host.SoundVolume,.001f);
            Assert.AreEqual("Val des Pins",host.StationName);
            host.SwitchProfile();
            Assert.AreEqual("Forêt",host.StationName);
            yield return null;
        }

        [UnityTest]
        public IEnumerator QuitterNeValidePasUneSauvegardeRefusee()
        {
            host.Save();
            var active = host.Simulation;
            var revision = host.TestStorage.Revision;
            host.TestStorage.BeforePublish = _ => throw new IOException("Disque indisponible");
            Assert.IsFalse(host.TrySaveForExit());
            Assert.AreSame(active, host.Simulation);
            Assert.AreEqual(revision, host.TestStorage.Revision);
            host.TestStorage.BeforePublish = null;
            Assert.IsTrue(host.TrySaveForExit());
            Assert.Greater(host.TestStorage.Revision, revision);
            host.DetachTestStorage();
            Assert.IsFalse(host.TrySaveForExit());
            yield return null;
        }

        [UnityTest]
        public IEnumerator ToutAuMaximumDepuisLesDeuxProfilsSansEcraserLesParties()
        {
            var hud = host.Hud;
            var root = host.GetComponent<UIDocument>().rootVisualElement;
            IEnumerator Toggle()
            {
                hud.Refresh();
                hud.ShowSettings();
                yield return null;
                yield return null;
                var button = root.Q<HudControl>("maximum");
                Assert.NotNull(button);
                Assert.IsTrue(hud.ActivateControl(button));
                yield return null;
            }
            foreach (bool trial in new[] { true, false })
            {
                if (!trial) host.SwitchProfile();
                var original = host.Simulation;
                Assert.AreEqual(trial, original.Unlimited);
                var balance = original.CoinsCents;
                var tick = original.Tick;
                yield return Toggle();
                var game = host.Simulation;
                Assert.IsTrue(host.MaximumMode && game.Unlimited);
                Assert.AreEqual(2, game.Season);
                Assert.AreEqual(StationLayout.MaxSlots, game.Capacity);
                Assert.IsTrue(game.ArrivalsEnabled && game.Visitors.Count > 0);
                foreach (Facility f in Enum.GetValues(typeof(Facility)))
                foreach (UpgradeAxis axis in Enum.GetValues(typeof(UpgradeAxis)))
                {
                    int max = Balance.MaxLevel(f, axis);
                    if (max == 0) continue;
                    int count = f == Facility.Tickets && axis != UpgradeAxis.Primary ? StationLayout.GateCount : 1;
                    for (int unit = 0; unit < count; unit++)
                        Assert.AreEqual(max, game.ActiveLevel(f, axis, unit), $"{f} {axis} {unit}");
                }
                for (int i = 0; i < 4; i++) Assert.IsTrue(game.RouteOpen(i));
                for (int i = 0; i < 3; i++) Assert.AreEqual(game.FleetSize(i), game.UpdatedChairs(i));
                long revision = host.TestStorage.Revision;
                host.Advance(.1);
                host.TestPause(true);
                host.TestPause(false);
                host.TestAutosave();
                host.Save();
                Assert.IsFalse(host.ResetProgress(game));
                Assert.AreEqual(revision, host.TestStorage.Revision);
                yield return Toggle();
                Assert.IsFalse(host.MaximumMode);
                Assert.AreSame(original, host.Simulation);
                Assert.AreEqual(tick, original.Tick);
                Assert.AreEqual(balance, original.CoinsCents);
                Assert.AreEqual(1, host.TestStorage.ReadCopy(trial).state.levels[(int)Facility.Parking]);
            }
            yield return Toggle();
            Assert.IsTrue(hud.ActivateControl(root.Q<HudControl>("piece")));
            Assert.IsFalse(host.MaximumMode || host.Simulation.Unlimited);
            Assert.AreEqual(Balance.OpeningFunds * 100, host.Simulation.CoinsCents);
            host.SwitchProfile();
            yield return Toggle();
            Assert.IsTrue(hud.ActivateControl(root.Q<HudControl>("piece")));
            Assert.IsFalse(host.MaximumMode || host.Simulation.Unlimited);
            Assert.AreEqual(1, host.Simulation.Season);
        }

        void SeedIncome()
        {
            host.SwitchProfile();
            Assert.IsFalse(host.Simulation.Unlimited);
            var game=new StationSimulation(420,false,false){ArrivalsEnabled=false};
            for(int i=0;i<3600;i++)game.Step(StationSimulation.StepSeconds);
            var data=game.Export();
            data.earnedCents=24000;data.coinsCents=26000;
            data.receipts.Add(new StationSave.Receipt {tick=3200,amountCents=24000});
            game=StationSimulation.Restore(data);
            host.SetTestStation(game);
            host.Hud.Refresh();
            host.Save();
        }

        [UnityTest]public IEnumerator FocusEtPauseAlternesNeCreditentQuUneFois()
        {
            SeedIncome();
            var game=host.Simulation;
            host.TestPause(true);
            long stop=host.TestStorage.Revision;
            probe.Seconds=1920;
            host.TestFocus(false);host.TestPause(false);
            Assert.True(host.Suspended);
            Assert.Zero(host.Advance(3.0));
            Assert.AreEqual(stop,host.TestStorage.Revision);
            Assert.AreEqual(26000,game.CoinsCents);
            probe.Seconds=11800;
            host.TestFocus(true);
            host.TestPause(false);host.TestFocus(true);
            Assert.False(host.Suspended);
            Assert.AreEqual(288000,host.LastAbsenceCents);
            Assert.AreEqual(314000,game.CoinsCents);
            Assert.AreEqual(3600,game.Tick);
            Assert.AreEqual(stop+1,host.TestStorage.Revision);
            host.TestFocus(false);host.TestPause(true);
            probe.Seconds=500;
            host.TestFocus(true);host.TestPause(false);
            Assert.AreEqual(314000,game.CoinsCents);
            Assert.AreEqual(11800,game.Export().lastUtc);
            probe.Seconds=11800;
            host.AttachTestStorage(folder,probe);
            host.AttachTestStorage(folder,probe);
            Assert.AreEqual(314000,host.Simulation.CoinsCents);
            Assert.AreEqual(0,host.LastAbsenceCents);
            Debug.Log("SNOWLIFT ABSENCE 260 + 2880 = 3140, trois heures simulées, deux retours et deux relectures.");
            yield return null;
        }

        [UnityTest]public IEnumerator AbsenceEnAttenteTantQueLeDisqueRefuse()
        {
            SeedIncome();
            var active=host.Simulation;
            host.TestFocus(false);
            probe.Seconds=11800;
            long rev=host.TestStorage.Revision;
            host.TestStorage.BeforePublish=_=>throw new IOException("Incident contrôlé");
            host.TestFocus(true);
            Assert.AreEqual(0,host.LastAbsenceCents);
            Assert.AreEqual(26000,active.CoinsCents);
            Assert.True(host.StorageProblem);
            Assert.AreEqual(rev,host.TestStorage.Revision);
            host.SwitchProfile();
            Assert.AreSame(active,host.Simulation);
            host.Advance(.4);
            probe.Seconds=11805;
            host.TestStorage.BeforePublish=null;
            host.Save();
            Assert.AreEqual(314000,active.CoinsCents);
            Assert.AreEqual(288000,host.LastAbsenceCents);
            Assert.False(host.StorageProblem);
            host.Save();
            host.AttachTestStorage(folder,probe);
            Assert.AreEqual(314000,host.Simulation.CoinsCents);
            Assert.AreEqual(3612,host.Simulation.Tick);
            Assert.Zero(host.LastAbsenceCents);
            yield return null;
        }

        [UnityTest]public IEnumerator NomOptionsCommandeEtProfilChoisiRestentIndependants()
        {
            host.StationName="Les Chamois";
            host.ParticlesEnabled=false;host.MusicEnabled=host.SoundEnabled=false;host.MusicVolume=.2f;
            host.Hud.LargeText=true;host.HintSeen=true;host.ReducedMotion=true;
            var trial=host.Simulation;
            trial.Request(trial.Offer(Facility.Parking));
            host.Advance(1.0/30);
            host.TestAutosave();
            long a=host.TestStorage.Revision;
            Assert.Greater(a,1);
            Assert.AreEqual(2,host.TestStorage.ReadCopy(true).state.levels[0]);
            trial.Request(trial.Offer(Facility.Turquoise));
            host.SwitchProfile();
            var normal=host.Simulation;
            Assert.False(trial.Pending);
            Assert.AreEqual(2000,normal.CoinsCents);
            Assert.False(host.Hud.LargeText);
            Assert.True(host.ParticlesEnabled);
            Assert.True(host.MusicEnabled);
            Assert.False(host.ReducedMotion);
            host.StationName="Trois Lacs";
            host.MusicVolume=.8f;
            host.Save();
            host.AttachTestStorage(folder,probe);
            Assert.False(host.Simulation.Unlimited);
            Assert.AreEqual("Trois Lacs",host.StationName);
            Assert.AreEqual(.8f,host.MusicVolume);
            host.SwitchProfile();
            Assert.AreEqual("Les Chamois",host.StationName);
            Assert.AreEqual(.2f,host.MusicVolume);
            Assert.IsFalse(host.ParticlesEnabled);
            Assert.IsFalse(host.MusicEnabled);Assert.IsFalse(host.SoundEnabled);
            Assert.True(host.Hud.LargeText && host.HintSeen && host.ReducedMotion);
            Assert.AreEqual(1,host.Simulation.Level(Facility.Turquoise));
            Assert.AreEqual(2,host.Simulation.Level(Facility.Parking));
            Assert.AreEqual(1,host.Simulation.ActiveLevel(Facility.Parking));
            Assert.AreEqual(0,host.Simulation.SpentCents);
            host.Advance(.5);
            Assert.False(host.Simulation.Pending);
            Assert.AreEqual(1,host.Simulation.Level(Facility.Turquoise));
            yield return null;
        }
    }
}
#endif
