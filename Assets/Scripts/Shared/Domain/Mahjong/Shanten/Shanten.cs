using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
public class Shanten
{
    public static int CalcKokushi(int[] tiles34)
    {
        return new Shanten().CalculateShantenKokushi(tiles34);
    }
    public const int AGARI_STATE = -1;

    private int[] tiles = new int[34];
    private int number_melds;
    private int number_tatsu;
    private int number_pairs;
    private int number_jidahai;
    private int number_characters;
    private int number_isolated_tiles;
    private int min_shanten;

/// <summary>
/// 
/// </summary>
/// <param name="tehai">长度应该是3N+1</param>
/// <param name="useChiitoitsu"></param>
/// <param name="useKokushi"></param>
/// <returns></returns>
    public int CalculateShanten(Tehai tehai, bool useChiitoitsu = true, bool useKokushi = true)
    {
        UnityEngine.Debug.Assert(tehai.GetTiles().Count % 3 == 1);
        var tiles34 = new Tehai_34(tehai.GetTiles()).Counts;
        return CalculateShanten(tiles34, useChiitoitsu, useKokushi);
    }


/// <summary>
/// 
/// </summary>
/// <param name="tehai">长度应该是3N+2</param>
/// <param name="useChiitoitsu"></param>
/// <param name="useKokushi"></param>
/// <returns></returns>
    public List<int> CalculateShantenAll(Tehai tehai, bool useChiitoitsu = true, bool useKokushi = true) {
        var len = tehai.Count();
        if (len % 3 != 2) {
            UnityEngine.Debug.LogWarning("Fallback to 3N+1");
            return new List<int>() { CalculateShanten(tehai, useChiitoitsu, useKokushi) };
        }
        List<int> ret = new();
        for (int i = 0; i < tehai.Count(); ++i)
        {
            var tile = tehai.GetTiles()[i];
            var tiles34 = new Tehai_34((tehai-tile).GetTiles()).Counts;
            ret.Add(CalculateShanten(tiles34, useChiitoitsu, useKokushi));
        }
        return ret;
    }

    /// <summary>
    /// 要求手牌输入为3N+1
    /// </summary>
    /// <param name="tehai"></param>
    /// <param name="useChiitoitsu"></param>
    /// <param name="useKokushi"></param>
    /// <returns></returns>
    public List<int> CalculateNextShantenNeeds(Tehai tehai, bool useChiitoitsu = true, bool useKokushi = true)
    {
        var ret = new List<int>();
        var now_shanten = CalculateShanten(tehai, useChiitoitsu, useKokushi);
        if (now_shanten == 0)
        {
            ret = AgariCalculator.CalculateWaitsYakuNashiOK(tehai).Select(t => t.To34Index()).ToList();
        }
        else
        {
        for (int tid = 0; tid < 34; ++tid)
        {
            if (tehai.GetCertainTileListIncludingAka(Tile.From34Index(tid).ToString()).Count == 4)
                continue;
            var s = CalculateShantenAll(tehai + Tile.From34Index(tid), useChiitoitsu, useKokushi).Min();
            if (s == now_shanten - 1)
                ret.Add(tid);
        }
            
        }
        return ret;
    }


    public int CalculateShanten(int[] tiles34, bool useChiitoitsu = true, bool useKokushi = true)
    {
        List<int> results = new();
        results.Add(CalculateShantenRegular(tiles34));
        if (useChiitoitsu) results.Add(CalculateShantenChiitoitsu(tiles34));
        if (useKokushi) results.Add(CalculateShantenKokushi(tiles34));
        return results.Min();
    }

    public int CalculateShantenAllForState(int[] tiles34, int tehaiLenDiv3)
    {
        int shanten = CalculateShantenRegular(tiles34);
        if (shanten <= 0 || tehaiLenDiv3 < 4)
        {
            return shanten;
        }

        shanten = Math.Min(shanten, CalculateShantenChiitoitsu(tiles34));
        if (shanten > 0)
        {
            shanten = Math.Min(shanten, CalculateShantenKokushi(tiles34));
        }

        return shanten;
    }

    public int CalculateShantenAllForState(Tehai tehai, int tehaiLenDiv3)
    {
        return CalculateShantenAllForState(tehai.To34Counts(), tehaiLenDiv3);
    }

    public int CalculateShantenChiitoitsu(Tehai tehai)
    {
        var tiles34 = new Tehai_34(tehai.GetTiles()).Counts;
        return CalculateShantenChiitoitsu(tiles34);
    }

    public int CalculateShantenChiitoitsu(int[] tiles34)
    {
        int pairs = tiles34.Count(x => x >= 2);
        if (pairs == 7) return AGARI_STATE;

        int kinds = tiles34.Count(x => x >= 1);
        return 6 - pairs + Math.Max(0, 7 - kinds);
    }

    public int CalculateShantenKokushi(Tehai tehai)
    {
        var tiles34 = new Tehai_34(tehai.GetTiles()).Counts;
        return CalculateShantenKokushi(tiles34);
    }

    public int CalculateShantenKokushi(int[] tiles34)
    {
        int[] indices = new int[]
        {
            0, 8, 9, 17, 18, 26, // 1,9mps
            27, 28, 29, 30, 31, 32, 33 // 字牌
        };

        int completed = 0;
        int count = 0;
        foreach (int i in indices)
        {
            if (tiles34[i] >= 2) completed++;
            if (tiles34[i] > 0) count++;
        }

        return 13 - count - (completed > 0 ? 1 : 0);
    }

    public int CalculateKokushiNumbers(int[] tiles34)
    {
        int[] indices = new int[]
        {
            0, 8, 9, 17, 18, 26, // 1,9mps
            27, 28, 29, 30, 31, 32, 33 // 字牌
        };
        int count = 0;
        foreach (int i in indices)
        {
            if (tiles34[i] > 0) count++;
        }

        return count;
    }

    public int CalculateShantenRegular(int[] tiles34)
    {
        int count = tiles34.Sum();
        if (count > 14) throw new ArgumentException($"Too many tiles {count}");

        Init(tiles34);
        RemoveCharacterTiles(count);
        int initMentsu = (14 - count) / 3;
        Scan(initMentsu);
        return min_shanten;
    }

    private void Init(int[] source)
    {
        Array.Copy(source, tiles, 34);
        number_melds = number_tatsu = number_pairs = number_jidahai = number_characters = number_isolated_tiles = 0;
        min_shanten = 8;
    }

    private void Scan(int initMentsu)
    {
        for (int i = 0; i < 27; i++)
        {
            if (tiles[i] == 4)
                number_characters |= (1 << i);
        }
        number_melds += initMentsu;
        Run(0);
    }

    private void Run(int depth)
    {
        if (min_shanten == AGARI_STATE) return;

        while (depth < 27 && tiles[depth] == 0) depth++;
        if (depth >= 27)
        {
            UpdateResult();
            return;
        }

        int i = depth;
        if (i > 8) i -= 9;
        if (i > 8) i -= 9;

        int t = tiles[depth];

        if (t >= 3)
        {
            IncreaseSet(depth);
            Run(depth);
            DecreaseSet(depth);
        }

        if (t >= 2)
        {
            IncreasePair(depth);
            Run(depth + 1);
            DecreasePair(depth);
        }

        if (depth <= 24 && i <= 6 && tiles[depth + 1] > 0 && tiles[depth + 2] > 0)
        {
            IncreaseSyuntsu(depth);
            Run(depth);
            DecreaseSyuntsu(depth);
        }

        if (depth <= 25 && i <= 7 && tiles[depth + 1] > 0)
        {
            IncreaseTatsuFirst(depth);
            Run(depth + 1);
            DecreaseTatsuFirst(depth);
        }

        if (depth <= 24 && i <= 6 && tiles[depth + 2] > 0)
        {
            IncreaseTatsuSecond(depth);
            Run(depth + 1);
            DecreaseTatsuSecond(depth);
        }

        IncreaseIsolated(depth);
        Run(depth + 1);
        DecreaseIsolated(depth);
    }

    private void UpdateResult()
    {
        int temp = 8 - number_melds * 2 - number_tatsu - number_pairs;
        int meldCandidates = number_melds + number_tatsu;

        if (number_pairs > 0)
            meldCandidates += number_pairs - 1;
        else if ((number_characters & number_isolated_tiles) == number_isolated_tiles)
            temp++;

        if (meldCandidates > 4) temp += meldCandidates - 4;
        if (temp != AGARI_STATE && temp < number_jidahai) temp = number_jidahai;

        min_shanten = Math.Min(min_shanten, temp);
    }

    private void IncreaseSet(int k) { tiles[k] -= 3; number_melds++; }
    private void DecreaseSet(int k) { tiles[k] += 3; number_melds--; }
    private void IncreasePair(int k) { tiles[k] -= 2; number_pairs++; }
    private void DecreasePair(int k) { tiles[k] += 2; number_pairs--; }
    private void IncreaseSyuntsu(int k) { tiles[k]--; tiles[k + 1]--; tiles[k + 2]--; number_melds++; }
    private void DecreaseSyuntsu(int k) { tiles[k]++; tiles[k + 1]++; tiles[k + 2]++; number_melds--; }
    private void IncreaseTatsuFirst(int k) { tiles[k]--; tiles[k + 1]--; number_tatsu++; }
    private void DecreaseTatsuFirst(int k) { tiles[k]++; tiles[k + 1]++; number_tatsu--; }
    private void IncreaseTatsuSecond(int k) { tiles[k]--; tiles[k + 2]--; number_tatsu++; }
    private void DecreaseTatsuSecond(int k) { tiles[k]++; tiles[k + 2]++; number_tatsu--; }
    private void IncreaseIsolated(int k) { tiles[k]--; number_isolated_tiles |= 1 << k; }
    private void DecreaseIsolated(int k) { tiles[k]++; number_isolated_tiles &= ~(1 << k); }

    private void RemoveCharacterTiles(int nc)
    {
        int number = 0;
        int isolated = 0;
        for (int i = 27; i < 34; i++)
        {
            switch (tiles[i])
            {
                case 4:
                    number_melds++;
                    number_jidahai++;
                    number |= 1 << (i - 27);
                    isolated |= 1 << (i - 27);
                    break;
                case 3:
                    number_melds++;
                    break;
                case 2:
                    number_pairs++;
                    break;
                case 1:
                    isolated |= 1 << (i - 27);
                    break;
            }
        }

        if (number_jidahai > 0 && nc % 3 == 2)
            number_jidahai--;

        if (isolated > 0)
        {
            number_isolated_tiles |= 1 << 27;
            if ((number | isolated) == number)
                number_characters |= 1 << 27;
        }
    }
}
