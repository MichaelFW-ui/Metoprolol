
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
public enum AgariType
{
    Normal,
    Yakuman
}

public class Agari : IComparable<Agari>
{
    public AgariType Type { get; set; }
    public int Fu { get; set; } // Only for Normal
    public int Han { get; set; } // Used for both Normal and Yakuman (yakuman count)


    public static Agari Normal(int fu, int han) => new Agari { Type = AgariType.Normal, Fu = fu, Han = han };
    public static Agari Yakuman(int count) => new Agari { Type = AgariType.Yakuman, Han = count };

    public AgariPoint GetAgariPoint(bool isOya)
    {
        return Type == AgariType.Normal ? AgariPoint.Calc(isOya, Fu, Han) : AgariPoint.Yakuman(isOya, Han);
    }

    public int CompareTo(Agari other)
    {
        if (Type == AgariType.Yakuman && other.Type == AgariType.Normal) return 1;
        if (Type == AgariType.Normal && other.Type == AgariType.Yakuman) return -1;
        if (Type == AgariType.Yakuman) return Han.CompareTo(other.Han);
        int cmp = Han.CompareTo(other.Han);
        return cmp != 0 ? cmp : Fu.CompareTo(other.Fu);
    }

    public override bool Equals(object obj)
    {
        if (obj is not Agari other) return false;
        return CompareTo(other) == 0;
    }

    public override int GetHashCode() => HashCode.Combine(Type, Fu, Han);
}
