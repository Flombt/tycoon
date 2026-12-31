using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class Construire
{
    public static void Temoin()
    {
        const string scenePath = "Assets/Corail.unity";
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Dalle corail").AddComponent<Grimpe>().shader = Shader.Find("Standard");
        if (!EditorSceneManager.SaveScene(scene, scenePath)) throw new System.Exception("Scène manquante");
        PlayerSettings.defaultScreenWidth = 486;
        PlayerSettings.defaultScreenHeight = 864;
        PlayerSettings.runInBackground = true;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        QualitySettings.antiAliasing = 4;
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] {scenePath}, locationPathName = "Builds/Grimpe.exe",
            target = BuildTarget.StandaloneWindows64, options = BuildOptions.StrictMode
        });
        if (report.summary.result != BuildResult.Succeeded) throw new System.Exception("Build " + report.summary.result);
    }
}
