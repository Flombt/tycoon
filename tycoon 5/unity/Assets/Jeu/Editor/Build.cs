// Crée le matériau, le panneau et la scène, puis compile Builds/Mac/Tycoon.app.
using System;
using System.IO;
using System.Linq;
using Orbitri;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

public static class Build
{
    const string Folder = "Assets/Jeu/Scene", Scene = Folder + "/Game.unity";

    static T Load<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new Exception("Introuvable : " + path);
    static T Get<T>(string path, Func<T> make) where T : UnityEngine.Object
    {
        var o = AssetDatabase.LoadAssetAtPath<T>(path); if (o) return o;
        o = make(); AssetDatabase.CreateAsset(o, path); return o;
    }

    [MenuItem("Orbitri/Créer la scène")]
    public static void MakeScene()
    {
        Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
        var shader = Load<Shader>("Assets/Jeu/View/Orbitri.shader");
        if (ShaderUtil.ShaderHasError(shader)) throw new Exception("Le shader ne compile pas : " + string.Join(" | ", ShaderUtil.GetShaderMessages(shader).Select(m => m.line + " " + m.message)));
        var material = Get(Folder + "/Station.mat", () => new Material(shader)); material.shader = shader;
        var panel = Get(Folder + "/Panneau.asset", ScriptableObject.CreateInstance<PanelSettings>);
        panel.themeStyleSheet = AssetDatabase.FindAssets("t:ThemeStyleSheet").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>).FirstOrDefault(t => t) ?? throw new Exception("Thème UI Toolkit introuvable");
        panel.scaleMode = PanelScaleMode.ConstantPixelSize; panel.scale = 1; panel.clearColor = false; panel.forceGammaRendering = true; EditorUtility.SetDirty(panel); EditorUtility.SetDirty(material);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var o = new GameObject("Orbitri"); var eye = o.AddComponent<Camera>();
        eye.cullingMask = 0; eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = new Color(.02f, .04f, .12f); eye.allowMSAA = false; eye.allowHDR = false; eye.useOcclusionCulling = false; eye.orthographic = true;
        var main = o.AddComponent<Main>(); main.Station = material; main.Panel = panel; main.Style = Load<StyleSheet>("Assets/Jeu/UI/Hud.uss");
        EditorSceneManager.SaveScene(scene, Scene); AssetDatabase.SaveAssets();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
    }

    public static void Mac()
    {
        int code = 1;
        try
        {
            MakeScene();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = "Builds/Mac/Tycoon.app", target = BuildTarget.StandaloneOSX, options = BuildOptions.StrictMode });
            code = report.summary.result == BuildResult.Succeeded ? 0 : 1;
            Debug.Log($"Orbitri : compilation {report.summary.result}, {report.summary.totalErrors} erreur(s), {report.summary.totalSize / 1048576} Mo");
        }
        catch (Exception e) { Debug.LogException(e); }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }
}
