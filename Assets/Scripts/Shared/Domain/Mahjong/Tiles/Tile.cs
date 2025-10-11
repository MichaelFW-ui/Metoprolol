using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 表示一张麻将牌，例如 "1m" 表示一万，"0p" 表示红五饼，"1z" 表示东风。
/// </summary>
public class Tile : IComparable<Tile>
{
    private readonly char _type;
    private readonly int _number;
    private readonly bool _isRed;
    private readonly string _stringRepr;

    public char Type => _type;       // 'm', 'p', 's', 'z'
    public int Number => _number;    // 1-9，0 表示红五（内部存储为 5）
    public bool IsRed => _isRed;     // 红宝牌标志

    public Tile(string code)
    {
        if (code.Length != 2)
            throw new ArgumentException("Invalid tile code");

        var number = code[0] - '0';
        var type = code[1];

        if (!"mpsz".Contains(type))
            throw new ArgumentException("Invalid tile type");

        _isRed = number == 0;
        _number = _isRed ? 5 : number;
        _type = type;

        _stringRepr = _isRed ? $"0{_type}" : $"{_number}{_type}";
    }

    public Tile(char type, int number, bool isRed = false)
    {
        if (!"mpsz".Contains(type))
            throw new ArgumentException("Invalid tile type");
        if (number < 1 || number > 9)
            throw new ArgumentException("Invalid tile number");

        _type = type;
        _number = number;
        _isRed = CanAka() ? isRed : false;

        _stringRepr = _isRed ? $"0{_type}" : $"{_number}{_type}";
    }

    public override string ToString() => _stringRepr;

    public bool IsJihai() => _type == 'z';

    public Tile Deaka() => new Tile(_type, _number, false);
    public Tile Akaize() => new Tile(_type, _number, true);
    public bool IsAka() => _isRed;

    public bool IsYaokyuu() => Type == 'z' || Number == 1 || Number == 9;

    public bool IsShuupai() => Type != 'z';
    public bool IsDragon() => Type == 'z' && Number >= 5;
    public bool IsWind() => Type == 'z' && Number <= 4;

    public bool CanAka() => Type != 'z' && Number == 5;

    public static Tile FromString(string tileStr)
    {
        if (tileStr.Length != 2)
            throw new ArgumentException("Tile string must be 2 characters");

        return new Tile(tileStr);
    }

    public static Tile[] FromArray(params string[] codes)
    {
        return codes.Select(code => (Tile)code).ToArray();
    }


    // 排序规则：m < p < s < z，数字排序时 5红排在4和5之间（即4.9）
    public int CompareTo(Tile other)
    {
        int typeOrder = "mpsz".IndexOf(_type).CompareTo("mpsz".IndexOf(other._type));
        if (typeOrder != 0)
            return typeOrder;

        float thisValue = _number + (_isRed ? -0.1f : 0f);
        float otherValue = other._number + (other._isRed ? -0.1f : 0f);
        return thisValue.CompareTo(otherValue);
    }

    public override bool Equals(object obj)
    {
        return obj is Tile other &&
               _type == other._type &&
               _number == other._number &&
               _isRed == other._isRed;
    }

    public static bool operator ==(Tile? left, Tile? right)
    {
        if (ReferenceEquals(left, right)) return true;  // 同一个引用或都为 null
        if (left is null || right is null) return false;
        return left.Equals(right);
    }

    public static bool operator !=(Tile? left, Tile? right) => !(left == right);
    public override int GetHashCode()
    {
        return HashCode.Combine(_type, _number, _isRed);
    }

    // 将当前 Tile 转换为其在 136 表示法中的所有 index 值（四张）
    public List<int> Get136Indices()
    {
        int baseIndex = "mpsz".IndexOf(_type) * 9 + (_number - 1);
        int start = baseIndex * 4;
        List<int> indices = new List<int> { start, start + 1, start + 2, start + 3 };
        if (_isRed)
            return new List<int> { start + 3 }; // 红宝牌通常为同一张的最后一张
        if (_number == 5 && _type != 'z')
            return indices.GetRange(0, 3); // 红宝排除
        return indices;
    }

    // 转换为 34 索引（不包含红牌信息）
    public int To34Index()
    {
        return "mpsz".IndexOf(_type) * 9 + (_number - 1);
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

    public Tile NextMaintainType()
    {
        int nextNumber = _number % 9 + 1;
        if (_number == 0)
            nextNumber = 6;

        return new Tile(_type, nextNumber, false);
    }
    public Tile PrevMaintainType()
    {
        int nextNumber = (_number + 8) % 9;
        if (_number == 0)
            nextNumber = 4;

        return new Tile(_type, nextNumber, false);
    }

    public static implicit operator Tile(string code)
    {
        return new Tile(code);
    }
}
