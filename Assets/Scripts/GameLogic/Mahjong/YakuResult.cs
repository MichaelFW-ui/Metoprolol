public class YakuResult
{
    // 是否门前清（用于判断门前役是否成立）
    public bool IsMenzen { get; set; }

    // 自风（0=东, 1=南, 2=西, 3=北）
    public int SelfWind { get; set; }

    // 场风（0=东, 1=南, 2=西, 3=北）
    public int RoundWind { get; set; }

    // 1飜役（鳴き不可或鳴き降番）
    public bool MenzenTsumo { get; set; }     // 門前自摸（门前限定）
    public bool Riichi { get; set; }          // 立直（门前限定）
    public bool Ippatsu { get; set; }         // 一発（门前限定）
    public bool Tanyao { get; set; }          // タンヤオ（鳴き可：鳴き1飜）
    public bool Pinfu { get; set; }           // 平和（门前限定）
    public bool Iipeikou { get; set; }        // 一盃口（门前限定）
    public bool YakuhaiHaku { get; set; }     // 役牌 白（鳴き1飜）
    public bool YakuhaiHatsu { get; set; }    // 役牌 發（鳴き1飜）
    public bool YakuhaiChun { get; set; }     // 役牌 中（鳴き1飜）
    public bool YakuhaiSelfWind { get; set; } // 自风牌（鳴き1飜）
    public bool YakuhaiRoundWind { get; set; }// 场风牌（鳴き1飜）
    public bool Chankan { get; set; }         // 槍槓（鳴き1飜）
    public bool RinshanKaihou { get; set; }   // 嶺上開花（鳴き1飜）
    public bool Haitei { get; set; }          // 海底撈月（鳴き1飜）
    public bool Houtei { get; set; }          // 河底撈魚（鳴き1飜）

    // 2飜役
    public bool DoubleRiichi { get; set; }    // ダブリー（门前限定）
    public bool Chiitoitsu { get; set; }      // 七対子（门前限定）
    public bool Toitoi { get; set; }          // 対々和（鳴き2飜）
    public bool Sanankou { get; set; }        // 三暗刻（鳴き2飜）
    public bool SanshokuDoukou { get; set; }  // 三色同刻（鳴き2飜）
    public bool SanshokuDoujun { get; set; }  // 三色同順（鳴き1飜）
    public bool Honroutou { get; set; }       // 混老頭（鳴き2飜）
    public bool Ittsuu { get; set; }          // 一気通貫（鳴き1飜）
    public bool Chanta { get; set; }          // チャンタ（鳴き1飜）
    public bool Shousangen { get; set; }      // 小三元（鳴き2飜）
    public bool Sankantsu { get; set; }       // 三槓子（鳴き2飜）

    // 3〜6飜役
    public bool Honitsu { get; set; }         // 混一色（鳴き2飜）
    public bool Junchan { get; set; }         // 純チャン（鳴き2飜）
    public bool Ryanpeikou { get; set; }      // 二盃口（门前限定）
    public bool NagashiMangan { get; set; }   // 流し満貫（鳴き不可；被鳴则无效）
    public bool Chinitsu { get; set; }        // 清一色（鳴き5飜）

    // 役満（以下役种不受鳴影响）
    public bool Tenhou { get; set; }          // 天和（门前限定）
    public bool Chiihou { get; set; }         // 地和（门前限定）
    public bool Renhou { get; set; }          // 人和（门前限定）
    public bool Ryuuiisou { get; set; }       // 緑一色（鳴き可）
    public bool Daisangen { get; set; }       // 大三元（鳴き可）
    public bool Suuankou { get; set; }        // 四暗刻（门前限定）
    public bool Chinroutou { get; set; }      // 清老頭（鳴き可）
    public bool KokushiMusou { get; set; }    // 国士無双（门前限定）
    public bool ChuurenPoutou { get; set; }   // 九蓮宝燈（门前限定）
    public bool Tsuiisou { get; set; }        // 字一色（鳴き可）
    public bool Shousuushii { get; set; }     // 小四喜（鳴き可）
    public bool Suukantsu { get; set; }       // 四槓子（鳴き可）

    // ダブル役満
    public bool SuuankouTanki { get; set; }   // 四暗刻単騎（门前限定）
    public bool Daisuushii { get; set; }      // 大四喜（鳴き可）
    public bool JunseiChuuren { get; set; }   // 純正九蓮宝燈（门前限定）
    public bool Kokushi13 { get; set; }       // 国士無双十三面待ち（门前限定）

    public YakuResultCompressed Compress()
{
    ulong bits = 0;

    void Set(int index, bool value)
    {
        if (value) bits |= 1UL << index;
    }

    Set(0, IsMenzen);
    Set(1, MenzenTsumo);
    Set(2, Riichi);
    Set(3, Ippatsu);
    Set(4, Tanyao);
    Set(5, Pinfu);
    Set(6, Iipeikou);
    Set(7, YakuhaiHaku);
    Set(8, YakuhaiHatsu);
    Set(9, YakuhaiChun);
    Set(10, YakuhaiSelfWind);
    Set(11, YakuhaiRoundWind);
    Set(12, Chankan);
    Set(13, RinshanKaihou);
    Set(14, Haitei);
    Set(15, Houtei);

    Set(16, DoubleRiichi);
    Set(17, Chiitoitsu);
    Set(18, Toitoi);
    Set(19, Sanankou);
    Set(20, SanshokuDoukou);
    Set(21, SanshokuDoujun);
    Set(22, Honroutou);
    Set(23, Ittsuu);
    Set(24, Chanta);
    Set(25, Shousangen);
    Set(26, Sankantsu);

    Set(27, Honitsu);
    Set(28, Junchan);
    Set(29, Ryanpeikou);
    Set(30, NagashiMangan);
    Set(31, Chinitsu);

    Set(32, Tenhou);
    Set(33, Chiihou);
    Set(34, Renhou);
    Set(35, Ryuuiisou);
    Set(36, Daisangen);
    Set(37, Suuankou);
    Set(38, Chinroutou);
    Set(39, KokushiMusou);
    Set(40, ChuurenPoutou);
    Set(41, Tsuiisou);
    Set(42, Shousuushii);
    Set(43, Suukantsu);

    Set(44, SuuankouTanki);
    Set(45, Daisuushii);
    Set(46, JunseiChuuren);
    Set(47, Kokushi13);

    return new YakuResultCompressed
    {
        Bits = bits,
        SelfWind = (byte)SelfWind,
        RoundWind = (byte)RoundWind
    };
}
}
