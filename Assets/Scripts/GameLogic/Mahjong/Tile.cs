using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 表示一张麻将牌，例如 "1m" 表示一万，"0p" 表示红五饼，"1z" 表示东风。
/// </summary>
public class Tile : IComparable<Tile>
{
    public char Type { get; private set; } // 'm', 'p', 's', 'z'
    public int Number { get; private set; } // 1-9，0 表示红五
    public bool IsRed { get; private set; } // 红宝牌标志

    public Tile(string code)
    {
        if (code.Length != 2) throw new ArgumentException("Invalid tile code");
        Number = code[0] - '0';
        Type = code[1];

        if (!"mpsz".Contains(Type)) throw new ArgumentException("Invalid tile type");

        IsRed = Number == 0;
        if (IsRed) Number = 5;
    }

    public Tile(char type, int number, bool isRed = false)
    {
        if (!"mpsz".Contains(type)) throw new ArgumentException("Invalid tile type");
        if (number < 1 || number > 9) throw new ArgumentException("Invalid tile number");

        Type = type;
        Number = number;
        IsRed = isRed;
    }

    public override string ToString()
    {
        return IsRed ? $"0{Type}" : $"{Number}{Type}";
    }

    // 排序规则：m < p < s < z，数字排序时 5红排在4和5之间（即4.9）
    public int CompareTo(Tile other)
    {
        int typeOrder = "mpsz".IndexOf(Type).CompareTo("mpsz".IndexOf(other.Type));
        if (typeOrder != 0) return typeOrder;

        float thisValue = Number + (IsRed ? -0.1f : 0f);
        float otherValue = other.Number + (other.IsRed ? -0.1f : 0f);
        return thisValue.CompareTo(otherValue);
    }

    // 将当前 Tile 转换为其在 136 表示法中的所有 index 值（四张）
    public List<int> Get136Indices()
    {
        int baseIndex = "mpsz".IndexOf(Type) * 9 + (Number - 1);
        int start = baseIndex * 4;
        List<int> indices = new List<int> { start, start + 1, start + 2, start + 3 };
        if (IsRed) return new List<int> { start + 3 }; // 通常红宝牌为同一张的最后一张
        return indices.GetRange(0, 3); // 红宝排除
    }

    // 转换为 34 索引（不包含红牌信息）
    public int To34Index()
    {
        return "mpsz".IndexOf(Type) * 9 + (Number - 1);
    }

    public static Tile From34Index(int index, bool isRed = false)
    {
        char type = "mpsz"[index / 9];
        int number = (index % 9) + 1;
        return new Tile(type, number, isRed);
    }

    public static Tile From136Index(int index)
    {
        int tileId = index / 4;
        char type = "mpsz"[tileId / 9];
        int number = (tileId % 9) + 1;
        bool isRed = index % 4 == 3 && number == 5 && type != 'z';
        return new Tile(type, number, isRed);
    }
}
