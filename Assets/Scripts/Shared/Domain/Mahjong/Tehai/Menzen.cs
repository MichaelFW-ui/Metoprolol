using System.Linq;
using System.Collections.Generic;
using System;
public class Menzen : Mentsu
{
    public Menzen(IEnumerable<Tile> tiles) : base(tiles)
    {
    }

    public static Menzen FromShuntsu(Tile tile)
    {
        if (tile.Number > 7 || tile.IsJihai())
        throw new ArgumentException("不能从此牌构成顺子");
        return new Menzen(new[] {
            tile, tile.NextMaintainType(), tile.NextMaintainType().NextMaintainType()
        });
    }

    public static Menzen FromKotsu(Tile tile)
    {
        return new Menzen(new[] {
            tile, tile, tile
        });
    }





// 允许 int 索引访问
    public Tile this[int index]
    {
        get => Tiles[index];
        set => Tiles[index] = value;
    }

    // 允许 byte 索引访问
    public Tile this[byte index]
    {
        get => Tiles[index];
        set => Tiles[index] = value;
    }
    public override string ToString()
    {
        return string.Join(" ", Tiles.Select(t => t.ToString()));
    }
}
