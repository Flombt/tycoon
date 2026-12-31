using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using Vallee;

// Fabrique la scène et l'application, toujours de la même façon : -executeMethod Build.Mac
public static class Build
{
    const string ROOT = "Assets/Jeu/", SCENE = ROOT + "Scene/Game.unity", PAINT = ROOT + "Scene/Kit.mat", PANEL = ROOT + "Scene/Panneau.asset";

    static T Need<T>(string path) where T : UnityEngine.Object { var a = AssetDatabase.LoadAssetAtPath<T>(path); return a ? a : throw new BuildFailedException("Fichier absent ou illisible · " + path); }

    [MenuItem("Vallée des Sapins/Refaire la scène")]
    public static void Scene()
    {
        Directory.CreateDirectory(ROOT + "Scene");
        // Les couleurs se mélangent telles quelles, comme dans un navigateur.
        PlayerSettings.colorSpace = ColorSpace.Gamma;
        PlayerSettings.runInBackground = true;
        PlayerSettings.defaultScreenWidth = 486;
        PlayerSettings.defaultScreenHeight = 864;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.SplashScreen.show = false;

        var shader = Need<Shader>(ROOT + "View/Resources/Kit.shader");
        if (ShaderUtil.ShaderHasError(shader)) throw new BuildFailedException("Le shader Kit ne compile pas");
        if (!AssetDatabase.LoadAssetAtPath<Material>(PAINT)) AssetDatabase.CreateAsset(new Material(shader), PAINT);
        if (!AssetDatabase.LoadAssetAtPath<PanelSettings>(PANEL)) AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<PanelSettings>(), PANEL);
        var panel = Need<PanelSettings>(PANEL);
        panel.themeStyleSheet = Need<ThemeStyleSheet>("Assets/UI Toolkit/UnityThemes/UnityDefaultRuntimeTheme.tss");
        panel.scaleMode = PanelScaleMode.ConstantPixelSize;
        EditorUtility.SetDirty(panel);
        AssetDatabase.SaveAssets();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var eye = new GameObject("Vue").AddComponent<Camera>();
        eye.orthographic = true;
        eye.cullingMask = 0;
        eye.clearFlags = CameraClearFlags.SolidColor;
        eye.backgroundColor = new Color(212 / 255f, 230 / 255f, 243 / 255f);
        var o = new GameObject("Jeu");
        o.AddComponent<AudioListener>();
        var main = o.AddComponent<Main>();
        main.paint = Need<Material>(PAINT);
        main.panel = Need<PanelSettings>(PANEL);
        main.style = Need<StyleSheet>(ROOT + "UI/Hud.uss");
        if (!EditorSceneManager.SaveScene(scene, SCENE)) throw new BuildFailedException("Scène non enregistrée");
        string saved = File.ReadAllText(SCENE);
        foreach (string field in new[] { "paint", "panel", "style" }) if (saved.Contains("  " + field + ": {fileID: 0}")) throw new BuildFailedException("La scène a perdu une référence · " + field);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SCENE, true) };
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Vallée des Sapins/Construire pour Mac")]
    public static void Mac()
    {
        Scene();
        Directory.CreateDirectory("Builds/Mac");
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { SCENE }, locationPathName = "Builds/Mac/Tycoon.app", target = BuildTarget.StandaloneOSX, options = BuildOptions.StrictMode });
        if (r.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Construction · " + r.summary.result);
        Debug.Log($"VALLEE PRETE · {r.summary.outputPath} · {r.summary.totalSize / 1048576} Mo");
    }
}
