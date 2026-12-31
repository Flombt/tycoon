using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class TycoonBuild
{
    [MenuItem("Mobile Tycoon/Compiler Windows")]
    public static void Windows()
    {
        string[] args = Environment.GetCommandLineArgs();
        int flag = Array.IndexOf(args, "-tycoon-output");
        if (flag == args.Length - 1) throw new BuildFailedException("Chemin de sortie manquant.");
        string output = flag >= 0 ? args[flag + 1] : "Builds/Windows";
        Directory.CreateDirectory(output);
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0) throw new BuildFailedException("Active une scène dans Build Profiles.");
        var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(output, "Tycoon.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.StrictMode
        });
        if (result.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException("Build Windows · " + result.summary.result);
        Debug.Log($"Windows prêt · {result.summary.outputPath}");
    }
}
