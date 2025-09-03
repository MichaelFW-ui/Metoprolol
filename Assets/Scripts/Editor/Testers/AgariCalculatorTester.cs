#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;
using System;
using System.Linq;
using static TileDefs;
using System.Collections.Generic;

public static class AgariCalculatorTester
{
    [MenuItem("Tools/Mahjong/测试立直后暗杠检查")]
    public static void TestAnkanAfterRiichi()
    {
        Debug.Log("===== 🀄 立直后暗杠检查测试开始 =====");

        try
        {
            // 总是应该返回true的测试用例
            TestOne("12345m 567s 11222z", "2z", 4, true, true);
            TestOne("12345m 444567s 11z", "4s", 4, true, true);
            TestOne("22m 11112356p 444s", "4s", 4, true, true);

            // 总是应该返回false的测试用例
            TestOne("123456m 4445s 111z", "4s", 4, true, false);
            TestOne("123456m 4445s 111z", "4s", 4, false, false);

            // 听牌形状改变的测试用例
            TestOne("1113444p 222z", "1p", 3, true, false);
            TestOne("1113444p 222z", "1p", 3, false, true);
            TestOne("1113444p 222z", "4p", 3, true, false);
            TestOne("1113444p 222z", "2z", 3, true, true);

            // 和牌形状改变的测试用例
            TestOne("23m 999p 33345666s", "3s", 4, true, false);
            TestOne("23m 999p 33345666s", "6s", 4, true, false);
            TestOne("23m 999p 33345666s", "6s", 4, false, true);
            TestOne("23m 999p 33345666s", "9p", 4, true, true);

            // 1m杠会破坏九莲宝灯但当前实现不考虑役种
            TestOne("1113445678999m", "1m", 4, true, true);
            TestOne("1113445678999m", "9m", 4, true, false);
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ 测试失败: {e.Message}");
            Debug.LogException(e);
        }

        Debug.Log("===== ✅ 立直后暗杠检查测试结束 =====");
    }

    private static void TestOne(string handStr, string tileStr, byte len_div3, bool strict, bool expected)
    {
        Debug.Log($"\n测试手牌: {handStr} 杠牌: {tileStr} len_div3: {len_div3} strict: {strict}");

        try
        {
            var tehai = new Tehai(handStr);
            var tile = Tile.FromString(tileStr);
            // Debug.Log($"{tehai}, {tile}");
            // 重要！
            tehai += tile;
            bool actual = AgariCalculator.CheckAnkanAfterRiichi(tehai, tile, len_div3, strict);

            if (actual == expected)
            {
                Debug.Log($"✅ 通过: 预期 {expected} 实际 {actual}");
            }
            else
            {
                Debug.LogError($"❌ 失败: 预期 {expected} 实际 {actual}");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"测试失败: {e.Message}");
            Debug.LogException(e);
        }
    }
}
#endif