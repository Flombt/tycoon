using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace Snowlift
{
    public static class EssaiAndroid
    {
        static string ReadOption(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, name);
            return index < 0 || index + 1 >= args.Length ? null : args[index + 1];
        }

        public static void Build()
        {
            var apk = ReadOption("-sortie-apk") ?? throw new ArgumentException("Indiquer -sortie-apk.");
            if (ReadOption("-dossier-partie-essai") != null) Seed();

            var android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, "fr.snowlift.valley.rappels");
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.X86_64;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel35;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            EditorUserBuildSettings.buildAppBundle = false;

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(apk)));
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = apk,
                target = BuildTarget.Android,
                options = BuildOptions.Development
            });
            if (result.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"APK Android : {result.summary.result}, {result.summary.totalErrors} erreur(s).");
        }

        public static void Seed()
        {
            var folder = ReadOption("-dossier-partie-essai") ??
                throw new ArgumentException("Indiquer -dossier-partie-essai.");
            if (Directory.Exists(folder)) throw new IOException("Choisir un nouveau dossier de partie d’essai.");
            long utc = long.Parse(ReadOption("-horodatage-partie-essai") ??
                throw new ArgumentException("Indiquer -horodatage-partie-essai en secondes UTC."), CultureInfo.InvariantCulture);

            var game = new StationSimulation(73);
            Buy(game, Facility.Tickets);
            Buy(game, Facility.Parking);
            Buy(game, Facility.Rental, UpgradeAxis.Stock);
            Buy(game, Facility.Blue);
            Buy(game, Facility.Season);
            game.ArrivalsEnabled = false;
            for (int tick = 0; tick < 3600; tick++) game.Step(StationSimulation.StepSeconds);
            var state = game.Export();
            state.coinsCents = game.Offer(Facility.Black).PriceCents - 1000;
            state.earnedCents = state.coinsCents;
            state.receipts.Clear();
            state.receipts.Add(new StationSave.Receipt { tick = game.Tick - 400, amountCents = 24000 });
            game = StationSimulation.Restore(state);
            game.MarkTime(utc);

            // 40 centimes/seconde. Le jeu doit attendre exactement 25 secondes
            // pour couvrir les 1 000 centimes, sans modifier la partie en prévision.
            if (StationEntrance.CanRemindBlackRun(game, 26, utc + 24) ||
                !StationEntrance.CanRemindBlackRun(game, 26, utc + 25) ||
                game.Offer(Facility.Black).MissingCents != 1000 || game.LastMark != utc)
                throw new InvalidOperationException("La partie d’essai ne franchit pas le seuil prévu.");

            using var archive = new ValleyArchive(folder);
            archive.Save(game, new ValleyPreferences(), utc);
            Debug.Log("SNOWLIFT ESSAI RAPPEL seuil 24/25 secondes vérifié sans crédit anticipé.");
        }

        static void Buy(StationSimulation game, Facility facility, UpgradeAxis axis = UpgradeAxis.Primary)
        {
            long end = game.Tick + 1200 * Balance.Hz;
            while (!game.Offer(facility, axis).CanBuy && game.Tick < end)
                game.Step(StationSimulation.StepSeconds);
            var offer = game.Offer(facility, axis);
            if (!offer.CanBuy || game.Request(offer) <= 0)
                throw new InvalidOperationException($"Progression d’essai bloquée à {facility}.");

            game.Step(StationSimulation.StepSeconds);
            if (!game.LastAccepted) throw new InvalidOperationException(game.LastReason);
            for (int tick = 0; tick < Balance.Hz; tick++) game.Step(StationSimulation.StepSeconds);
        }
    }
}
