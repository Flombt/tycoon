using System;
using System.IO;
using System.Linq;
using Snowlift;
using static Snowlift.StationSimulation;

internal static class MigrationV7Checks
{
    static void Check(bool success, string label)
    {
        if (!success) throw new InvalidOperationException(label);
        Console.WriteLine("PASS " + label);
    }

    static void Wait(StationSimulation game, Func<bool> condition, int ticks)
    {
        while (!condition() && ticks-- > 0) game.Step(StepSeconds);
        if (!condition()) throw new TimeoutException("Migration test tick " + game.Tick);
    }

    static void Buy(StationSimulation game, Facility f, UpgradeAxis axis)
    {
        var offer = game.Offer(f, axis);
        if (!offer.CanBuy) throw new InvalidOperationException(f + "/" + axis + ": " + offer.Reason);
        game.Request(offer);
        game.Step(StepSeconds);
        if (!game.LastAccepted) throw new InvalidOperationException(game.LastReason);
    }

    static void GuideCareer()
    {
        var initial = new StationSimulation(seedStation: false, unlimited: false) { ArrivalsEnabled = false }.Export();
        initial.coinsCents = 100000000;
        var game = Restore(initial);
        var lift = Facility.Turquoise;
        while (game.Level(lift, UpgradeAxis.Fare) < 50) Buy(game, lift, UpgradeAxis.Fare);
        Buy(game, lift, UpgradeAxis.Primary);
        Wait(game, () => game.UpdatedChairs(0) == game.FleetSize(0), 3000);
        Check(game.DispatchGroup(true, true) > 0, "dispatch V6 fixture family");
        Wait(game, () => game.Visitors.Any(v => v.State == VisitState.Riding), 5000);
        Buy(game, Facility.Pisteurs, UpgradeAxis.Primary);
        var old = game.Export();
        old.version = 19;
        old.activityRanks = null;
        old.levels[(int)lift] = old.active[(int)lift] = 100;
        old.increments[(int)lift] = 102; // 103 speed levels in Guide V6.
        old.increments[StationSave.AxisWidth + (int)lift] = 0;
        old.increments[2 * StationSave.AxisWidth + (int)Facility.School] = 24;
        old.installedBumps[0] = 2;
        foreach (var chair in old.chairs) chair.visualLevel = chair.variant = 100;
        var passenger = old.visitors.First(v => v.State == VisitState.Riding);
        passenger.seatComfortCents = 2490;
        var priorChair = old.chairs.First(c => c.Id == passenger.ChairId);

        game = Restore(old);
        Check(game.Export().version == StationSave.CurrentVersion && old.version == 19 &&
            old.activityRanks == null && old.levels[(int)lift] == 100, "schema 19 -> 20 leaves source intact");
        Check(game.SeatTarget(0) == 3 && game.Level(lift, UpgradeAxis.Fare) == 100 &&
            game.Level(lift, UpgradeAxis.Speed) == AlpineEconomy.SpeedLimit &&
            game.BumpsCount(0) == 2, "capacity, fare, speed and installed markers");
        var chairInUse = game.FindChair(passenger.ChairId);
        Check(chairInUse.Distance == priorChair.Distance && chairInUse.Capacity == priorChair.Capacity &&
            chairInUse.Occupants[passenger.Seat] == passenger.Id &&
            game.Visitors.First(v => v.Id == passenger.Id).SeatComfortCents == 2490,
            "mid-ride chair, seat and legacy passenger fare");
        Check(game.Tick == old.tick && game.CoinsCents == old.coinsCents && game.SpentCents == old.spentCents &&
            game.Export().pisteurs.end == old.pisteurs.end && game.Level(Facility.SpruceTow) == 0,
            "wallet and independent construction unchanged");

        var resumed = Restore(game.Export());
        while (game.Tick <= old.pisteurs.end || game.Visitors.Any(v => v.Id == passenger.Id && v.State == VisitState.Riding))
        {
            if (game.Tick - old.tick > 2400) throw new TimeoutException("construction or ride did not finish");
            game.Step(StepSeconds);
            resumed.Step(StepSeconds);
        }
        Check(game.ActiveLevel(Facility.Pisteurs) == 1 && game.SpentCents == old.spentCents &&
            resumed.Tick == game.Tick && resumed.CoinsCents == game.CoinsCents &&
            resumed.EarnedCents == game.EarnedCents && resumed.FindChair(priorChair.Id).Distance == game.FindChair(priorChair.Id).Distance,
            "continuous V7 and second resume agree through construction and exit");

        var alpine = new StationSimulation(seedStation: false, unlimited: false).Export();
        alpine.version = 19;
        alpine.activityRanks = new int[8];
        alpine.activityRanks[(int)Facility.Luge - StationSave.Facilities] = 3;
        Check(Restore(alpine).Level(Facility.Luge, UpgradeAxis.Fare) == 4,
            "old Alpine activity level survives separately");
    }

    static void ArchiveCopy()
    {
        string root = Path.Combine(Path.GetTempPath(), "snowlift-guide-v7-" + Guid.NewGuid().ToString("N"));
        string origin = Path.Combine(root, "Stations-Joyaux");
        string target = Path.Combine(root, "Stations-Guide-V7");
        Directory.CreateDirectory(origin);
        try
        {
            var files = new[] { "essai.sav", "normale.sav", "essai.sav.bak", "normale.sav.reprise" };
            foreach (string file in files) File.WriteAllText(Path.Combine(origin, file), file);
            using (var locked = new FileStream(Path.Combine(origin, "partie.lock"), FileMode.CreateNew,
                FileAccess.ReadWrite, FileShare.None))
            {
                bool blocked = false;
                try { ValleyArchive.CopyMigrationSource(origin, target); }
                catch (IOException) { blocked = true; }
                Check(blocked && !Directory.Exists(target), "active V6 bank prevents partial migration");
            }
            Check(ValleyArchive.CopyMigrationSource(origin, target) == target &&
                files.All(file => File.ReadAllText(Path.Combine(target, file)) == file &&
                    File.ReadAllText(Path.Combine(origin, file)) == file),
                "both profiles and recovery copies imported");
            File.WriteAllText(Path.Combine(target, "normale.sav"), "V7 progress");
            ValleyArchive.CopyMigrationSource(origin, target);
            Check(File.ReadAllText(Path.Combine(origin, "normale.sav")) == "normale.sav" &&
                File.ReadAllText(Path.Combine(target, "normale.sav")) == "V7 progress",
                "retry preserves V7 progress and V6 rollback");
        }
        finally
        {
            foreach (string folder in new[] { origin, target })
            {
                if (!Directory.Exists(folder)) continue;
                foreach (string file in Directory.GetFiles(folder)) File.Delete(file);
                Directory.Delete(folder);
            }
            Directory.Delete(root);
        }
    }

#if SNOWLIFT_V7_MIGRATION_REVIEW
    static void NativeArchive()
    {
        const long now = 1700000000;
        string root = Path.Combine(Path.GetTempPath(), "snowlift-guide-v7-native-" + Guid.NewGuid().ToString("N"));
        string origin = Path.Combine(root, "Stations-Joyaux");
        string target = Path.Combine(root, "Stations-Guide-V7");
        Directory.CreateDirectory(origin);
        try
        {
            var game = NewProfile(false);
            game.Step(StepSeconds);
            var career = ValleyRecord.Capture(game,
                new ValleyPreferences { guideFlags = 9, guideStartTick = game.Tick }, now);
            career.revision = 2;
            career.state.version = 19;
            career.state.activityRanks = null;
            var bytes = ValleyFormat.Encode(career);
            File.WriteAllBytes(Path.Combine(origin, "normale.sav.reprise"), bytes);
            File.WriteAllText(Path.Combine(origin, "normale.sav"), "interrupted write");
            var trial = ValleyRecord.Capture(NewProfile(true), new ValleyPreferences { guideFlags = 2 }, now);
            trial.revision = 1;
            trial.state.version = 19;
            trial.state.activityRanks = null;
            File.WriteAllBytes(Path.Combine(origin, "essai.sav"), ValleyFormat.Encode(trial));

            ValleyArchive.CopyMigrationSource(origin, target);
            using (var archive = new ValleyArchive(target))
            {
                var resumed = archive.Open(false, now, creditAway: false);
                Check(resumed.Recovered && resumed.Migrated && resumed.Options.guideFlags == 9 &&
                    resumed.Options.guideStartTick == game.Tick && resumed.Game.Tick == game.Tick &&
                    resumed.Game.CoinsCents == game.CoinsCents, "native archive migration recovers career and guide");
                var practice = archive.Open(true, now, creditAway: false);
                Check(practice.Game.Unlimited && practice.Options.guideFlags == 2,
                    "native archive distinguishes trial and career");
            }
            using (var archive = new ValleyArchive(target))
            {
                var openedAgain = archive.Open(false, now, creditAway: false);
                Check(!openedAgain.Migrated && openedAgain.Options.guideFlags == 9 &&
                    File.ReadAllBytes(Path.Combine(origin, "normale.sav.reprise")).SequenceEqual(bytes),
                    "second native open keeps guide and original recovery bytes");
            }
        }
        finally
        {
            foreach (string folder in new[] { origin, target })
            {
                if (!Directory.Exists(folder)) continue;
                foreach (string file in Directory.GetFiles(folder)) File.Delete(file);
                Directory.Delete(folder);
            }
            Directory.Delete(root);
        }
    }

    [UnityEngine.RuntimeInitializeOnLoadMethodAttribute(UnityEngine.RuntimeInitializeLoadType.AfterSceneLoad)]
    static void RunNativeReview()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-snowlift-v7-migration-check") < 0) return;
        try
        {
            NativeArchive();
            UnityEngine.Debug.Log("PASS SNOWLIFT V7 native migration");
            UnityEngine.Application.Quit(0);
        }
        catch (Exception e)
        {
            UnityEngine.Debug.LogException(e);
            UnityEngine.Application.Quit(1);
        }
    }
#endif

    public static void Main()
    {
        GuideCareer();
        ArchiveCopy();
    }
}
