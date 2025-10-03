using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;

public static class BuildServer
{
    [MenuItem("Tools/Build/Linux Dedicated Server (ServerOnly Scene)")]
    public static void BuildLinuxServer()
    {
        var outDir = "Build/LinuxServer";
        Directory.CreateDirectory(outDir);

        var scenes = new[] { "Assets/Scenes/ServerOnly.unity" };

        var opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(outDir, "GameServer.x86_64"),
            target = BuildTarget.StandaloneLinux64,
            options = BuildOptions.CompressWithLz4HC
        };

        // 🔑 专服子目标（替代 EnableHeadlessMode）
        EditorUserBuildSettings.standaloneBuildSubtarget = StandaloneBuildSubtarget.Server;

        var report = BuildPipeline.BuildPlayer(opts);

        if (report.summary.result == BuildResult.Succeeded)
            Debug.Log($"✅ Build succeeded: {report.summary.outputPath}");
        else
            Debug.LogError($"❌ Build failed: {report.summary.result}");
    }
}
