// Fabrique la scène et l'application. Appelé en ligne de commande : -executeMethod Build.Mac
using System;
using System.IO;
using Trone;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

public static class Build
{
    const string JEU = "Assets/Jeu/", SCENE = JEU + "Scene/Game.unity", MATIERE = JEU + "Scene/Monde.mat", PANNEAU = JEU + "Scene/Panneau.asset";

    static T Garder<T>(string chemin, Func<T> faire) where T : UnityEngine.Object { var o = AssetDatabase.LoadAssetAtPath<T>(chemin); if (!o) { o = faire(); AssetDatabase.CreateAsset(o, chemin); } return o; }
    static T Lire<T>(string chemin) where T : UnityEngine.Object { var o = AssetDatabase.LoadAssetAtPath<T>(chemin); if (!o) throw new Exception("Introuvable ou illisible : " + chemin); return o; }

    [MenuItem("Trône & Cie/Refaire la scène")]
    public static void Scene()
    {
        // Mêmes couleurs que le web : calculs en gamma, sans conversion.
        PlayerSettings.colorSpace = ColorSpace.Gamma; PlayerSettings.runInBackground = true; PlayerSettings.SplashScreen.showUnityLogo = false; PlayerSettings.SplashScreen.show = false; PlayerSettings.resizableWindow = true;
        PlayerSettings.defaultScreenWidth = 486; PlayerSettings.defaultScreenHeight = 864; PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        var shader = Lire<Shader>(JEU + "View/Monde.shader"); if (ShaderUtil.ShaderHasError(shader)) throw new Exception("Le shader Monde ne compile pas");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var o = new GameObject("Jeu"); var c = new GameObject("Vue"); var vue = c.AddComponent<Camera>(); vue.orthographic = true; vue.clearFlags = CameraClearFlags.SolidColor; vue.cullingMask = 0; c.AddComponent<AudioListener>();      // pas sur « Jeu » : OnAudioFilterRead y filtrerait aussi la sortie
        var jeu = o.AddComponent<Main>(); jeu.vue = vue; jeu.monde3d = Garder(MATIERE, () => new Material(shader)); jeu.monde3d.shader = shader; jeu.style = Lire<StyleSheet>(JEU + "UI/Hud.uss");
        jeu.panneau = Garder(PANNEAU, ScriptableObject.CreateInstance<PanelSettings>); jeu.panneau.themeStyleSheet = Lire<ThemeStyleSheet>("Assets/UI Toolkit/UnityThemes/UnityDefaultRuntimeTheme.tss"); jeu.panneau.scaleMode = PanelScaleMode.ConstantPixelSize; EditorUtility.SetDirty(jeu.panneau); EditorUtility.SetDirty(jeu.monde3d);
        EditorSceneManager.SaveScene(scene, SCENE); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SCENE, true) }; AssetDatabase.SaveAssets();
    }

    [MenuItem("Trône & Cie/Construire pour Mac")]
    public static void Mac()
    {
        Scene(); Directory.CreateDirectory("Builds/Mac");
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { SCENE }, locationPathName = "Builds/Mac/Tycoon.app", target = BuildTarget.StandaloneOSX, options = BuildOptions.None });
        Debug.Log($"Construction : {r.summary.result}, {r.summary.totalErrors} erreurs, {r.summary.totalSize / 1048576} Mo"); if (r.summary.result != BuildResult.Succeeded) throw new Exception("La construction a échoué");
    }
}
