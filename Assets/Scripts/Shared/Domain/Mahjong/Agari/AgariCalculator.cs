// AgariCalculator.cs
//
// C# port of EndlessCheng's Go port of 山岡忠夫's Java implementation of his
// agari algorithm.
//
// Source:
// * Go: https://github.com/EndlessCheng/mahjong-helper/blob/master/util/agari.go
// * Java: http://hp.vector.co.jp/authors/VA046927/mjscore/AgariIndex.java
// * Algorithm: http://hp.vector.co.jp/authors/VA046927/mjscore/mjalgorism.html

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEngine.InputSystem.Interactions;
using UnityEngine;

// 用于提前返回的异常类
internal class ReturnEarlyException : Exception
{
    public Agari Result { get; }
    public ReturnEarlyException(Agari result) => Result = result;
}


public class Div
{
    public byte PairIndex;
    public List<byte> KotsuIndices = new();
    public List<byte> ShuntsuIndices = new();
    public bool HasChitoi;
    public bool HasChuuren;
    public bool HasIttsuu;
    public bool HasRyanpeikou;
    public bool HasIpeikou;

    public static Div FromUInt32(uint v)
    {
        var div = new Div();
        div.PairIndex = (byte)((v >> 6) & 0b1111);

        int kotsuCount = (int)(v & 0b111);
        for (int i = 0; i < kotsuCount; i++)
            div.KotsuIndices.Add((byte)((v >> (10 + i * 4)) & 0b1111));

        int shuntsuCount = (int)((v >> 3) & 0b111);
        for (int i = kotsuCount; i < kotsuCount + shuntsuCount; i++)
            div.ShuntsuIndices.Add((byte)((v >> (10 + i * 4)) & 0b1111));

        div.HasChitoi = ((v >> 26) & 0b1) == 1;
        div.HasChuuren = ((v >> 27) & 0b1) == 1;
        div.HasIttsuu = ((v >> 28) & 0b1) == 1;
        div.HasRyanpeikou = ((v >> 29) & 0b1) == 1;
        div.HasIpeikou = ((v >> 30) & 0b1) == 1;

        return div;
    }
}


public class AgariCalculator
{
    public Tehai Tehai { get; set; } = new();
    public Tile WinningTile { get; set; }
    public bool IsRon { get; set; }
    public Tile Bakaze { get; set; }
    public Tile Jikaze { get; set; }
    public bool IsMenzen { get; set; } = true;
    public List<FuuroPon> Pons { get; set; } = new();
    public List<FuuroChi> Chis { get; set; } = new();
    public List<FuuroAnkan> Ankans { get; set; } = new();
    public List<FuuroKan> Minkans { get; set; } = new();

    public YakuResult yaku = new();

    public AgariCalculator(Tehai tehai, Tile winningTile, bool isRon)
    {
        this.Tehai = tehai;
        this.WinningTile = winningTile;
        IsRon = isRon;
    }

    public AgariCalculator(Tehai tehai, Tile winningTile, bool isRon,
    Tile bakaze, Tile jikaze, bool isMenzen,
    List<FuuroPon> pons, List<FuuroChi> chis, List<FuuroAnkan> ankans, List<FuuroKan> minkans)
    {
        this.Tehai = tehai;
        this.WinningTile = winningTile;
        IsRon = isRon;
        Bakaze = bakaze;
        Jikaze = jikaze;
        IsMenzen = isMenzen;
        Pons = pons;
        Chis = chis;
        Ankans = ankans;
        Minkans = minkans;
        yaku.IsMenzen = isMenzen;
        yaku.SelfWind = jikaze.To34Index() - 27;
        yaku.RoundWind = bakaze.To34Index() - 27;
    }
    public static bool CheckAnkanAfterRiichi(Tehai tehai, Tile tile, byte len_div3, bool strict = false)
    {
        // UnityEngine.Debug.Log(tehai);
        var tehai_34 = tehai.To34Index();
        int tile34 = tile.To34Index();
        if (tehai_34[tile34] != 4) return false;
        if (tile.IsJihai()) return true;
        // UnityEngine.Debug.Log($"{tile}, {tile.IsJihai()}");

        var beforeTsumo = tehai_34.Clone();
        beforeTsumo[tile34] -= 1;

        for (int t = 0; t < 34; t++)
        {
            if (beforeTsumo[t] == 4) continue;

            // 检查原始手牌的所有待牌
            var tmp = beforeTsumo.Clone();
            tmp[t] += 1;
            var shanten = new Shanten();
            if (shanten.CalculateShanten(tmp.ToTehai()) != Shanten.AGARI_STATE)
                continue;
            // UnityEngine.Debug.Log($"Matches {Tile.From34Index(t)}");
            // 不能暗杠待牌
            if (t == tile34)
                return false;

            // 检查暗杠后的手牌是否能和同样的牌
            var tehaiAfter = tehai_34.Clone();
            tehaiAfter[tile34] = 0;
            tehaiAfter[t] += 1;
            if (shanten.CalculateShanten(tehaiAfter.ToTehai()) != Shanten.AGARI_STATE)
                return false;

            if (strict)
            {
                // 严格模式：检查和牌形状是否改变
                var beforeTehai = beforeTsumo.Clone();
                beforeTehai[t] += 1;
                var afterTehai = tehai_34.Clone();
                afterTehai[tile34] = 0;
                afterTehai[t] += 1;

                var (_, beforeKey) = GetTile14AndKey(new Tehai(beforeTehai.ToTiles()));
                var (_, afterKey) = GetTile14AndKey(new Tehai(afterTehai.ToTiles()));
                // UnityEngine.Debug.Log($"BEFORE {beforeKey}");
                // UnityEngine.Debug.Log($"AFTER {afterKey}"); 
                // UnityEngine.Debug.Log($"BEFORE {Tehai.From34Index(beforeTehai.Counts)}");
                // UnityEngine.Debug.Log($"AFTER {Tehai.From34Index(afterTehai.Counts)}");
                // Compare if the number of hand divisions are equal before and
                // after ankan, which indicates the shapes of tenpai and agari
                // will not change after ankan. This is implemented by inserting
                // the waited tile to both of them.
                // 补充解释：改变牌形是指固定了刻子为刻子，导致部分拆分刻子形成的div被删除。
                // 比如 2223555s，听134s，和4s有多种拆法：22+234+555,222+345+55，杠了之后只有：22+234+5555。
                // 这里也提示了：AgariTable有完整的所有情况，不仅仅是14手牌，3N+2全包含了。
                var beforeDivs = AgariTableLoader.AgariTable.GetValueOrDefault(beforeKey);
                var afterDivs = AgariTableLoader.AgariTable.GetValueOrDefault(afterKey);

                if (beforeDivs == null || afterDivs == null || beforeDivs.Count != afterDivs.Count)
                    return false;
            }
        }

        return true;
    }

    public bool HasYaku()
    {
        return SearchYakusImpl(true) != null;
    }

    private Agari SearchYakusImpl(bool returnIfAny)
    {
        // 国士无双特殊处理
        if (IsMenzen && Shanten.CalcKokushi(Tehai.To34Counts()) == -1)
        {
            var shanten = new Shanten();
            var yaokyuuCount = shanten.CalculateKokushiNumbers((Tehai - WinningTile).To34Counts());
            if (yaokyuuCount == 13)
            {
                yaku.Kokushi13 = true;
                return Agari.Yakuman(2);
            }
            else
            {
                yaku.KokushiMusou = true;
                return Agari.Yakuman(1);
            }
        }

        var (tile14, key) = GetTile14AndKey();
        if (!AgariTableLoader.AgariTable.TryGetValue(key, out var divs))
            return null;

        if (returnIfAny)
        {
            return divs
                .Select(div => new DivWorker(this, tile14, div, yaku))
                .Select(worker => worker.SearchYakus(true))
                .FirstOrDefault(result => result != null);
        }

        return divs
            .Select(div => new DivWorker(this, tile14, div, yaku))
            .Select(worker => worker.SearchYakus(false))
            .Where(result => result != null)
            .DefaultIfEmpty()
            .Max();
    }
    public static List<Tile> CalculateWaits(Tehai tehai)
    {
        var waits = new List<Tile>();
        var tehai34 = tehai.To34Index();
        for (int t = 0; t < 34; t++)
        {
            if (tehai34[t] == 4) continue;

            var tmp = new Tehai_34(tehai.GetTiles());
            tmp[t]++;
            var tile = Tile.From34Index(t);
            var calc = new AgariCalculator(new Tehai(tmp.ToTiles()), tile, false);
            if (calc.SearchYakus() != null)
                waits.Add(tile);
        }
        return waits;
    }

    public static List<Tile> CalculateWaitsYakuNashiOK(Tehai tehai)
    {
        var waits = new List<Tile>();
        var counts = tehai.To34Index();

        for (int t = 0; t < 34; t++)
        {
            if (counts[t] == 4)
            {
                continue;
            }

            counts[t]++;
            if (IsAgariShapeWithoutYaku(counts.Counts))
            {
                waits.Add(Tile.From34Index(t));
            }
            counts[t]--;
        }

        return waits;
    }

    private static bool IsAgariShapeWithoutYaku(int[] counts)
    {
        if (counts == null)
        {
            return false;
        }

        int total = 0;
        for (int i = 0; i < counts.Length; i++)
        {
            total += counts[i];
        }

        if (total != 14)
        {
            return false;
        }

        if (Shanten.CalcKokushi(counts) == Shanten.AGARI_STATE)
        {
            return true;
        }

        var tehai = Tehai.From34Index(counts);
        var (_, key) = GetTile14AndKey(tehai);
        return AgariTableLoader.AgariTable.ContainsKey(key);
    }


    public Agari SearchYakus()
    {
        return SearchYakusImpl(false);
    }

    public Agari CalculateAgari(int additionalHans, int doras)
    {
        var agari = SearchYakus();
        if (agari != null)
        {
            return agari.Type == AgariType.Normal
                ? Agari.Normal(agari.Fu, agari.Han + additionalHans + doras)
                : agari;
        }

        if (additionalHans == 0) return null;

        if (additionalHans + doras >= 5)
            return Agari.Normal(0, additionalHans + doras);

        var (tile14, key) = GetTile14AndKey();
        if (!AgariTableLoader.AgariTable.TryGetValue(key, out var divs))
            return null;

        int fu = divs
            .Select(div => new DivWorker(this, tile14, div, yaku))
            .Select(worker => worker.CalcFu(false))
            .Max();

        return Agari.Normal(fu, additionalHans + doras);
    }

    public static (int[] tile14, uint key) GetTile14AndKey(Tehai tehai)
    {
        var tile14 = new int[14];
        var counts = tehai.To34Counts();
        int tile14Idx = 0;
        uint key = 0;
        int bitIdx = -1;
        bool prevInHand = false;

        // 处理数牌
        for (int kind = 0; kind < 3; kind++)
        {
            for (int num = 0; num < 9; num++)
            {
                int tileId = kind * 9 + num;
                int count = counts[tileId];
                if (count > 0)
                {
                    prevInHand = true;
                    tile14[tile14Idx++] = tileId;
                    bitIdx++;

                    switch (count)
                    {
                        case 2:
                            key |= 0b11U << bitIdx;
                            bitIdx += 2;
                            break;
                        case 3:
                            key |= 0b1111U << bitIdx;
                            bitIdx += 4;
                            break;
                        case 4:
                            key |= 0b11_1111U << bitIdx;
                            bitIdx += 6;
                            break;
                    }
                }
                else if (prevInHand)
                {
                    prevInHand = false;
                    key |= 0b1U << bitIdx;
                    bitIdx++;
                }
            }
            if (prevInHand)
            {
                prevInHand = false;
                key |= 0b1U << bitIdx;
                bitIdx++;
            }
        }

        // 处理字牌
        for (int tileId = 27; tileId < 34; tileId++)
        {
            int count = counts[tileId];
            if (count > 0)
            {
                tile14[tile14Idx++] = tileId;
                bitIdx++;

                switch (count)
                {
                    case 2:
                        key |= 0b11U << bitIdx;
                        bitIdx += 2;
                        break;
                    case 3:
                        key |= 0b1111U << bitIdx;
                        bitIdx += 4;
                        break;
                    case 4:
                        key |= 0b11_1111U << bitIdx;
                        bitIdx += 6;
                        break;
                }
                key |= 0b1U << bitIdx;
                bitIdx++;
            }
        }
        return (tile14, key);
    }
    private (int[] tile14, uint key) GetTile14AndKey()
    {
        return GetTile14AndKey(this.Tehai);
    }

    private Agari CalcKokushi()
    {
        var counts = Tehai.To34Counts();
        counts[WinningTile.To34Index()]++;

        int yaokyuuCount = 0;
        bool hasPair = false;
        for (int i = 0; i < 34; i++)
        {
            var tile = Tile.From34Index(i);
            if (!tile.IsYaokyuu()) continue;

            if (counts[i] >= 1) yaokyuuCount++;
            if (counts[i] >= 2) hasPair = true;
        }

        // 用于提前返回的异常类

        return yaokyuuCount == 13 && hasPair ? Agari.Yakuman(1) : null;
    }
}

public class DivWorker
{
    private readonly AgariCalculator calc;
    private readonly int[] tile14;
    private readonly Div div;
    private readonly Tile pairTile;
    private readonly List<Menzen> menzenKotsu;
    private readonly List<Menzen> menzenShuntsu;
    private readonly bool winningTileMakesMinkou;

    public YakuResult yaku;

    public DivWorker(AgariCalculator calc, int[] tile14, Div div, YakuResult yaku)
    {
        this.calc = calc;
        this.tile14 = tile14;
        this.div = div;
        this.yaku = yaku;
        this.pairTile = Tile.From34Index(tile14[div.PairIndex]);
        this.menzenKotsu = div.KotsuIndices.Select(i => Menzen.FromKotsu(Tile.From34Index(i))).ToList();
        this.menzenShuntsu = div.ShuntsuIndices.Select(i => Menzen.FromShuntsu(Tile.From34Index(i))).ToList();
        this.winningTileMakesMinkou = CalcWinningTileMakesMinkou();
    }

    private bool CalcWinningTileMakesMinkou()
    {
        if (!calc.IsRon) return false;
        if (!menzenKotsu.Any(k => k.Tiles.First().To34Index() == calc.WinningTile.To34Index())) return false;

        int tile34 = calc.WinningTile.To34Index();
        if (tile34 >= 27) return true; // 字牌

        int kind = tile34 / 9;
        int num = tile34 % 9;
        int low = kind * 9 + Math.Max(0, num - 2);
        int high = kind * 9 + Math.Min(6, num);

        for (int t = low; t <= high; t++)
        {
            if (menzenShuntsu.Any(s => s.Tiles.Any(f => f.To34Index() == tile34)))
                return false;
        }
        return true;
    }

    public int CalcFu(bool hasPinfu)
    {
        if (div.HasChitoi) return 25;

        int fu = 20;

        foreach (var t in menzenKotsu)
        {
            int t34 = t[0].To34Index();
            bool isMinkou = winningTileMakesMinkou && t34 == calc.WinningTile.To34Index();
            bool isYao = t[0].IsYaokyuu();
            fu += (isMinkou, isYao) switch
            {
                (false, true) => 8,
                (false, false) or (true, true) => 4,
                (true, false) => 2,
                // _ => 0
            };
        }

        foreach (var t in calc.Pons)
            fu += t.IsYaokyuu() ? 4 : 2;

        foreach (var t in calc.Ankans)
            fu += t.IsYaokyuu() ? 32 : 16;

        foreach (var t in calc.Minkans)
            fu += t.IsYaokyuu() ? 16 : 8;

        if (IsDragonOrWind(pairTile))
            fu += 2;

        if (fu == 20)
        {
            if (!calc.IsMenzen) return 30;
            if (hasPinfu)
            {
                if (calc.IsRon) return 30;
                return 20;
            }
            return calc.IsRon ? 40 : 30;
        }

        if (!calc.IsRon) fu += 2;
        else if (calc.IsMenzen) fu += 10;

        if (!winningTileMakesMinkou)
        {
            if (pairTile.Equals(calc.WinningTile))
                fu += 2;
            else if (IsKanchanOrPenchan(calc.WinningTile))
                fu += 2;
        }

        return ((fu + 9) / 10) * 10;
    }

    private bool IsDragonOrWind(Tile tile)
    {
        return tile.Equals(calc.Bakaze) || tile.Equals(calc.Jikaze) || (tile.To34Index() >= 27 && tile.To34Index() <= 33);
    }

    private bool IsKanchanOrPenchan(Tile tile)
    {
        foreach (var s in menzenShuntsu)
        {
            int s34 = s[0].To34Index();
            int tile34 = tile.To34Index();
            if (s34 + 1 == tile34) return true; // kanchan
            if (s34 % 9 == 0 && s34 + 2 == tile34) return true; // penchan low
            if (s34 % 9 == 6 && s34 == tile34) return true; // penchan high
        }
        return false;
    }

    public Agari SearchYakus(bool returnIfAny)
    {
        int han = 0;
        int yakuman = 0;

        bool hasPinfu = menzenShuntsu.Count == 4
            && !IsDragonOrWind(pairTile)
            && menzenShuntsu.Any(s =>
            {
                int s34 = s[0].To34Index();
                int num = s34 % 9 + 1;
                int win34 = calc.WinningTile.To34Index();
                return (num <= 6 && s34 == win34) || (num >= 2 && s34 + 2 == win34);
            });

        yaku.Pinfu = hasPinfu;

        void CheckEarlyReturn()
        {
            if (returnIfAny && (han > 0 || yakuman > 0))
            {
                if (yakuman > 0)
                    throw new ReturnEarlyException(Agari.Yakuman(yakuman));
                else
                    throw new ReturnEarlyException(Agari.Normal(0, han));
            }
        }

        try
        {
            if (hasPinfu) { han += 1; CheckEarlyReturn(); }
            if (div.HasChitoi) { han += 2; CheckEarlyReturn(); }
            if (div.HasRyanpeikou) { han += 3; CheckEarlyReturn(); }
            if (div.HasChuuren)
            {
                yakuman += 1;
                yaku.ChuurenPoutou = true;
                var tenpaiTehai = calc.Tehai - calc.WinningTile;
                bool isJunsei = Enumerable.SequenceEqual(tenpaiTehai.To34Counts(),
                 new Tehai("1112345678999m").To34Counts()) || Enumerable.SequenceEqual(tenpaiTehai.To34Counts(),
                 new Tehai("1112345678999p").To34Counts()) || Enumerable.SequenceEqual(tenpaiTehai.To34Counts(),
                 new Tehai("1112345678999s").To34Counts());
                if (isJunsei)
                {
                    yakuman += 1;
                    yaku.JunseiChuuren = true;
                    yaku.ChuurenPoutou = false;
                }
                CheckEarlyReturn();
            }

            yaku.Chiitoitsu = div.HasChitoi;
            yaku.Ryanpeikou = div.HasRyanpeikou;





            // 断幺九判断
            bool hasTanyao = div.HasChitoi
                ? tile14.Take(7).All(t =>
                {
                    var tile = Tile.From34Index(t);
                    return tile.IsShuupai() && !tile.IsYaokyuu();
                })
                : (menzenShuntsu.Select(x => x.Head()).Union(calc.Chis.Select(x => x.Head())).All(t =>
                {
                    int num = t.Number;
                    return num > 1 && num < 7;
                }) && menzenKotsu
                    .Select(x => x.Head())
                    .Union(calc.Pons.Select(x => x.Head()))
                    .Union(calc.Minkans.Select(x => x.Head()))
                    .Union(calc.Ankans.Select(x => x.Head()))
                    .Append(pairTile)
                    .All(t => t.IsShuupai() && !t.IsYaokyuu()));

            if (hasTanyao)
            {
                yaku.Tanyao = true;
                han += 1;
                CheckEarlyReturn();
            }

            // 对々和判断
            bool hasToitoi = !div.HasChitoi && menzenShuntsu.Count == 0 && calc.Chis.Count == 0;
            if (hasToitoi)
            {
                yaku.Toitoi = true;
                han += 2;
                CheckEarlyReturn();
            }

            // 清一色/混一色判断
            char? isouType = null; // 
            bool hasJihai = false;
            bool isChinitsuOrHonitsu = true;

            var tilesToCheck = div.HasChitoi
                ? tile14.Take(7).Select(t => Tile.From34Index(t))
                : menzenKotsu.Select(x => x.Head())
                    .Union(calc.Pons.Select(x => x.Head()))
                    .Union(calc.Minkans.Select(x => x.Head()))
                    .Union(calc.Ankans.Select(x => x.Head()))
                    .Union(menzenShuntsu.Select(x => x.Head()))
                    .Union(calc.Chis.Select(x => x.Head()))
                    .Append(pairTile);

            foreach (var tile in tilesToCheck)
            {
                if (tile.IsJihai())
                {
                    hasJihai = true;
                    continue;
                }

                if (isouType == null)
                {
                    isouType = tile.Type;
                }
                else if (isouType != tile.Type)
                {
                    isChinitsuOrHonitsu = false;
                    break;
                }
            }

            if (isouType == null)
            {
                yaku.Tsuiisou = true;
                yakuman += 1; CheckEarlyReturn();
            } // 字一色
            else if (isChinitsuOrHonitsu)
            {
                if (hasJihai)
                {
                    yaku.Honitsu = true;
                }
                else
                {
                    yaku.Chinitsu = true;
                }
                han += hasJihai ? 2 : 5;
                if (calc.IsMenzen) han += 1;
                CheckEarlyReturn();
            }

            if (!div.HasChitoi)
            {
                // 一盃口判断
                if (div.HasIpeikou)
                {
                    yaku.Iipeikou = true;
                    han += 1;
                    CheckEarlyReturn();
                }
                else if (calc.Ankans.Count > 0 && calc.IsMenzen && menzenShuntsu.Count >= 2)
                {
                    /// 如果全门清，并且没有暗杠，一定在div中判断过了；
                    /// 如果有至少一门杠子，根据AgariTebleLoaderTester.cs数据结果，div中并不会给出一杯口的结果。
                    /// 因为 DIV并不能保证门清，所以不能给出一杯口的判断。
                    /// 这里是对门清的牌形的补充判断。而且排除了没有暗杠的（计算过了），排除了顺子不够的（不可能一杯口）。
                    var shuntsuMarks = new int[3];
                    bool hasIpeikou = menzenShuntsu.Any(t =>
                    {
                        int kind = t.To34Index() / 9;
                        int num = t.To34Index() % 9;
                        ref int mark = ref shuntsuMarks[kind];
                        if ((mark & (1 << num)) != 0) return true;
                        mark |= 1 << num;
                        return false;
                    });
                    if (hasIpeikou)
                    {
                        yaku.Iipeikou = true;
                        han += 1;
                        CheckEarlyReturn();
                    }
                }

                // 一気通貫判断
                if (calc.IsMenzen && div.HasIttsuu) { yaku.Ittsuu = true; han += 2; CheckEarlyReturn(); }
                // else if (div.HasIttsuu)
                // {
                    // TODO ： 我认为不需要判断Chis.count了。只要有div.HasIttsuu，就只需要判断是否门清了。
                    else if (calc.Chis.Count == 0 && div.HasIttsuu) {
                    yaku.Ittsuu = true;
                    han += 1;
                    CheckEarlyReturn();
                }
                else if (menzenShuntsu.Count + calc.Chis.Count >= 3)
                {
                    var kinds = new int[3];
                    foreach (var s in menzenShuntsu.Select(x => x.Head()).Concat(calc.Chis.Select(x => x.Head())))
                    {
                        int kind = s.To34Index() / 9;
                        int num = s.To34Index() % 9;
                        switch (num)
                        {
                            case 0: kinds[kind] |= 0b001; break;
                            case 3: kinds[kind] |= 0b010; break;
                            case 6: kinds[kind] |= 0b100; break;
                        }
                    }
                    if (kinds.Any(k => k == 0b111)) { yaku.Ittsuu = true; han += 1; CheckEarlyReturn(); }
                }

                // 三色同顺/三色同刻判断
                var sCounter = new int[9];
                foreach (var s in menzenShuntsu.Select(x => x.Head()).Concat(calc.Chis.Select(x => x.Head())))
                {
                    int kind = s.To34Index() / 9;
                    int num = s.To34Index() % 9;
                    sCounter[num] |= 1 << kind;
                }
                if (sCounter.Any(sc => (sc & 0b111) == 0b111))
                {
                    yaku.SanshokuDoujun = true;
                    han += calc.IsMenzen ? 2 : 1;
                    CheckEarlyReturn();
                }
                else
                {
                    var kCounter = new int[9];
                    foreach (var k in menzenKotsu.Select(x => x.Head())
                        .Concat(calc.Pons.Select(x => x.Head()))
                        .Concat(calc.Minkans.Select(x => x.Head()))
                        .Concat(calc.Ankans.Select(x => x.Head())))
                    {
                        int kind = k.To34Index() / 9;
                        if (kind < 3)
                        {
                            int num = k.To34Index() % 9;
                            kCounter[num] |= 1 << kind;
                        }
                    }
                    if (kCounter.Any(kc => (kc & 0b111) == 0b111))
                    {
                        yaku.SanshokuDoukou = true;
                        han += 2;
                        CheckEarlyReturn();
                    }
                }

                // 三暗刻/四暗刻判断
                int ankousCount = calc.Ankans.Count + menzenKotsu.Count - (winningTileMakesMinkou ? 1 : 0);
                switch (ankousCount)
                {
                    case 4:
                        if (calc.WinningTile == pairTile)
                        {
                            yakuman += 2;
                            yaku.SuuankouTanki = true;
                            CheckEarlyReturn();
                        }
                        else
                        {
                            yaku.Suuankou = true;
                            yakuman += 1;
                            CheckEarlyReturn();
                        }
                        break;
                    case 3:
                        yaku.Sanankou = true;
                        han += 2;
                        CheckEarlyReturn();
                        break;
                }

                // 三槓子/四槓子判断
                int kansCount = calc.Ankans.Count + calc.Minkans.Count;
                switch (kansCount)
                {
                    case 4: yaku.Suukantsu = true; yakuman += 1; CheckEarlyReturn(); break;
                    case 3: yaku.Sankantsu = true; han += 2; CheckEarlyReturn(); break;
                }

                // 緑一色判断
                bool hasRyuisou = menzenKotsu.Select(x => x.Head())
                    .Concat(calc.Pons.Select(x => x.Head()))
                    .Concat(calc.Minkans.Select(x => x.Head()))
                    .Concat(calc.Ankans.Select(x => x.Head()))
                    .Append(pairTile)
                    .All(k => k.IsShuupai() && k.Type == 's' && (k.To34Index() % 9 == 1 || k.To34Index() % 9 == 2 || k.To34Index() % 9 == 3 || k.To34Index() % 9 == 4 || k.To34Index() % 9 == 5))
                    && menzenShuntsu.Select(x => x.Head())
                        .Concat(calc.Chis.Select(x => x.Head()))
                        .All(t => t.To34Index() == Tile.FromString("2s").To34Index());
                if (hasRyuisou) { yaku.Ryuuiisou = true; yakuman += 1; CheckEarlyReturn(); }

                if (!hasTanyao)
                {
                    // 役牌判断
                    var hasJihaiFlags = new bool[7];
                    foreach (var k in menzenKotsu.Select(x => x.Head())
                        .Concat(calc.Pons.Select(x => x.Head()))
                        .Concat(calc.Minkans.Select(x => x.Head()))
                        .Concat(calc.Ankans.Select(x => x.Head())))
                    {
                        if (k.IsJihai())
                            hasJihaiFlags[k.To34Index() - 27] = true;
                    }

                    // 场风/自风判断
                    if (hasJihaiFlags[calc.Bakaze.To34Index() - 27]) { yaku.YakuhaiRoundWind = true; han += 1; CheckEarlyReturn(); }
                    if (hasJihaiFlags[calc.Jikaze.To34Index() - 27]) { yaku.YakuhaiSelfWind = true; han += 1; CheckEarlyReturn(); }

                    // 三元牌判断
                    int saneins = Enumerable.Range(4, 3).Count(i => hasJihaiFlags[i]);
                    if (saneins > 0)
                    {
                        han += saneins;
                        if (hasJihaiFlags[4])
                            yaku.YakuhaiHaku = true;
                        if (hasJihaiFlags[5])
                            yaku.YakuhaiHatsu = true;
                        if (hasJihaiFlags[6])
                            yaku.YakuhaiChun = true;
                        CheckEarlyReturn();
                        if (saneins == 3)
                        {
                            yaku.Daisangen = true;
                            yakuman += 1;
                            CheckEarlyReturn();
                        }
                        else if (saneins == 2 && pairTile.IsDragon())
                        {
                            yaku.Shousangen = true;
                            han += 2;
                            CheckEarlyReturn();
                        }
                    }

                    // 四喜判断
                    int winds = Enumerable.Range(0, 4).Count(i => hasJihaiFlags[i]);
                    if (winds == 4) {
                        yaku.Daisuushii = true;
                         yakuman += 2;
                          CheckEarlyReturn(); }
                    else if (winds == 3 && pairTile.IsWind()) {
                        yaku.Shousuushii = true;
                         yakuman += 1;
                        CheckEarlyReturn(); }
                }
            }

            if (!hasTanyao)
            {
                // 混老頭/清老頭/純全帯幺九/混全帯幺九判断
                bool hasJihaiFlag = false;
                bool isJunchanOrChantaOrChinroutouOrHonroutou = div.HasChitoi
                    ? tile14.Take(7).All(t => Tile.From34Index(t).IsYaokyuu())
                    : menzenKotsu.Select(x => x.Head())
                        .Concat(calc.Pons.Select(x => x.Head()))
                        .Concat(calc.Minkans.Select(x => x.Head()))
                        .Concat(calc.Ankans.Select(x => x.Head()))
                        .Append(pairTile)
                        .All(k =>
                        {
                            if (k.IsJihai())
                            {
                                hasJihaiFlag = true;
                                return true;
                            }
                            int num = k.To34Index() % 9;
                            return num == 0 || num == 8;
                        });

                if (isJunchanOrChantaOrChinroutouOrHonroutou)
                {
                    if (div.HasChitoi || hasToitoi)
                    {
                        if (hasJihaiFlag)
                        {
                            yaku.Honroutou = true;
                            han += 2; CheckEarlyReturn();
                        } // 混老頭
                        else
                        {
                            yaku.Chinroutou = true;
                            yakuman += 1;
                            CheckEarlyReturn();
                        } // 清老頭
                    }
                    else
                    {
                        bool isJunchanOrChanta = menzenShuntsu.Select(x => x.Head())
                            .Concat(calc.Chis.Select(x => x.Head()))
                            .All(t =>
                        {
                            int num = t.To34Index() % 9;
                            return num == 0 || num == 6;
                        });
                        if (isJunchanOrChanta)
                        {
                            if (hasJihaiFlag)
                            {
                                yaku.Chanta = true;
                            }
                            else
                            {
                                yaku.Junchan = true;
                            }
                            han += hasJihaiFlag ? 1 : 2;
                            if (calc.IsMenzen) han += 1;
                            CheckEarlyReturn();
                        }
                    }
                }
            }
        }
        catch (ReturnEarlyException ex)
        {
            return ex.Result;
        }

        if (yakuman > 0)
            return Agari.Yakuman(yakuman);
        else if (han > 0)
            return Agari.Normal(returnIfAny || han >= 5 ? 0 : CalcFu(hasPinfu), han);
        else
            return null;
    }
}
