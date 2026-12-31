// Crée la scène du jeu puis compile Builds/Mac/Tycoon.app. Appelé par -executeMethod Build.Mac.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

public static class Build
{
    const string SCENE = "Assets/Jeu/Scene/Game.unity", APP = "Builds/Mac/Tycoon.app", PANNEAU = "Assets/Jeu/UI/Panneau.asset";

    [MenuItem("Jeu/Créer la scène")]
    public static void Scene()
    {
        // Mêmes mélanges de couleurs que dans un navigateur : interface et ville en sRGB.
        if (PlayerSettings.colorSpace != ColorSpace.Gamma) PlayerSettings.colorSpace = ColorSpace.Gamma;
        var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var o = new GameObject("Jeu");
        var c = o.AddComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.cullingMask = 0; c.allowMSAA = false; c.allowHDR = false; new GameObject("Oreille").AddComponent<AudioListener>();   // à part : le son fabriqué se branche sur la source
        o.AddComponent<AudioSource>(); o.AddComponent<ClesEnMain.Sound>(); o.AddComponent<ClesEnMain.Capture>(); var m = o.AddComponent<ClesEnMain.Main>();
        m.fragments = Charger<Shader>("Assets/Jeu/View/Ville.shader"); m.enseigne = Charger<Shader>("Assets/Jeu/View/Enseigne.shader"); m.style = Charger<StyleSheet>("Assets/Jeu/UI/Hud.uss");
        var p = AssetDatabase.LoadAssetAtPath<PanelSettings>(PANNEAU); if (p == null) { p = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(p, PANNEAU); }
        p.themeStyleSheet = Charger<ThemeStyleSheet>("Assets/UI Toolkit/UnityThemes/UnityDefaultRuntimeTheme.tss"); p.scaleMode = PanelScaleMode.ConstantPixelSize; p.clearColor = false; EditorUtility.SetDirty(p); AssetDatabase.SaveAssets();
        m.panneau = p; var d = o.AddComponent<UIDocument>(); d.panelSettings = p;
        Directory.CreateDirectory("Assets/Jeu/Scene"); if (!EditorSceneManager.SaveScene(s, SCENE)) throw new Exception("Scène non enregistrée");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SCENE, true) };
    }
    static T Charger<T>(string chemin) where T : UnityEngine.Object { var a = AssetDatabase.LoadAssetAtPath<T>(chemin); if (a == null) throw new Exception("Introuvable : " + chemin); return a; }

    [MenuItem("Jeu/Compiler pour Mac")]
    public static void Mac()
    {
        try
        {
            Scene(); Directory.CreateDirectory("Builds/Mac");
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { SCENE }, locationPathName = APP, target = BuildTarget.StandaloneOSX, options = BuildOptions.None });
            Debug.Log("Compilation : " + r.summary.result + ", " + r.summary.totalErrors + " erreur(s)");
            if (r.summary.result != BuildResult.Succeeded) Sortir(1);
        }
        catch (Exception e) { Debug.LogException(e); Sortir(1); }
    }
    static void Sortir(int code) { if (Application.isBatchMode) EditorApplication.Exit(code); else throw new Exception("Compilation en échec"); }
}
