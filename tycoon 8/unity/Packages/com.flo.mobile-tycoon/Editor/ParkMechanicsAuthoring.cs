using System;
using System.IO;
using MobileTycoon.Mechanics;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace MobileTycoon.Park
{
    // The factory invokes this method in a dedicated Unity project for the witnesses.
    public static class ParkMechanicsAuthoring
    {
        const string LayoutPath = "Assets/TemoinMecaniques/Reperes.json";
        const string ThemePath = "Assets/UI Toolkit/UnityThemes/UnityDefaultRuntimeTheme.tss";
        const string ScenePath = "Assets/TemoinMecaniques/PremiereMinute.unity";

        public static void BuildWindows()
        {
            string[] args = Environment.GetCommandLineArgs();
            int outputIndex = Array.IndexOf(args, "-mechanic-output");
            if (outputIndex < 0 || outputIndex + 1 >= args.Length)
                throw new BuildFailedException("Indiquer le dossier de sortie du témoin Windows.");
            var layout = AssetDatabase.LoadAssetAtPath<TextAsset>(LayoutPath);
            var panelTheme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            var shader = Shader.Find("Standard");
            if (!layout || !panelTheme || !shader)
                throw new BuildFailedException("Repères, thème UI ou matériau Standard introuvables dans le témoin.");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var controller = new GameObject("Première minute").AddComponent<TransportPreview>();
            controller.layout = layout;
            controller.panelTheme = panelTheme;
            controller.surfaceShader = shader;
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new BuildFailedException("Impossible d’enregistrer la scène du témoin.");

            PlayerSettings.productName = "Tycoon · Première minute";
            PlayerSettings.defaultScreenWidth = 486;
            PlayerSettings.defaultScreenHeight = 864;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            QualitySettings.antiAliasing = 4;
            string output = Path.GetFullPath(args[outputIndex + 1]);
            Directory.CreateDirectory(output);
            bool mac = EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneOSX;      // given by -buildTarget
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                locationPathName = Path.Combine(output, mac ? "PremiereMinute.app" : "PremiereMinute.exe"),
                scenes = new[] { ScenePath },
                target = mac ? BuildTarget.StandaloneOSX : BuildTarget.StandaloneWindows64,
                options = BuildOptions.StrictMode
            });
            if (result.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Compilation du témoin Windows · " + result.summary.result);
            Debug.Log("PREMIERE MINUTE PRETE");
        }
    }
}
