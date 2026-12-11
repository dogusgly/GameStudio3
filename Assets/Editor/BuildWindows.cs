using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Builds a Windows 64-bit player of the scenes listed in Build Settings.
// Menu: Tools > Build Windows. Output goes next to the project folder (outside the git repo).
[InitializeOnLoad]
public static class BuildWindows
{
    public const string OutputFolder = "C:/Users/dogus/OneDrive/Belgeler/GameStudio3_Build";

    // Drop a file at Temp/build_request.txt and the open Editor builds, then writes Temp/build_result.txt.
    static readonly string RequestFile = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Temp", "build_request.txt");
    static readonly string ResultFile = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Temp", "build_result.txt");

    static BuildWindows()
    {
        EditorApplication.update += Poll;
    }

    static void Poll()
    {
        if (!File.Exists(RequestFile) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        File.Delete(RequestFile);
        string result;
        try { result = Build(); }
        catch (System.Exception e) { result = "EXCEPTION: " + e; }
        File.WriteAllText(ResultFile, result);
    }

    [MenuItem("Tools/Build Windows")]
    public static string Build()
    {
        var scenes = new System.Collections.Generic.List<string>();
        foreach (var s in EditorBuildSettings.scenes)
            if (s.enabled) scenes.Add(s.path);

        Directory.CreateDirectory(OutputFolder);
        var options = new BuildPlayerOptions
        {
            scenes = scenes.ToArray(),
            locationPathName = OutputFolder + "/GameStudio3.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildSummary summary = BuildPipeline.BuildPlayer(options).summary;
        string result = summary.result + " | " + summary.totalErrors + " errors, " + summary.totalWarnings +
                        " warnings | " + (summary.totalSize / (1024 * 1024)) + " MB | " + summary.outputPath;
        Debug.Log("[BuildWindows] " + result);
        return result;
    }
}
