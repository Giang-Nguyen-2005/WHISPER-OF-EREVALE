using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// One-click / batch-mode Windows build of the scenes enabled in Build Settings.
// Batch: Unity.exe -batchmode -quit -projectPath <path> -executeMethod PortfolioBuild.BuildWindows
public static class PortfolioBuild
{
    public const string OutputPath = "Builds/WhisperOfErevale/WhisperOfErevale.exe";

    /// <summary>"-buildOutput <path to .exe>" builds somewhere else, so a build that is being played stays untouched.</summary>
    private static string Output(string fallback = OutputPath)
    {
        string[] args = System.Environment.GetCommandLineArgs();
        int at = System.Array.IndexOf(args, "-buildOutput");
        return at >= 0 && at + 1 < args.Length ? args[at + 1] : fallback;
    }

    [MenuItem("Tools/Erevale/Build Windows (Portfolio)")]
    public static void BuildWindows()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Output(),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        Debug.Log($"Portfolio build: {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalSize / (1024 * 1024)} MB");
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    // Batch: -buildTarget WebGL -executeMethod PortfolioBuild.BuildWeb. The web settings are put back after the build.
    [MenuItem("Tools/Erevale/Build Web (Portfolio)")]
    public static void BuildWeb()
    {
        var compression = PlayerSettings.WebGL.compressionFormat; bool fallback = PlayerSettings.WebGL.decompressionFallback; string template = PlayerSettings.WebGL.template;
        BuildReport report;
        try
        {
            // Compressed files that also load from hosts that send no Content-Encoding header.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip; PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.template = "PROJECT:Erevale";
            report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = Output("Builds/WhisperOfErevale-web"),
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });
        }
        finally
        {
            PlayerSettings.WebGL.compressionFormat = compression; PlayerSettings.WebGL.decompressionFallback = fallback; PlayerSettings.WebGL.template = template;
            AssetDatabase.SaveAssets();
        }
        Debug.Log($"Portfolio build: {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalSize / (1024 * 1024)} MB");
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
