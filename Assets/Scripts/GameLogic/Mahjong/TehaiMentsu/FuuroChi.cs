using System.Linq;
using System.Collections.Generic;
using System;

public enum ChiType { ChiLow, ChiMiddle, ChiHigh }

public class FuuroChi : Fuuro
{

    public ChiType ChiKind { get; private set; }
    public Tile CalledTile { get; private set; }

    public FuuroChi(Tile calledTile, Tile other1, Tile other2) 
        : base(new[] { calledTile, other1, other2 })
    {
        CalledTile = calledTile;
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
}
