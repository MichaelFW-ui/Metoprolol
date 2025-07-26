using UnityEditor;
using UnityEngine;
using System.Reflection;
using System.Text;
public static class MahjongSettings
{
    /// <summary>
    /// 立直后暗杠规则
    /// </summary>
    public enum RiichiAnkanRule
    {
        NoChangeTenpai,    // 仅限不改变听牌
        NoChangeShape,     // 仅限不改变牌形
        AnyButFuriten      // 任意暗杠，但会立直振听
    }

    // --- 基本点数 ---
    public static int StartingPoint = 25000;
    public static int TopRequiredPoint = 30000;
    public static bool Tobu = true;  // 击飞

    // --- 赤宝牌（Aka Dora）设置（受保护）---
    public static bool AkaDora { get; private set; } = true;
    public static bool Use3Aka { get; private set; } = true;
    public static bool Use4Aka { get; private set; } = false;


    // --- 规则选项 ---
    public static bool Kuitan = true;        // 食断
    public static int Hanfu = 1;             // 番缚（日语叫「場風縛り」/「番縛り」）
    public static bool EasyTip = true;       // 提示
    public static bool OpenHandsAll = false; // 全部公开手牌

    public static bool CanRiichiWithoutTsumo = false; // 允许剩余3张及以下的立直

    // --- 立直后暗杠规则 ---
    public static RiichiAnkanRule RiichiAnkan = RiichiAnkanRule.NoChangeTenpai;



    // --- 特殊役满与流局 ---
    public static bool Has四风连打 = true;
    public static bool Has四家立直 = true;
    public static bool Has四杠散了 = true;
    public static bool Has三家和了 = false;
    public static bool HasPao_大三元 = true;
    public static bool HasPao_大四喜 = true;
    public static bool HasPao_大明杠 = false;
    public static bool HasPao_四杠子 = false;
    public static bool HasDoubleYakuman = true;
    // --- 切换函数（保证 AkaDora 状态合法）---
    public static void SetNoAka()
    {
        AkaDora = false;
        Use3Aka = false;
        Use4Aka = false;
    }

    public static void Set3Aka()
    {
        AkaDora = true;
        Use3Aka = true;
        Use4Aka = false;
    }

    public static void Set4Aka()
    {
        AkaDora = true;
        Use3Aka = false;
        Use4Aka = true;
    }

    public static string DumpSettings()
    {
        var sb = new StringBuilder();
        var type = typeof(MahjongSettings);

        foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            sb.AppendLine($"{field.Name}: {field.GetValue(null)}");
        }

        foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Static))
        {
            sb.AppendLine($"{prop.Name}: {prop.GetValue(null)}");
        }

        return sb.ToString();
    }
}
