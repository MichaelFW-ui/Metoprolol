#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;

public static class ShantenEditorTest
{
    [MenuItem("Tools/Mahjong/测试 Shanten 向听计算")]
    public static void RunShantenTests()
    {
        TestShantenRegular();
        TestShantenChiitoitsu();
        TestShantenKokushi();
    }

    private static void Run(string tehaiStr, int expected, string label = "")
    {
        var tehai = new Tehai(tehaiStr);
        var shanten = new Shanten();
        int result = shanten.CalculateShanten(tehai, false, false);

        string prefix = string.IsNullOrEmpty(label) ? tehaiStr : $"[{label}] {tehaiStr}";

        if (result == expected)
        {
            Debug.Log($"✅ {prefix} → 向听数 {result}");
        }
        else
        {
            Debug.LogError($"❌ {prefix} → 向听数 {result}，期望 {expected}");
        }
    }

    private static void RunChiitoitsu(string tehaiStr, int expected)
    {
        var tehai = new Tehai(tehaiStr);
        var shanten = new Shanten();
        int result = shanten.CalculateShantenChiitoitsu(tehai);

        if (result == expected)
        {
            Debug.Log($"✅ [七对子] {tehaiStr} → 向听数 {result}");
        }
        else
        {
            Debug.LogError($"❌ [七对子] {tehaiStr} → 向听数 {result}，期望 {expected}");
        }
    }

    private static void RunKokushi(string tehaiStr, int expected)
    {
        var tehai = new Tehai(tehaiStr);
        var shanten = new Shanten();
        int result = shanten.CalculateShantenKokushi(tehai);

        if (result == expected)
        {
            Debug.Log($"✅ [国士无双] {tehaiStr} → 向听数 {result}");
        }
        else
        {
            Debug.LogError($"❌ [国士无双] {tehaiStr} → 向听数 {result}，期望 {expected}");
        }
    }

    private static void TestShantenRegular()
    {
        Run("111234567s11p567m", Shanten.AGARI_STATE);
        Run("111345677s11p567m", 0);
        Run("111345677s15p567m", 1);
        Run("11134567s15p1578m", 2);
        Run("113456s1358p1358m", 3);
        Run("1589s13588p1358m1z", 4);
        Run("159s13588p1358m12z", 5);
        Run("1589s258p1358m123z", 6);
        Run("11123456788999s", Shanten.AGARI_STATE);
        Run("11122245679999s", 0);
        Run("4566677s1367p8m12z", 2);
        Run("14s3356p3678m2567z", 4);
        Run("159s17p359m123567z", 7);
        Run("1111222235555m1z", 0);
        Run("11112222333444z", 1);
        Run("11m111122223333z", 2);
        Run("23m111122223333z", 2);
        Run("111345677s1p567m", 1);
        Run("111345677s567m", 1);
        Run("111345677s56m", 0);
        Run("123456789m1111z", 1);
        Run("123456789m1111p", 1);
        Run("112233s123p1111m", 1);
        Run("1111222333444z", 1);
        Run("11m11112222333z", 2);
        Run("23m11112222333z", 2);
        Run("1111222233334z", 3);
    }

    private static void TestShantenChiitoitsu()
    {
        RunChiitoitsu("114477s114477p77m", Shanten.AGARI_STATE);
        RunChiitoitsu("114477s114477p76m", 0);
        RunChiitoitsu("114477s114479p76m", 1);
        RunChiitoitsu("114477s14479p76m1z", 2);
        RunChiitoitsu("114477s13479p76m1z", 3);
        RunChiitoitsu("114467s13479p76m1z", 4);
        RunChiitoitsu("114367s13479p76m1z", 5);
        RunChiitoitsu("124367s13479p76m1z", 6);
        RunChiitoitsu("66677888s55p2255m", 1);
    }

    private static void TestShantenKokushi()
    {
        RunKokushi("19s19p19m12345677z", Shanten.AGARI_STATE);
        RunKokushi("129s19p19m1234567z", 0);
        RunKokushi("129s129p19m123456z", 1);
        RunKokushi("129s129p129m12345z", 2);
        RunKokushi("1239s129p129m2345z", 3);
        RunKokushi("1239s1239p129m345z", 4);
        RunKokushi("1239s1239p1239m45z", 5);
        RunKokushi("12349s1239p1239m5z", 6);
        RunKokushi("12349s12349p1239m", 7);
    }
}

#endif