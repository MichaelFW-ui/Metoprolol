// BuildProfileResilient.cs
// 中文说明：按 Build Profile 构建；通过 SessionState 跨域重载持久化状态，确保切换后能继续执行。
// 需要 Unity 6（6000+）的 BuildProfile API。
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Compilation;
using UnityEngine;

[InitializeOnLoad]
public static class BuildProfileResilient
{
    // ---- 修改为你工程里的两个 Profile 资产路径 ----
    private const string LinuxServerProfilePath = "Assets/Settings/Build Profiles/New Linux Server Profile.asset";
    private const string WindowsProfilePath     = "Assets/Settings/Build Profiles/New Windows Profile.asset";
    private const string OutputLinuxDir         = "Build/LinuxServer/Output";
    private const string OutputWindowsDir       = "Build/Windows/Output";
    // --------------------------------------------------

    // SessionState keys（跨编译/重载保存）
    private const string KPhase        = "BPR_PHASE";
    private const string KPrevProfile  = "BPR_PREV_PROFILE_PATH";
    private const string KTargetProfile= "BPR_TARGET_PROFILE_PATH";
    private const string KOutputDir    = "BPR_OUTPUT_DIR";
    private const string KStartTime    = "BPR_START_TIME";

    private enum Phase { Idle=0, SwitchToTarget=1, WaitCompileA=2, Build=3, SwitchBack=4, WaitCompileB=5, Done=6 }

    static BuildProfileResilient()
    {
        // 编辑器加载/重载后自动恢复
        var phase = (Phase)SessionState.GetInt(KPhase, (int)Phase.Idle);
        if (phase != Phase.Idle && phase != Phase.Done)
        {
            // 继续跑
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Log($"[BPR] Resumed after domain reload. Phase={phase}");
        }
    }

    [MenuItem("Build/Resilient → Linux Server Profile")]
    public static void BuildLinuxServer()
    {
        StartRun(LinuxServerProfilePath, OutputLinuxDir);
    }

    [MenuItem("Build/Resilient → Windows Profile")]
    public static void BuildWindows()
    {
        StartRun(WindowsProfilePath, OutputWindowsDir);
    }

    private static void StartRun(string targetProfileAssetPath, string outDir)
    {
        var phase = (Phase)SessionState.GetInt(KPhase, (int)Phase.Idle);
        if (phase != Phase.Idle && phase != Phase.Done)
        {
            LogWarning("[BPR] Busy. Wait current run to finish.");
            return;
        }

        var target = AssetDatabase.LoadAssetAtPath<BuildProfile>(targetProfileAssetPath);
        if (target == null) { LogError($"[BPR] Cannot load BuildProfile: {targetProfileAssetPath}"); return; }

        var prev = BuildProfile.GetActiveBuildProfile();
        var prevPath = prev != null ? AssetDatabase.GetAssetPath(prev) : "";

        SessionState.SetInt(KPhase, (int)Phase.SwitchToTarget);
        SessionState.SetString(KPrevProfile, prevPath);
        SessionState.SetString(KTargetProfile, targetProfileAssetPath);
        SessionState.SetString(KOutputDir, outDir);
        SessionState.SetFloat(KStartTime, (float)EditorApplication.timeSinceStartup);

        TrySwitchActiveProfile(target);            // 这一步可能触发域重载
        RequestCompileAndWaitAsync(Phase.WaitCompileA, "[BPR] Switched target profile. Waiting recompile/import...");
    }

    private static void Tick()
    {
        var phase = (Phase)SessionState.GetInt(KPhase, (int)Phase.Idle);
        switch (phase)
        {
            case Phase.WaitCompileA:
                if (!IsBusy()) { SessionState.SetInt(KPhase, (int)Phase.Build); DoBuild(); }
                break;

            case Phase.SwitchBack:
                {
                    var prevPath = SessionState.GetString(KPrevProfile, "");
                    if (string.IsNullOrEmpty(prevPath))
                    {
                        SessionState.SetInt(KPhase, (int)Phase.Done);
                        break;
                    }
                    var prevProfile = AssetDatabase.LoadAssetAtPath<BuildProfile>(prevPath);
                    TrySwitchActiveProfile(prevProfile);        // 这一步也可能触发域重载
                    RequestCompileAndWaitAsync(Phase.WaitCompileB, $"[BPR] Restoring profile: {prevProfile?.name ?? "(default)"}; waiting recompile/import...");
                }
                break;

            case Phase.WaitCompileB:
                if (!IsBusy()) { SessionState.SetInt(KPhase, (int)Phase.Done); }
                break;

            case Phase.Done:
                Cleanup("[BPR] Done.");
                break;
        }
    }

    private static void DoBuild()
    {
        try
        {
            var profilePath = SessionState.GetString(KTargetProfile, "");
            var outputDir   = SessionState.GetString(KOutputDir, "");
            var profile     = AssetDatabase.LoadAssetAtPath<BuildProfile>(profilePath);
            if (profile == null) { LogError("[BPR] Build profile missing."); SessionState.SetInt(KPhase, (int)Phase.SwitchBack); return; }

            Directory.CreateDirectory(outputDir);
            var opts = new BuildPlayerWithProfileOptions
            {
                buildProfile     = profile,
                locationPathName = Path.Combine(outputDir, "Metoprolol")
            };
            Log($"[BPR] Build start: {profile.name} → {opts.locationPathName}");
            var report = BuildPipeline.BuildPlayer(opts);
            Log($"[BPR] Build result: {report.summary.result}, size={report.summary.totalSize} bytes");
        }
        catch (Exception e)
        {
            LogError("[BPR] Build failed: " + e);
        }
        finally
        {
            SessionState.SetInt(KPhase, (int)Phase.SwitchBack);
        }
    }

    // ---- Helpers ----
    private static void TrySwitchActiveProfile(BuildProfile p)
    {
        try
        {
            BuildProfile.SetActiveBuildProfile(p);
            Log($"[BPR] SetActiveBuildProfile: {p?.name ?? "(default)"}");
        }
        catch (Exception e)
        {
            LogError("[BPR] SetActiveBuildProfile failed: " + e);
        }
    }

    private static bool IsBusy()
    {
        const double MaxWait = 300; // 5 min
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            var t0 = SessionState.GetFloat(KStartTime, 0f);
            if (EditorApplication.timeSinceStartup - t0 > MaxWait)
            {
                LogError("[BPR] Timeout waiting for compilation/import.");
                SessionState.SetInt(KPhase, (int)Phase.SwitchBack);
                return false;
            }
            return true;
        }
        return false;
    }

    private static void RequestCompileAndWaitAsync(Phase nextPhase, string log)
    {
        AssetDatabase.SaveAssets();
        CompilationPipeline.RequestScriptCompilation();
        SessionState.SetFloat(KStartTime, (float)EditorApplication.timeSinceStartup);
        SessionState.SetInt(KPhase, (int)nextPhase);
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Log(log);
    }

    private static void Cleanup(string msg)
    {
        EditorApplication.update -= Tick;
        SessionState.EraseInt(KPhase);
        SessionState.EraseString(KPrevProfile);
        SessionState.EraseString(KTargetProfile);
        SessionState.EraseString(KOutputDir);
        SessionState.EraseFloat(KStartTime);
        Log(msg);
    }

    private static void Log(string s)      => Debug.Log(s);
    private static void LogWarning(string s)=> Debug.LogWarning(s);
    private static void LogError(string s)  => Debug.LogError(s);
}
