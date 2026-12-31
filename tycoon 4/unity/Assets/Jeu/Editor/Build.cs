// Fabrique la scène, les réglages et Builds/Mac/Tycoon.app. Lancé par la ligne de commande : -executeMethod Build.Mac
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

public static class Build
{
    const string SCENE = "Assets/Jeu/Scene/Game.unity", PANEL = "Assets/Jeu/UI/Panel.asset", THEME = "Assets/UI Toolkit/UnityThemes/UnityDefaultRuntimeTheme.tss";

    [MenuItem("THOCK/Refaire la scène")]
    public static void Scene()
    {
        // Le jeu fait lui-même son éclairage et son gamma, comme la version web : espace « gamma », pas de conversion d'Unity.
        PlayerSettings.colorSpace = ColorSpace.Gamma; PlayerSettings.runInBackground = true; PlayerSettings.resizableWindow = true; PlayerSettings.allowFullscreenSwitch = true;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.tycoon.thock"); PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.SplashScreen.showUnityLogo = false; PlayerSettings.SplashScreen.show = false;
        if (AssetDatabase.IsValidFolder("Assets/Jeu/Scene") == false) AssetDatabase.CreateFolder("Assets/Jeu", "Scene");
        var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PANEL);
        if (!panel) { panel = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(panel, PANEL); }
        panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(THEME); panel.scaleMode = PanelScaleMode.ConstantPixelSize; panel.sortingOrder = 10; panel.clearColor = false; EditorUtility.SetDirty(panel);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = new GameObject("THOCK"); var cam = go.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.cullingMask = 0; cam.orthographic = true; cam.allowMSAA = false; cam.allowHDR = false; go.AddComponent<AudioListener>();
        var main = go.AddComponent<Thock.Main>(); main.panel = panel; main.style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/Jeu/UI/Hud.uss");
        EditorSceneManager.SaveScene(scene, SCENE); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SCENE, true) }; AssetDatabase.SaveAssets();
    }

    public static void Mac()
    {
        Scene(); string app = Path.GetFullPath("Builds/Mac/Tycoon.app"); Directory.CreateDirectory(Path.GetDirectoryName(app));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { SCENE }, locationPathName = app, target = BuildTarget.StandaloneOSX, options = BuildOptions.None });
        Debug.Log("THOCK compilation : " + report.summary.result + ", " + report.summary.totalSize / 1048576 + " Mo, " + report.summary.totalErrors + " erreur(s)");
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Compilation refusée : " + string.Join(" ; ", report.steps.SelectMany(s => s.messages).Where(m => m.type == LogType.Error).Select(m => m.content)));
    }
}
