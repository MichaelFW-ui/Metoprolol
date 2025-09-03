#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;
using System;
using System.Linq;
using static TileDefs;
using System.Collections.Generic;

public static class AgariTableLoaderTester
{
    [MenuItem("Tools/Mahjong/测试 AgariTable 加载")]
    public static void TestAgariTableLoading()
    {
        Debug.Log("===== 🀄 AgariTable 加载测试开始 =====");
        
        try
        {
            // 基本加载测试
            AgariTableLoader.EnsureInit();
            Debug.Log("✅ AgariTable 加载成功");
            Debug.Log($"表大小: {AgariTableLoader.AgariTable.Count}");

            // 测试手牌形状
            TestHand("一般形", new List<Tile> { _1m, _1m, _2m, _3m, _4m, _5m, _6m, _7m, _8m, _9m, _5p, _5p, _5p, _7m });
            TestHand("两杯口", new List<Tile> { _1m, _1m, _2m, _2m, _3m, _3m, _4m, _4m, _5m, _5m, _6m, _6m, _7m, _7m });
            TestHand("一杯口", new List<Tile> { _1m, _1m, _2m, _2m, _3m, _3m, _4p, _4p });
            TestHand("一气", new List<Tile> { _1m, _2m, _3m, _4m, _5m, _6m, _7m, _8m, _9m, _4p, _4p });
            TestHand("七对子", new List<Tile> { _1m, _1m, _2m, _2m, _3p, _3p, _4m, _4m, _5m, _5m, _6m, _6m, _7m, _7m });
            TestHand("国士无双", new List<Tile> { _1m, _9m, _1p, _9p, _1s, _9s, _1z, _2z, _3z, _4z, _5z, _6z, _7z, _1m });
            TestHand("混一色", new List<Tile> { _1m, _1m, _1m, _2m, _3m, _4m, _5m, _6m, _7m, _8m, _9m, _5z, _5z, _5z });
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ AgariTable 加载失败: {e.Message}");
            Debug.LogException(e);
        }

        Debug.Log("===== ✅ AgariTable 加载测试结束 =====");
    }

    private static void TestHand(string name, List<Tile> tiles)
    {
        Debug.Log($"\n测试手牌: {name}");
        Debug.Log($"手牌: {string.Join(" ", tiles.OrderBy(t => t))}");

        try
        {
            // var (tile14, key) = GetTile14AndKey(tiles);
            var (tile14, key) = AgariCalculator.GetTile14AndKey(new Tehai(tiles));


            Debug.Log($"计算AgariKey: {key} (0x{key:X8})");
            Debug.Log(string.Join(", ", tile14));

            if (AgariTableLoader.AgariTable.TryGetValue(key, out var divs))
            {
                Debug.Log($"找到 {divs.Count} 种和牌分割:");
                foreach (var div in divs)
                {
                    Debug.Log($"  - 分割详情:");
                    Debug.Log($"    * 对子: 手牌位置[{div.PairIndex}]={Tile.From34Index(tile14[div.PairIndex])}x2");
                    
                    if (div.KotsuIndices.Count > 0)
                    {
                        Debug.Log($"  {div.KotsuIndices.Count}  * 刻子:");
                        foreach (var k in div.KotsuIndices)
                        {
                            var tile = Tile.From34Index(tile14[k]);
                            Debug.Log($"      - 手牌位置[{k}]={tile}x3");
                        }
                    }
                    
                    if (div.ShuntsuIndices.Count > 0)
                    {
                        Debug.Log($"  {div.ShuntsuIndices.Count}  * 顺子:");
                        foreach (var s in div.ShuntsuIndices)
                        {
                            var tile1 = Tile.From34Index(tile14[s]);
                            var tile2 = Tile.From34Index(tile14[s+1]);
                            var tile3 = Tile.From34Index(tile14[s+2]);
                            Debug.Log($"      - 手牌位置[{s}-{s+2}]={tile1} {tile2} {tile3}");
                        }
                    }
                    
                    Debug.Log($"    * 特殊牌型: {(div.HasChitoi ? "七对 " : "")}" +
                             $"{(div.HasChuuren ? "九莲 " : "")}" +
                             $"{(div.HasIttsuu ? "一气 " : "")}" +
                             $"{(div.HasRyanpeikou ? "二杯口 " : "")}" +
                             $"{(div.HasIpeikou ? "一杯口" : "")}");
                }
            }
            else
            {
                Debug.LogWarning("未找到和牌分割");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"测试失败: {e.Message}");
            Debug.LogException(e);
        }
    }

    private static (int[] tile14, uint key) GetTile14AndKey(List<Tile> tiles)
    {
        var tile14 = new int[14];
        var counts = new int[34];
        foreach (var tile in tiles)
        {
            counts[tile.To34Index()]++;
        }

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

        // // 确保和牌牌在tile14中
        // int winningTileId = tiles.Last().To34Index();
        // if (!tile14.Contains(winningTileId))
        // {
        //     tile14[13] = winningTileId;
        // }

        return (tile14, key);
    }
}

#endif