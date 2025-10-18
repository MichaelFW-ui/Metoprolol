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
        var targetCode = tile.ToString();
        var found = result.tiles.FirstOrDefault(t => t.ToString() == targetCode);
        if (found == null)
        {
            Debug.LogError($"[Tehai] 尝试移除不存在的牌：{targetCode}；当前手牌：{result}");
            throw new InvalidOperationException($"tehai 中不存在要移除的 {targetCode}");
        }
        result.tiles.Remove(found);
        return result;
    }

    public List<Tile> GetTiles() => tiles;

    public Tehai Clone() => new Tehai(ToString());
    public override string ToString() => string.Join("", tiles);

    public Tehai_136 To136Index() => new Tehai_136(tiles);

    public Tehai_34 To34Index() => new Tehai_34(tiles);

    public int[] To34Counts() => To34Index().Counts;

    public int GetCertainTileCount(string code)
    {
        int ret = 0;
        foreach (var tile in tiles)
        {
            if (code == tile.ToString())
                ++ret;
        }
        return ret;
    }

    public bool Contains(Tile tile) => tiles.Contains(tile);

    public List<Tile> GetCertainTileListIncludingAka(string code)
    {
        var ret = new List<Tile>();
        foreach (var tile in tiles)
        {
            if (tile.Deaka().ToString() == code)
            {
                ret.Add(tile);
            }
        }
        return ret;
    }


    public static Tehai From34Index(int[] counts, int ManAkaCount = 0, int SouAkaCount = 0, int PinAkaCount = 0)
    {
        var tehai34 = new Tehai_34(counts, ManAkaCount, SouAkaCount, PinAkaCount);
        return new Tehai(tehai34.ToTiles());
    }

    public static Tehai From34Index(byte[] counts, int ManAkaCount = 0, int SouAkaCount = 0, int PinAkaCount = 0)
    {
        var intCounts = counts.Select(b => (int)b).ToArray();
        return From34Index(intCounts, ManAkaCount, SouAkaCount, PinAkaCount);
    }

    public static Tehai ConstructDumpTehai(int len)
    {
        return new Tehai(string.Concat(Enumerable.Repeat("5z", len)));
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
    public int ManAkaCount, SouAkaCount, PinAkaCount;

    public Tehai_34() { }
    public Tehai_34(int[] counts, int ManAkaCount = 0, int SouAkaCount = 0, int PinAkaCount = 0)
    {
        this.Counts = counts;
        this.ManAkaCount = ManAkaCount;
        this.SouAkaCount = SouAkaCount;
        this.PinAkaCount = PinAkaCount;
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
                    case 'm': ++ManAkaCount; break;
                    case 'p': ++PinAkaCount; break;
                    case 's': ++SouAkaCount; break;
                }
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
                int red = baseTile.Type == 'm' ? ManAkaCount : (baseTile.Type == 'p' ? PinAkaCount : SouAkaCount);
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
        if (tile.IsAka())
        {
            switch (tile.Type)
            {
                case 'm':
                    ++result.ManAkaCount;
                    break;
                case 'p':
                    ++result.PinAkaCount;
                    break;
                case 's':
                    ++result.SouAkaCount;
                    break;
            }
        }
        return result;
    }

    // 操作符重载：减 Tile
    public static Tehai_34 operator -(Tehai_34 tehai, Tile tile)
    {
        var result = tehai.Clone();
        result.Counts[tile.To34Index()]--;
        if (tile.IsAka())
        {
            switch (tile.Type)
            {
                case 'm':
                    --result.ManAkaCount;
                    break;
                case 'p':
                    --result.PinAkaCount;
                    break;
                case 's':
                    --result.SouAkaCount;
                    break;
            }
        }
        return result;
    }

    // 允许 Tile 类型索引访问
    public int this[Tile tile]
    {
        get => Counts[tile.To34Index()];
        // set => Counts[tile.To34Index()] = value;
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

            int red = baseTile.Type == 'm' ? ManAkaCount : (baseTile.Type == 'p' ? PinAkaCount : SouAkaCount);
            int normal = count - red;


            for (int j = 0; j < red; j++)
                list.Add(new Tile(baseTile.Type, 5, true));
            for (int j = 0; j < normal; j++)
                list.Add(baseTile);
        }

        return list;
    }

}
