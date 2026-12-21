using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

// =============================================================
// OutDriftWebBuild (Editor only)
// PURPOSE: Builds the browser (WebGL) version of OutDrift for web portals
//          such as CrazyGames, with the right settings in one click:
//            - the OutDrift page template (fills the frame, relative paths,
//              loading bar, Space and arrows never scroll the page)
//            - Brotli compression (.br files), as CrazyGames asks; the host
//              must serve them with Content-Encoding: br
//            - smaller code (IL2CPP optimised for size)
//          Output: Builds/WebGL. For CrazyGames upload the Build folder.
//          Menu: Tools > OutDrift > Build WebGL (browser).
//          Batch: Unity -batchmode -projectPath . -executeMethod OutDriftWebBuild.BatchBuild -quit
//          itch.io / any web host: Tools > OutDrift > Build WebGL (itch.io) builds to
//          Builds/WebGL-itch with a decompression fallback, so it runs even when the host
//          does not send Content-Encoding headers. Zip the folder's contents and upload.
// ATTACH TO: nothing (editor menu). Needs the WebGL Build Support module.
// =============================================================
public static class OutDriftWebBuild
{
    const string OutDir = "Builds/WebGL";

    [MenuItem("Tools/OutDrift/Build WebGL (browser)")]
    public static void Build() => Build(OutDir, false);

    [MenuItem("Tools/OutDrift/Build WebGL (itch.io)")]
    public static void BuildItch() => Build("Builds/WebGL-itch", true);

    static void Build(string outDir, bool fallback)
    {
        PlayerSettings.WebGL.template = "PROJECT:OutDrift";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
        // No fallback: files keep the standard .br names, which CrazyGames detects and serves with
        // the right Content-Encoding header (a fallback build renames them .unityweb).
        // itch.io: fallback on, so the page unpacks the files itself on any host.
        PlayerSettings.WebGL.decompressionFallback = fallback;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.None;
        PlayerSettings.WebGL.nameFilesAsHashes = false;
        PlayerSettings.runInBackground = false;
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Low);
        PlayerSettings.stripEngineCode = true;

        string[] scenes =
        {
            "Assets/_Project/Scenes/MainMenu.unity",
            "Assets/_Project/Scenes/EndlessRun.unity",
            "Assets/_Project/Scenes/VersusArena.unity",
        };
        if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes, locationPathName = outDir, target = BuildTarget.WebGL, options = BuildOptions.None,
        });
        long total = 0;
        int files = 0;
        if (Directory.Exists(outDir))
            foreach (string f in Directory.GetFiles(outDir, "*", SearchOption.AllDirectories)) { total += new FileInfo(f).Length; files++; }
        Debug.Log($"OutDrift WebGL: {report.summary.result}, {files} files, {total / 1048576f:0.0} MB in {outDir}");
    }

    public static void BatchBuild()
    {
        Build();
        EditorApplication.Exit(0);
    }

    public static void BatchBuildItch()
    {
        BuildItch();
        EditorApplication.Exit(0);
    }
}
