public struct YakuResultCompressed
{
    public ulong Bits;       // 52个布尔字段
    public byte SelfWind;    // 0~3
    public byte RoundWind;   // 0~3

    public YakuResult Decompress()
    {
        var result = new YakuResult();

        // 先解码两个int字段
        result.SelfWind = SelfWind;
        result.RoundWind = RoundWind;

        // bool解码（建议用宏或映射优化，这里手动展开）
        result.IsMenzen = GetBit(0);
        result.MenzenTsumo = GetBit(1);
        result.Riichi = GetBit(2);
        result.Ippatsu = GetBit(3);
        result.Tanyao = GetBit(4);
        result.Pinfu = GetBit(5);
        result.Iipeikou = GetBit(6);
        result.YakuhaiHaku = GetBit(7);
        result.YakuhaiHatsu = GetBit(8);
        result.YakuhaiChun = GetBit(9);
        result.YakuhaiSelfWind = GetBit(10);
        result.YakuhaiRoundWind = GetBit(11);
        result.Chankan = GetBit(12);
        result.RinshanKaihou = GetBit(13);
        result.Haitei = GetBit(14);
        result.Houtei = GetBit(15);

        result.DoubleRiichi = GetBit(16);
        result.Chiitoitsu = GetBit(17);
        result.Toitoi = GetBit(18);
        result.Sanankou = GetBit(19);
        result.SanshokuDoukou = GetBit(20);
        result.SanshokuDoujun = GetBit(21);
        result.Honroutou = GetBit(22);
        result.Ittsuu = GetBit(23);
        result.Chanta = GetBit(24);
        result.Shousangen = GetBit(25);
        result.Sankantsu = GetBit(26);

        result.Honitsu = GetBit(27);
        result.Junchan = GetBit(28);
        result.Ryanpeikou = GetBit(29);
        result.NagashiMangan = GetBit(30);
        result.Chinitsu = GetBit(31);

        result.Tenhou = GetBit(32);
        result.Chiihou = GetBit(33);
        result.Renhou = GetBit(34);
        result.Ryuuiisou = GetBit(35);
        result.Daisangen = GetBit(36);
        result.Suuankou = GetBit(37);
        result.Chinroutou = GetBit(38);
        result.KokushiMusou = GetBit(39);
        result.ChuurenPoutou = GetBit(40);
        result.Tsuiisou = GetBit(41);
        result.Shousuushii = GetBit(42);
        result.Suukantsu = GetBit(43);

        result.SuuankouTanki = GetBit(44);
        result.Daisuushii = GetBit(45);
        result.JunseiChuuren = GetBit(46);
        result.Kokushi13 = GetBit(47);

        return result;
    }

    private bool GetBit(int index) => ((Bits >> index) & 1) != 0;
    public static YakuResultCompressed Compress(YakuResult y)
    {
        ulong bits = 0;

        void Set(int index, bool value)
        {
            if (value) bits |= 1UL << index;
        }

        Set(0, y.IsMenzen);
        Set(1, y.MenzenTsumo);
        Set(2, y.Riichi);
        Set(3, y.Ippatsu);
        Set(4, y.Tanyao);
        Set(5, y.Pinfu);
        Set(6, y.Iipeikou);
        Set(7, y.YakuhaiHaku);
        Set(8, y.YakuhaiHatsu);
        Set(9, y.YakuhaiChun);
        Set(10, y.YakuhaiSelfWind);
        Set(11, y.YakuhaiRoundWind);
        Set(12, y.Chankan);
        Set(13, y.RinshanKaihou);
        Set(14, y.Haitei);
        Set(15, y.Houtei);

        Set(16, y.DoubleRiichi);
        Set(17, y.Chiitoitsu);
        Set(18, y.Toitoi);
        Set(19, y.Sanankou);
        Set(20, y.SanshokuDoukou);
        Set(21, y.SanshokuDoujun);
        Set(22, y.Honroutou);
        Set(23, y.Ittsuu);
        Set(24, y.Chanta);
        Set(25, y.Shousangen);
        Set(26, y.Sankantsu);

        Set(27, y.Honitsu);
        Set(28, y.Junchan);
        Set(29, y.Ryanpeikou);
        Set(30, y.NagashiMangan);
        Set(31, y.Chinitsu);

        Set(32, y.Tenhou);
        Set(33, y.Chiihou);
        Set(34, y.Renhou);
        Set(35, y.Ryuuiisou);
        Set(36, y.Daisangen);
        Set(37, y.Suuankou);
        Set(38, y.Chinroutou);
        Set(39, y.KokushiMusou);
        Set(40, y.ChuurenPoutou);
        Set(41, y.Tsuiisou);
        Set(42, y.Shousuushii);
        Set(43, y.Suukantsu);

        Set(44, y.SuuankouTanki);
        Set(45, y.Daisuushii);
        Set(46, y.JunseiChuuren);
        Set(47, y.Kokushi13);

        return new YakuResultCompressed
        {
            Bits = bits,
            SelfWind = (byte)y.SelfWind,
            RoundWind = (byte)y.RoundWind
        };
    }

}
