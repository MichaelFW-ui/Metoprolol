using System;
using System.Collections.Generic;

/// <summary>
/// 在 YakuResult 基础上扩展的结算结果，包含宝牌计数并提供番数拆解。
/// </summary>
public class AgariYakuAndDoraResult : YakuResult
{
    private const int MaxBonusCount = 64;

    private static readonly YakuDefinition[] yakuDefinitions =
    {
        new ("门前清自摸", r => r.MenzenTsumo, 1, 0),
        new ("立直", r => r.Riichi, 1, 0),
        new ("一发", r => r.Ippatsu, 1, 0),
        new ("断幺九", r => r.Tanyao, 1, 1),
        new ("平和", r => r.Pinfu, 1, 0),
        new ("一杯口", r => r.Iipeikou, 1, 0),
        new ("役牌·白", r => r.YakuhaiHaku, 1, 1),
        new ("役牌·发", r => r.YakuhaiHatsu, 1, 1),
        new ("役牌·中", r => r.YakuhaiChun, 1, 1),
        new ("役牌·自风", r => r.YakuhaiSelfWind, 1, 1),
        new ("役牌·场风", r => r.YakuhaiRoundWind, 1, 1),
        new ("抢杠", r => r.Chankan, 1, 1),
        new ("岭上开花", r => r.RinshanKaihou, 1, 1),
        new ("海底摸月", r => r.Haitei, 1, 1),
        new ("河底捞鱼", r => r.Houtei, 1, 1),
        new ("双立直", r => r.DoubleRiichi, 1, 0),
        new ("七对子", r => r.Chiitoitsu, 2, 0),
        new ("对对和", r => r.Toitoi, 2, 2),
        new ("三暗刻", r => r.Sanankou, 2, 2),
        new ("三色同刻", r => r.SanshokuDoukou, 2, 2),
        new ("三色同顺", r => r.SanshokuDoujun, 2, 1),
        new ("混老头", r => r.Honroutou, 2, 2),
        new ("一气通贯", r => r.Ittsuu, 2, 1),
        new ("混全带幺九", r => r.Chanta, 2, 1),
        new ("小三元", r => r.Shousangen, 2, 2),
        new ("三杠子", r => r.Sankantsu, 2, 2),
        new ("混一色", r => r.Honitsu, 3, 2),
        new ("纯全带幺九", r => r.Junchan, 3, 2),
        new ("两杯口", r => r.Ryanpeikou, 3, 0),
        new ("流局满贯", r => r.NagashiMangan, 5, 5),
        new ("清一色", r => r.Chinitsu, 6, 5),
        new ("天和", r => r.Tenhou, 1, 0),
        new ("地和", r => r.Chiihou, 1, 0),
        new ("人和", r => r.Renhou, 1, 0),
        new ("绿一色", r => r.Ryuuiisou, 1, 1),
        new ("大三元", r => r.Daisangen, 1, 1),
        new ("四暗刻", r => r.Suuankou, 1, 0),
        new ("清老头", r => r.Chinroutou, 1, 1),
        new ("国士无双", r => r.KokushiMusou, 1, 0),
        new ("九莲宝灯", r => r.ChuurenPoutou, 1, 0),
        new ("字一色", r => r.Tsuiisou, 1, 1),
        new ("小四喜", r => r.Shousuushii, 1, 1),
        new ("四杠子", r => r.Suukantsu, 1, 1),
        new ("四暗刻单骑", r => r.SuuankouTanki, 2, 0),
        new ("大四喜", r => r.Daisuushii, 2, 2),
        new ("纯正九莲宝灯", r => r.JunseiChuuren, 2, 0),
        new ("国士无双十三面", r => r.Kokushi13, 2, 0),
    };

    private static readonly uint definitionHash = ComputeDefinitionHash();

    private int dora;
    private int akaDora;
    private int uraDora;

    public static uint DefinitionHash => definitionHash;

    public int Han { get; set; }
    public int Fu { get; set; }

    public int Dora
    {
        get => dora;
        set => dora = ValidateBonus(value, nameof(Dora));
    }

    public int AkaDora
    {
        get => akaDora;
        set => akaDora = ValidateBonus(value, nameof(AkaDora));
    }

    public int UraDora
    {
        get => uraDora;
        set => uraDora = ValidateBonus(value, nameof(UraDora));
    }

    public IReadOnlyList<(string yakuName, int hanValue)> GetHanBreakdown()
    {
        var list = new List<(string yakuName, int hanValue)>();
        bool isMenzen = IsMenzen;

        foreach (var def in yakuDefinitions)
        {
            if (!def.IsActive(this)) continue;
            int han = isMenzen ? def.MenzenHan : def.OpenHan;
            if (han <= 0) continue;
            list.Add((def.Name, han));
        }

        if (Dora > 0) list.Add(("宝牌", Dora));
        if (AkaDora > 0) list.Add(("红宝牌", AkaDora));
        if (UraDora > 0) list.Add(("里宝牌", UraDora));

        return list;
    }

    public new AgariYakuAndDoraResultCompressed Compress()
    {
        var baseCompressed = base.Compress();
        return new AgariYakuAndDoraResultCompressed
        {
            Base = baseCompressed,
            Dora = (byte)Dora,
            AkaDora = (byte)AkaDora,
            UraDora = (byte)UraDora,
            Han = (short)Han,
            Fu = (short)Fu,
            DefinitionHash = definitionHash
        };
    }

    public static AgariYakuAndDoraResult FromBase(YakuResult baseResult, int dora, int akaDora, int uraDora)
    {
        if (baseResult == null) throw new ArgumentNullException(nameof(baseResult));
        var result = new AgariYakuAndDoraResult();
        result.ImportFromBase(baseResult);
        result.Dora = dora;
        result.AkaDora = akaDora;
        result.UraDora = uraDora;
        return result;
    }

    internal void ImportFromBase(YakuResult source)
    {
        IsMenzen = source.IsMenzen;
        SelfWind = source.SelfWind;
        RoundWind = source.RoundWind;

        MenzenTsumo = source.MenzenTsumo;
        Riichi = source.Riichi;
        Ippatsu = source.Ippatsu;
        Tanyao = source.Tanyao;
        Pinfu = source.Pinfu;
        Iipeikou = source.Iipeikou;
        YakuhaiHaku = source.YakuhaiHaku;
        YakuhaiHatsu = source.YakuhaiHatsu;
        YakuhaiChun = source.YakuhaiChun;
        YakuhaiSelfWind = source.YakuhaiSelfWind;
        YakuhaiRoundWind = source.YakuhaiRoundWind;
        Chankan = source.Chankan;
        RinshanKaihou = source.RinshanKaihou;
        Haitei = source.Haitei;
        Houtei = source.Houtei;

        DoubleRiichi = source.DoubleRiichi;
        Chiitoitsu = source.Chiitoitsu;
        Toitoi = source.Toitoi;
        Sanankou = source.Sanankou;
        SanshokuDoukou = source.SanshokuDoukou;
        SanshokuDoujun = source.SanshokuDoujun;
        Honroutou = source.Honroutou;
        Ittsuu = source.Ittsuu;
        Chanta = source.Chanta;
        Shousangen = source.Shousangen;
        Sankantsu = source.Sankantsu;

        Honitsu = source.Honitsu;
        Junchan = source.Junchan;
        Ryanpeikou = source.Ryanpeikou;
        NagashiMangan = source.NagashiMangan;
        Chinitsu = source.Chinitsu;

        Tenhou = source.Tenhou;
        Chiihou = source.Chiihou;
        Renhou = source.Renhou;
        Ryuuiisou = source.Ryuuiisou;
        Daisangen = source.Daisangen;
        Suuankou = source.Suuankou;
        Chinroutou = source.Chinroutou;
        KokushiMusou = source.KokushiMusou;
        ChuurenPoutou = source.ChuurenPoutou;
        Tsuiisou = source.Tsuiisou;
        Shousuushii = source.Shousuushii;
        Suukantsu = source.Suukantsu;

        SuuankouTanki = source.SuuankouTanki;
        Daisuushii = source.Daisuushii;
        JunseiChuuren = source.JunseiChuuren;
        Kokushi13 = source.Kokushi13;
    }

    private static int ValidateBonus(int value, string propertyName)
    {
        if (value < 0 || value > MaxBonusCount)
            throw new ArgumentOutOfRangeException(propertyName, value, $"{propertyName} 需要在 0~{MaxBonusCount} 之间。");
        return value;
    }

    private static uint ComputeDefinitionHash()
    {
        const uint seed = 2166136261;
        const uint prime = 16777619;
        uint hash = seed;
        foreach (var def in yakuDefinitions)
        {
            foreach (var ch in def.Name)
            {
                hash ^= ch;
                hash *= prime;
            }
            hash ^= (uint)def.MenzenHan;
            hash *= prime;
            hash ^= (uint)def.OpenHan;
            hash *= prime;
        }
        return hash;
    }

    private readonly struct YakuDefinition
    {
        public readonly string Name;
        public readonly Func<AgariYakuAndDoraResult, bool> IsActive;
        public readonly int MenzenHan;
        public readonly int OpenHan;

        public YakuDefinition(string name, Func<AgariYakuAndDoraResult, bool> isActive, int menzenHan, int openHan)
        {
            Name = name;
            IsActive = isActive;
            MenzenHan = menzenHan;
            OpenHan = openHan;
        }
    }
}
