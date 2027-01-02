using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Snowlift
{
    internal static class GuideV7IosExport
    {
        public static void Build()
        {
            GuideV7Inputs.Verify();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
                throw new InvalidOperationException("Run the editor with -buildTarget iOS.");

            string exportPath = Environment.GetEnvironmentVariable("SNOWLIFT_XCODE_OUTPUT");
            if (string.IsNullOrWhiteSpace(exportPath) || Directory.Exists(exportPath))
                throw new IOException("Set SNOWLIFT_XCODE_OUTPUT to a new export directory.");

            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();
            if (!scenes.Contains(ValleyBuild.ScenePath))
                throw new InvalidOperationException("The enabled build scenes must include Val des Pins.");

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "fr.snowlift.valley.essai");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.bundleVersion = "1.3.0";
            PlayerSettings.iOS.buildNumber = "7";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            GuideV7LoadingScreen.Apply();
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                target = BuildTarget.iOS,
                locationPathName = exportPath,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"iOS export failed: {report.summary.result}.");

            Debug.Log($"Snowlift Guide V7 iOS export succeeded ({report.summary.totalSize} bytes).");
        }
    }
}
