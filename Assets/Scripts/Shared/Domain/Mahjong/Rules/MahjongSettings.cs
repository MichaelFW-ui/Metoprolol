using System;
using System.Reflection;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

/// <summary>
/// 麻将游戏规则设置（可序列化）
/// 每个房间持有一个独立的设置实例
/// </summary>
[Serializable]
public class MahjongSettings
{
    /// <summary>
    /// 立直后暗杠规则
    /// </summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum RiichiAnkanRule
    {
        NoChangeTenpai,    // 仅限不改变听牌
        NoChangeShape,     // 仅限不改变牌形
        AnyButFuriten      // 任意暗杠，但会立直振听
    }

    /// <summary>
    /// 赤宝牌设置
    /// </summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum AkaDoraSetting
    {
        NoAka = 0,      // 无赤宝牌
        Aka3 = 3,       // 3张赤宝牌（每种花色各1张红5）
        Aka4 = 4        // 4张赤宝牌（万子2张红5，饼子和索子各1张）
    }

    // --- 基本点数 ---
    public int StartingPoint { get; set; } = 25000;
    public int TopRequiredPoint { get; set; } = 30000;
    public bool Tobu { get; set; } = true;  // 击飞

    // --- 赤宝牌设置 ---
    public AkaDoraSetting AkaDora { get; set; } = AkaDoraSetting.Aka3;

    // --- 规则选项 ---
    public bool Kuitan { get; set; } = true;        // 食断
    public int Hanfu { get; set; } = 1;             // 番缚（日语叫「場風縛り」/「番縛り」）
    public bool EasyTip { get; set; } = true;       // 提示
    public bool OpenHandsAll { get; set; } = false; // 全部公开手牌
    public bool CanRiichiWithoutTsumo { get; set; } = false; // 允许剩余3张及以下的立直

    // --- 立直后暗杠规则 ---
    public RiichiAnkanRule RiichiAnkan { get; set; } = RiichiAnkanRule.NoChangeTenpai;

    // --- 特殊役满与流局 ---
    public bool Has四风连打 { get; set; } = true;
    public bool Has四家立直 { get; set; } = true;
    public bool Has四杠散了 { get; set; } = true;
    public bool Has三家和了 { get; set; } = false;
    public bool HasPao_大三元 { get; set; } = true;
    public bool HasPao_大四喜 { get; set; } = true;
    public bool HasPao_大明杠 { get; set; } = false;
    public bool HasPao_四杠子 { get; set; } = false;
    public bool HasDoubleYakuman { get; set; } = true;

    // --- 辅助属性（根据AkaDora计算，不序列化）---
    [JsonIgnore]
    public bool UseAka => AkaDora != AkaDoraSetting.NoAka;

    [JsonIgnore]
    public bool Use3Aka => AkaDora == AkaDoraSetting.Aka3;

    [JsonIgnore]
    public bool Use4Aka => AkaDora == AkaDoraSetting.Aka4;

    // --- 序列化方法 ---
    public string ToJson()
    {
        return JsonConvert.SerializeObject(this, Formatting.None);
    }

    public static MahjongSettings FromJson(string json)
    {
        if (string.IsNullOrEmpty(json))
            return CreateDefault();

        try
        {
            return JsonConvert.DeserializeObject<MahjongSettings>(json) ?? CreateDefault();
        }
        catch
        {
            return CreateDefault();
        }
    }

    public static MahjongSettings CreateDefault()
    {
        return new MahjongSettings();
    }

    public MahjongSettings Clone()
    {
        return FromJson(ToJson());
    }

    // --- 赤宝牌便捷设置方法 ---
    public void SetNoAka()
    {
        AkaDora = AkaDoraSetting.NoAka;
    }

    public void Set3Aka()
    {
        AkaDora = AkaDoraSetting.Aka3;
    }

    public void Set4Aka()
    {
        AkaDora = AkaDoraSetting.Aka4;
    }

    // --- 调试输出 ---
    public string DumpSettings()
    {
        var sb = new StringBuilder();
        var type = typeof(MahjongSettings);

        foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (prop.GetCustomAttribute<JsonIgnoreAttribute>() != null)
                continue;
            sb.AppendLine($"{prop.Name}: {prop.GetValue(this)}");
        }

        return sb.ToString();
    }

    public override string ToString()
    {
        return $"MahjongSettings[StartingPoint={StartingPoint}, AkaDora={AkaDora}, Kuitan={Kuitan}]";
    }
}
