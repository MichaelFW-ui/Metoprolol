using System.Linq;
using System.Collections.Generic;
using System;
using System.Collections;

public enum ChiType { ChiLow, ChiMiddle, ChiHigh }
// using System;
// using System.Linq;
// using System.Collections.Generic;

public class FuuroChi : Fuuro, IEnumerable<Tile>
{
    public ChiType ChiKind { get; private set; }
    public Tile CalledTile { get; private set; }

    // 索引访问（仍然支持 chi[0], chi[1], chi[2]）
    public Tile this[int index]
    {
        get
        {
            if (index == 0) return CalledTile;
            return _orderedTiles[index]; // 直接用固定顺序数组
        }
    }

    private readonly List<Tile> _orderedTiles = new();

    public FuuroChi(Tile calledTile, Tile other1, Tile other2)
        : base(new[] { calledTile, other1, other2 })
    {
        CalledTile = calledTile;

        // 确保 Tiles 总是有序
        Tiles = Tiles.OrderBy(t => t.To34Index()).ToList();

        var nums = Tiles.Select(t => t.Number).ToList();
        if (!(nums[0] + 1 == nums[1] && nums[1] + 1 == nums[2]))
            throw new ArgumentException("不是一个合法的顺子");

        int idx = Tiles.FindIndex(t => t.To34Index() == calledTile.To34Index());
        ChiKind = idx switch
        {
            0 => ChiType.ChiLow,
            1 => ChiType.ChiMiddle,
            2 => ChiType.ChiHigh,
            _ => throw new Exception("找不到 calledTile")
        };

        // 按固定顺序存储：0 = CalledTile, 后面两张按顺序
        _orderedTiles.Add(CalledTile);
        _orderedTiles.AddRange(Tiles.Where(t => t.To34Index() != CalledTile.To34Index())
                                   .OrderBy(t => t.To34Index()));
    }

    public override string ToString()
    {
        string kindStr = ChiKind switch
        {
            ChiType.ChiLow => "（吃低）",
            ChiType.ChiMiddle => "（吃中）",
            ChiType.ChiHigh => "（吃高）",
            _ => ""
        };
        return $"Chi {string.Join("", Tiles)} ← {CalledTile} {kindStr}";
    }

    public string ToViewString()
    {
        return $"{string.Join("", Tiles)}";

    }

    public override IEnumerator<Tile> GetEnumerator() => _orderedTiles.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public static FuuroChi FromChiEvent(ChiEvent ev)
    {
        return new FuuroChi(Tile.FromString(ev.pai), Tile.FromString(ev.consumed[0]), Tile.FromString(ev.consumed[1]));
    }
}
