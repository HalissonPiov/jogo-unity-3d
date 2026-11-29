using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds do jogo, pelo menu "Rumo à Formatura" do Editor ou por linha de comando:
///   Unity -batchmode -quit -projectPath . -executeMethod BuildScript.BuildLinux -buildPath Build/RumoAFormatura.x86_64
///   Unity -batchmode -quit -projectPath . -executeMethod BuildScript.BuildWebGL  -buildPath Build/WebGL
///
/// A build WebGL ja sai pronta para o GitHub Pages: sem compressao (o Pages
/// nao envia os cabecalhos que os arquivos .gz/.br exigem) e em 1280x720.
/// </summary>
public static class BuildScript
{
    static readonly string[] Scenes = { "Assets/Scenes/Main.unity" };

    [MenuItem("Rumo à Formatura/Gerar build Linux")]
    public static void BuildLinux()
    {
        Build(BuildTarget.StandaloneLinux64, BuildTargetGroup.Standalone, ArgPath("Build/RumoAFormatura.x86_64"));
    }

    [MenuItem("Rumo à Formatura/Gerar build WebGL (GitHub Pages)")]
    public static void BuildWebGL()
    {
#if UNITY_EDITOR_LINUX
        // No Linux a Unity converte os sons para AAC (formato do WebGL) usando o
        // ffmpeg do sistema. Sem ele a conversao falha em silencio e a build web
        // sai SEM NENHUM SOM.
        if (!HasProgram("ffmpeg") && !HasProgram("avconv"))
        {
            string msg = "O ffmpeg não está instalado, então a Unity não consegue converter os sons para o WebGL " +
                         "e a build sairia sem áudio.\n\nInstale com:  sudo apt install ffmpeg\n" +
                         "Depois, na Unity, clique com o botão direito em Assets/Resources/Audio → Reimport e gere a build de novo.";
            Debug.LogError("[BuildScript] " + msg);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            else EditorUtility.DisplayDialog("Rumo à Formatura", msg, "OK");
            return;
        }
#endif
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.template = "APPLICATION:Default";
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;
        PlayerSettings.runInBackground = true;
        Build(BuildTarget.WebGL, BuildTargetGroup.WebGL, ArgPath("Build/WebGL"));
    }

    static bool HasProgram(string name)
    {
        string path = System.Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (var dir in path.Split(System.IO.Path.PathSeparator))
            if (dir.Length > 0 && System.IO.File.Exists(System.IO.Path.Combine(dir, name))) return true;
        return System.IO.File.Exists("/usr/bin/" + name);
    }

    static string ArgPath(string fallback)
    {
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "-buildPath") return args[i + 1];
        return fallback;
    }

    static void Build(BuildTarget target, BuildTargetGroup group, string path)
    {
        if (!BuildPipeline.IsBuildTargetSupported(group, target))
        {
            string msg = "O módulo de build para " + target + " não está instalado.\n" +
                         "Unity Hub → Installs → engrenagem da versão → Add modules.";
            Debug.LogError("[BuildScript] " + msg);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            else EditorUtility.DisplayDialog("Rumo à Formatura", msg, "OK");
            return;
        }
        var report = BuildPipeline.BuildPlayer(Scenes, path, target, BuildOptions.None);
        bool ok = report.summary.result == BuildResult.Succeeded;
        Debug.Log("[BuildScript] " + report.summary.result + " -> " + path);
        if (Application.isBatchMode)
        {
            if (!ok) EditorApplication.Exit(1);
        }
        else if (ok)
        {
            EditorUtility.RevealInFinder(path);
        }
    }
}
