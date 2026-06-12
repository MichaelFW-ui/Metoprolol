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
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;



// Updated implementation for Point
public struct AgariPoint
{
    public int Ron;
    public int TsumoOya;
    public int TsumoKo;


    public static AgariPoint Calc(bool isOya, int fu, int han)
    {
        if (IsMangan(fu, han))
        {
            return Limit(isOya, 12000, 4000, 8000, 2000, 4000);
        }

        (int ron, int tsumoKo, int tsumoOya) = isOya switch
        {
            true => (fu, han) switch
            {
                (20, 2) or (40, 1) => (2000, 700, 0),
                (20, 3) or (40, 2) or (80, 1) => (3900, 1300, 0),
                (20, 4) or (40, 3) or (80, 2) => (7700, 2600, 0),
                (25, 2) or (50, 1) => (2400, 800, 0),
                (25, 3) or (50, 2) or (100, 1) => (4800, 1600, 0),
                (25, 4) or (50, 3) or (100, 2) => (9600, 3200, 0),
                (30, 1) => (1500, 500, 0),
                (30, 2) or (60, 1) => (2900, 1000, 0),
                (30, 3) or (60, 2) => (5800, 2000, 0),
                (30, 4) or (60, 3) => (11600, 3900, 0),
                (70, 1) => (3400, 1200, 0),
                (70, 2) => (6800, 2300, 0),
                (90, 1) => (4400, 1500, 0),
                (90, 2) => (8700, 2900, 0),
                (110, 1) => (5300, 1800, 0),
                (110, 2) => (10600, 3600, 0),
                (_, >= 13) => (48000, 16000, 0),
                (_, >= 11 and <= 12) => (36000, 12000, 0),
                (_, >= 8 and <= 10) => (24000, 8000, 0),
                (_, >= 6 and <= 7) => (18000, 6000, 0),
                (_, >= 5) => (12000, 4000, 0),
                _ => throw new ArgumentException($"Invalid combination: fu={fu}, han={han}")
            },
            false => (fu, han) switch
            {
                (20, 2) or (40, 1) => (1300, 400, 700),
                (20, 3) or (40, 2) or (80, 1) => (2600, 700, 1300),
                (20, 4) or (40, 3) or (80, 2) => (5200, 1300, 2600),
                (25, 2) or (50, 1) => (1600, 400, 800),
                (25, 3) or (50, 2) or (100, 1) => (3200, 800, 1600),
                (25, 4) or (50, 3) or (100, 2) => (6400, 1600, 3200),
                (30, 1) => (1000, 300, 500),
                (30, 2) or (60, 1) => (2000, 500, 1000),
                (30, 3) or (60, 2) => (3900, 1000, 2000),
                (30, 4) or (60, 3) => (7700, 2000, 3900),
                (70, 1) => (2300, 600, 1200),
                (70, 2) => (4500, 1200, 2300),
                (90, 1) => (2900, 800, 1500),
                (90, 2) => (5800, 1500, 2900),
                (110, 1) => (3600, 900, 1800),
                (110, 2) => (7100, 1800, 3600),
                (_, >= 13) => (32000, 8000, 16000),
                (_, >= 11 and <= 12) => (24000, 6000, 12000),
                (_, >= 8 and <= 10) => (16000, 4000, 8000),
                (_, >= 6 and <= 7) => (12000, 3000, 6000),
                (_, >= 5) => (8000, 2000, 4000),
                _ => throw new ArgumentException($"Invalid combination: fu={fu}, han={han}")
            }
        };

        return new AgariPoint { Ron = ron, TsumoKo = tsumoKo, TsumoOya = tsumoOya };
    }

    private static bool IsMangan(int fu, int han)
    {
        return han == 5 || (han == 4 && fu >= 40) || (han == 3 && fu >= 70);
    }

    private static AgariPoint Limit(
        bool isOya,
        int oyaRon,
        int oyaTsumo,
        int koRon,
        int koTsumoKo,
        int koTsumoOya)
    {
        return isOya
            ? new AgariPoint { Ron = oyaRon, TsumoKo = oyaTsumo, TsumoOya = 0 }
            : new AgariPoint { Ron = koRon, TsumoKo = koTsumoKo, TsumoOya = koTsumoOya };
    }

    public static AgariPoint Yakuman(bool isOya, int count)
    {
        return isOya
            ? new AgariPoint { Ron = 48000 * count, TsumoKo = 16000 * count, TsumoOya = 0 }
            : new AgariPoint { Ron = 32000 * count, TsumoKo = 8000 * count, TsumoOya = 16000 * count };
    }

    public int TsumoTotal(bool isOya)
    {
        return isOya ? TsumoKo * 3 : TsumoKo * 2 + TsumoOya;
    }

    public void PaoCount(int paoYakumanCount, out AgariPoint normalPoint, out int paoRon)
    {
        if (this.TsumoOya != 0)
        {
            normalPoint = new AgariPoint
            {
                Ron = this.Ron - 32000 * paoYakumanCount,
                TsumoKo = this.TsumoKo - 8000 * paoYakumanCount,
                TsumoOya = this.TsumoOya - 16000 * paoYakumanCount
            };
            paoRon = 32000 * paoYakumanCount;
        }
        else
        {
            normalPoint = new AgariPoint
            {
                Ron = this.Ron - 48000 * paoYakumanCount,
                TsumoKo = this.TsumoKo - 16000 * paoYakumanCount,
                TsumoOya = 0
            };
            paoRon = 48000 * paoYakumanCount;
        }
    }
}
