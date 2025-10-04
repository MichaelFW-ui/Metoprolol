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

        // —— 保存原状态
        var prevTarget       = EditorUserBuildSettings.activeBuildTarget;           // 仅记录，尽量不切平台
        var prevSubtarget    = EditorUserBuildSettings.standaloneBuildSubtarget;
        var prevDev          = EditorUserBuildSettings.development;
#if UNITY_6000_0_OR_NEWER
        // 新版通常用 Subtarget=Server 取代 Headless 选项
#else
        var prevHeadless     = EditorUserBuildSettings.enableHeadlessMode;
#endif

        try
        {
            // —— 设置“专服”子目标（等价于无图形的 Server）
            EditorUserBuildSettings.standaloneBuildSubtarget = StandaloneBuildSubtarget.Server;

            // 如果你不需要切换 Active 平台，直接 BuildPipeline.BuildPlayer 即可。
            // Unity 近些版本可在“非激活平台”直接构建；如遇你的版本会强制切换，请使用方案 B。
            var report = BuildPipeline.BuildPlayer(opts);

            if (report.summary.result == BuildResult.Succeeded)
                Debug.Log($"✅ Build succeeded: {report.summary.outputPath}");
            else
                Debug.LogError($"❌ Build failed: {report.summary.result}");
        }
        finally
        {
            // —— 100% 复原（无论成功失败）
            EditorUserBuildSettings.standaloneBuildSubtarget = prevSubtarget;
            EditorUserBuildSettings.development = prevDev;
#if !UNITY_6000_0_OR_NEWER
            EditorUserBuildSettings.enableHeadlessMode = prevHeadless;
#endif
            // 不主动切回 prevTarget，避免触发不必要的 Domain Reload。
            // 如果你确实在别处切了平台，请改用方案 B。
            Debug.Log("↩️ Build settings restored.");
        }
    }
}
