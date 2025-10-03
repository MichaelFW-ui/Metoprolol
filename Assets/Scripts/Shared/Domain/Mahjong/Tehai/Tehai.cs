using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using System.Text.RegularExpressions;
// using UnityEditor.UI;
using System.Collections;
public class Tehai : IEnumerable<Tile>
{
    private List<Tile> tiles = new();

    public Tehai() { }

    public Tehai(IEnumerable<Tile> tiles)
    {
        this.tiles = tiles.ToList();
        this.tiles.Sort();
    }

    public Tehai(Tile tile)
    {
        tiles.Add(tile);
    }

    public Tehai(string tilesStr)
    {
        tiles = new List<Tile>();

        if (string.IsNullOrWhiteSpace(tilesStr)) return;

        // 替换所有分隔符为“”，统一当成一个连续字符串
        string compact = tilesStr.Replace(",", "").Replace(" ", "").Trim();

        // 用正则按“若干数字 + 一个花色字母”形式提取分段
        var matches = Regex.Matches(compact, @"(\d+)([mpsz])");

        foreach (Match match in matches)
        {
            string digits = match.Groups[1].Value;
            char type = match.Groups[2].Value[0];

            foreach (char d in digits)
            {
                if (char.IsDigit(d))
                {
                    tiles.Add(new Tile($"{d}{type}"));
                }
                else
                {
                    Debug.LogWarning($"⚠️ 非法字符 '{d}' in token \"{match.Value}\"");
                }
            }
        }

        tiles.Sort();
    }



    public static Tehai operator +(Tehai tehai, Tile tile)
    {
        var result = new Tehai(tehai.tiles);
        result.tiles.Add(tile);
        result.tiles.Sort();
        return result;
    }

    public static Tehai operator -(Tehai tehai, Tile tile)
    {
        var result = new Tehai(tehai.tiles);
        var found = result.tiles.FirstOrDefault(t => t.ToString() == tile.ToString());
        if (found != null) result.tiles.Remove(found);
        return result;
    }

    public List<Tile> GetTiles() => tiles;

    public Tehai Clone() => new Tehai(ToString());
    public override string ToString() => string.Join("", tiles);

    public Tehai_136 To136Index() => new Tehai_136(tiles);

    public Tehai_34 To34Index() => new Tehai_34(tiles);

    public int[] To34Counts() => To34Index().Counts;

    public static Tehai From34Index(int[] counts, bool isManAka = false, bool isPinAka = false, bool isSouAka = false)
    {
        var tehai34 = new Tehai_34(counts, isManAka, isPinAka, isSouAka);
        return new Tehai(tehai34.ToTiles());
    }

    public static Tehai From34Index(byte[] counts, bool isManAka = false, bool isPinAka = false, bool isSouAka = false)
    {
        var intCounts = counts.Select(b => (int)b).ToArray();
        return From34Index(intCounts, isManAka, isPinAka, isSouAka);
    }
    public IEnumerator<Tile> GetEnumerator() => tiles.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

public class Tehai_136
{
    public List<int> TileIndices { get; private set; } = new();

    public Tehai_136() { }

    public Tehai_136(IEnumerable<Tile> tiles)
    {
        foreach (var tile in tiles)
        {
            var candidates = tile.Get136Indices();
            var chosen = candidates.FirstOrDefault(i => !TileIndices.Contains(i));
            TileIndices.Add(chosen);
        }
        TileIndices.Sort();
    }

    public override string ToString()
    {
        return string.Join(", ", TileIndices);
    }

    public List<Tile> ToTiles()
    {
        return TileIndices.Select(Tile.From136Index).ToList();
    }
}
public class Tehai_34
{
    public int[] Counts { get; private set; } = new int[34];
    public bool isManAka, isSouAka, isPinAka;

    // 用于记录每个花色的红牌数量（最多1张）
    private Dictionary<char, int> redCount = new();

    public Tehai_34() { }
    public Tehai_34(int[] counts, bool isManAka, bool isSouAka, bool isPinAka)
    {
        this.Counts = counts;
        this.isManAka = isManAka;
        this.isSouAka = isSouAka;
        this.isPinAka = isPinAka;
    }

    public Tehai_34(IEnumerable<Tile> tiles)
    {
        foreach (var tile in tiles)
        {
            int idx = tile.To34Index();
            Counts[idx]++;

            if (tile.IsRed)
            {
                switch (tile.Type)
                {
                    case 'm': isManAka = true; break;
                    case 'p': isPinAka = true; break;
                    case 's': isSouAka = true; break;
                }

                if (!redCount.ContainsKey(tile.Type))
                    redCount[tile.Type] = 0;
                redCount[tile.Type]++;
            }
        }
    }

    public override string ToString()
    {
        List<string> result = new();
        for (int i = 0; i < 34; i++)
        {
            Tile baseTile = Tile.From34Index(i);
            int count = Counts[i];

            // 若有红牌，就用红牌名替换部分对应的 tile（只一张）
            if (baseTile.Number == 5)
            {
                int red = redCount.ContainsKey(baseTile.Type) ? redCount[baseTile.Type] : 0;
                int normal = count - red;

                for (int j = 0; j < red; j++) result.Add("0" + baseTile.Type);
                for (int j = 0; j < normal; j++) result.Add(baseTile.ToString());
            }
            else
            {
                for (int j = 0; j < count; j++) result.Add(baseTile.ToString());
            }
        }

        return string.Join(" ", result);
    }
    // 允许 int 索引访问
    public int this[int index]
    {
        get => Counts[index];
        set => Counts[index] = value;
    }

    // 允许 byte 索引访问
    public int this[byte index]
    {
        get => Counts[index];
        set => Counts[index] = value;
    }

    // 操作符重载：加 Tile
    public static Tehai_34 operator +(Tehai_34 tehai, Tile tile)
    {
        var result = tehai.Clone();
        result.Counts[tile.To34Index()]++;
        return result;
    }

    // 操作符重载：减 Tile
    public static Tehai_34 operator -(Tehai_34 tehai, Tile tile)
    {
        var result = tehai.Clone();
        result.Counts[tile.To34Index()]--;
        return result;
    }

    // 允许 Tile 类型索引访问
    public int this[Tile tile]
    {
        get => Counts[tile.To34Index()];
        set => Counts[tile.To34Index()] = value;
    }

    // 克隆
    public Tehai_34 Clone()
    {
        var copy = new Tehai_34(Enumerable.Empty<Tile>());
        Array.Copy(this.Counts, copy.Counts, 34);
        return copy;
    }
    public Tehai ToTehai() => new Tehai(ToTiles());

    public List<Tile> ToTiles()
    {
        var list = new List<Tile>();
        for (int i = 0; i < 34; i++)
        {
            Tile baseTile = Tile.From34Index(i);
            int count = Counts[i];

            int red = redCount.ContainsKey(baseTile.Type) && baseTile.Number == 5
                ? redCount[baseTile.Type]
                : 0;

            int normal = count - red;

            for (int j = 0; j < red; j++)
                list.Add(new Tile(baseTile.Type, 5, true));
            for (int j = 0; j < normal; j++)
                list.Add(baseTile);
        }

        return list;
    }
    
}
