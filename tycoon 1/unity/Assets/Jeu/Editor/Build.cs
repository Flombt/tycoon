// Compilation : crée la scène et les réglages, puis Builds/Mac/Tycoon.app. Sort avec un code d'erreur si quelque chose échoue.
// Unity ... -executeMethod Build.Mac   (ou, dans l'éditeur, menu Tycoon)
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

public static class Build
{
    const string Scene = "Assets/Jeu/Scene/Game.unity", Panel = "Assets/Jeu/Scene/Panneau.asset", App = "Builds/Mac/Tycoon.app";

    [MenuItem("Tycoon/Préparer la scène")]
    public static void MakeScene()
    {
        PlayerSettings.colorSpace = ColorSpace.Gamma;                    // le web mélange ses couleurs en sRGB : mêmes nombres, mêmes couleurs
        PlayerSettings.enableFrameTimingStats = true;                    // l'épreuve lit le temps du processeur graphique
        PlayerSettings.runInBackground = true;                           // Main arrête lui-même le jeu quand la fenêtre est cachée
        PlayerSettings.SplashScreen.showUnityLogo = false;
        PlayerSettings.defaultScreenWidth = 972; PlayerSettings.defaultScreenHeight = 1728; // des pixels : 486 × 864 points sur un écran Retina
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.resizableWindow = true;

        var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(Panel);
        if (panel == null) { panel = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(panel, Panel); }
        panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/UI Toolkit/UnityThemes/UnityDefaultRuntimeTheme.tss");
        panel.scaleMode = PanelScaleMode.ConstantPixelSize;
        EditorUtility.SetDirty(panel);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var eye = new GameObject("Écran", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = new Color32(0x7f, 0xc1, 0x59, 255); eye.cullingMask = 0; eye.orthographic = true; eye.allowMSAA = false;
        var game = new GameObject("Jeu", typeof(UIDocument), typeof(Usine.Main));
        game.GetComponent<UIDocument>().panelSettings = panel;
        game.GetComponent<Usine.Main>().style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/Jeu/UI/Hud.uss");
        if (!EditorSceneManager.SaveScene(scene, Scene)) throw new Exception("La scène n'a pas été enregistrée.");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tycoon/Compiler pour Mac")]
    public static void Mac()
    {
        try
        {
            MakeScene();
            Directory.CreateDirectory(Path.GetDirectoryName(App));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = App, target = BuildTarget.StandaloneOSX, options = BuildOptions.None });
            Debug.Log($"Compilation : {report.summary.result}, {report.summary.totalErrors} erreur(s), {report.summary.totalSize / 1048576} Mo");
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Compilation refusée.");
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            if (Application.isBatchMode) EditorApplication.Exit(1); else throw;
        }
    }
}
