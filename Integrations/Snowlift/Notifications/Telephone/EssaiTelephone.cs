using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace Snowlift
{
    public static class EssaiTelephone
    {
        public static void Build()
        {
            string[] args = Environment.GetCommandLineArgs();
            int position = Array.IndexOf(args, "-sortie-apk");
            if (position < 0 || position + 1 >= args.Length)
                throw new ArgumentException("Indiquer -sortie-apk.");

            string apk = Path.GetFullPath(args[position + 1]);
            if (File.Exists(apk)) throw new IOException("Choisir un nouveau fichier APK.");
            const string seed = "Assets/Snowlift/Resources/SnowliftTelephoneCareer.bytes";
            if (AssetDatabase.LoadAssetAtPath<TextAsset>(seed) == null)
                throw new InvalidOperationException("Préparer la copie d’essai avant de compiler.");

            var android = NamedBuildTarget.Android;
            PlayerSettings.productName = "Snowlift - Test rappels";
            PlayerSettings.SetApplicationIdentifier(android, "fr.snowlift.valley.rappelstest");
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures =
                AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel35;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            EditorUserBuildSettings.buildAppBundle = false;

            Directory.CreateDirectory(Path.GetDirectoryName(apk));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = apk,
                target = BuildTarget.Android,
                options = BuildOptions.Development,
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"APK de test : {report.summary.result}, {report.summary.totalErrors} erreur(s).");
        }
    }
}
