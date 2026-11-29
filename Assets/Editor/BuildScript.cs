using UnityEditor;
using UnityEngine;

/// <summary>
/// Build por linha de comando:
///   Unity -batchmode -quit -projectPath . -executeMethod BuildScript.BuildLinux -buildPath Build/RumoAFormatura.x86_64
/// </summary>
public static class BuildScript
{
    public static void BuildLinux()
    {
        string path = "Build/RumoAFormatura.x86_64";
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "-buildPath") path = args[i + 1];
        var report = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/Main.unity" }, path,
                                               BuildTarget.StandaloneLinux64, BuildOptions.None);
        Debug.Log("[BuildScript] " + report.summary.result + " -> " + path);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }
}
