using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Snowlift
{
    // An AAB candidate is never an upload-authorized release.
    public static class AndroidRelease
    {
        const string CandidatePackage = "com.flombt.snowliftvalley.candidate";
        [MenuItem("Snowlift Valley/Android/Build candidate AAB")]
        public static void BuildCandidate() => Build(false);
        [MenuItem("Snowlift Valley/Android/Build Guide V7 APK")]
        public static void BuildGuideV7Apk() => Build(false, true);
        public static void BuildProduction() => Build(true);

        static string Required(string name)
        {
            var value = Environment.GetEnvironmentVariable(name);
            if (string.IsNullOrWhiteSpace(value))
                throw new InvalidOperationException("Missing release setting: " + name);
            return value;
        }

        static void Configure(string package, int code)
        {
            PlayerSettings.productName = "Snowlift Valley";
            PlayerSettings.companyName = "Snowlift Valley";
            PlayerSettings.bundleVersion = "1.3.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, package);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)23;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.Android.bundleVersionCode = code;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.runInBackground = false;
            EditorUserBuildSettings.buildAppBundle = true;
            EditorUserBuildSettings.development = false;
        }

        static void Build(bool production, bool apk = false)
        {
            GuideV7Inputs.Verify();
            string package = production ? Required("SNOWLIFT_ANDROID_PACKAGE").Trim() : CandidatePackage;
            if (production && (package.EndsWith(".candidate") || package.EndsWith(".essai")))
                throw new InvalidOperationException("Choose a permanent application ID.");
            int code = production ? int.Parse(Required("SNOWLIFT_ANDROID_VERSION_CODE")) : 13009;
            if (code < 1 || code > 2100000000) throw new ArgumentOutOfRangeException(nameof(code));
            string output = ValleyBuild.Arg(apk ? "-snowApk" : "-snowAab");
            if (string.IsNullOrEmpty(output))
            {
                if (production) throw new InvalidOperationException("Pass a new output filename.");
                output = apk ? Path.Combine("Builds", "Android", "Ski-Tycoon-Guide-V7.apk") :
                    Path.Combine("Builds", "Android", "Snowlift-candidate-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + ".aab");
            }
            output = Path.GetFullPath(output);
            if (!output.EndsWith(apk ? ".apk" : ".aab", StringComparison.OrdinalIgnoreCase) || File.Exists(output))
                throw new IOException("Output must be a new " + (apk ? ".apk" : ".aab") + " file.");
            string key = production ? Required("SNOWLIFT_UPLOAD_KEYSTORE") : "";
            string alias = production ? Required("SNOWLIFT_UPLOAD_KEY_ALIAS") : "";
            string password = production ? Required("SNOWLIFT_UPLOAD_KEYSTORE_PASS") : "";
            string aliasPass = production ? Required("SNOWLIFT_UPLOAD_KEY_PASS") : "";
            if (production && !File.Exists(key)) throw new FileNotFoundException("Upload keystore absent.");
            if (production) RequirePublicLinks();
            RequireOfflineEdition();

            ValleyBuild.Check();
            Configure(package, code);
            if (apk) { EditorUserBuildSettings.buildAppBundle = false; PlayerSettings.bundleVersion = "1.3.0-guide-v7.2"; }
            SnowliftBranding.Apply();
            GuideV7LoadingScreen.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            PlayerSettings.Android.useCustomKeystore = production;
            try
            {
                if (production)
                {
                    PlayerSettings.Android.keystoreName = Path.GetFullPath(key);
                    PlayerSettings.Android.keyaliasName = alias;
                    PlayerSettings.Android.keystorePass = password;
                    PlayerSettings.Android.keyaliasPass = aliasPass;
                }
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ValleyBuild.ScenePath },
                    target = BuildTarget.Android,
                    locationPathName = output,
                    extraScriptingDefines = new[] { "SNOWLIFT_PUBLIC" },
                    options = BuildOptions.CompressWithLz4HC
                });
                if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0 || !File.Exists(output))
                    throw new InvalidOperationException("Android construction failed.");
                Debug.Log($"SNOWLIFT_ANDROID {(production ? "PRODUCTION" : "CANDIDATE_ONLY")} {package} versionCode={code} bytes={report.summary.totalSize} path={output}");
            }
            finally
            {
                PlayerSettings.Android.keystorePass = "";
                PlayerSettings.Android.keyaliasPass = "";
                PlayerSettings.Android.keystoreName = "";
                PlayerSettings.Android.keyaliasName = "";
                PlayerSettings.Android.useCustomKeystore = false;
                AssetDatabase.SaveAssets();
            }
        }

        static void RequireOfflineEdition()
        {
            var symbols = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android).Split(';');
            if (Array.Exists(symbols, symbol => symbol.Trim() == "TYCOON_PLAY") ||
                Resources.Load<TextAsset>("TycoonPlay") != null)
                throw new InvalidOperationException("This release is intentionally offline. Review commerce, backup and privacy before activating services.");
        }

        static void RequirePublicLinks()
        {
            var links = SnowliftPublicLinks.Load();
            if (!SnowliftPublicLinks.ValidUrl(links.privacyUrl))
                throw new InvalidOperationException("Configure the actual public privacy policy URL before production.");
        }
    }
}
