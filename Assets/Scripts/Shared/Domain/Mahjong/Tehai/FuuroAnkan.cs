using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;

public class FuuroAnkan : Fuuro, IEnumerable<Tile>
{
    private readonly List<Tile> _orderedTiles = new();

    public Tile this[int index]
    {
        get
        {
            if (index < 0 || index >= _orderedTiles.Count)
                throw new IndexOutOfRangeException();
            return _orderedTiles[index];
        }
    }

    public FuuroAnkan(Tile tile1, Tile tile2, Tile tile3, Tile tile4)
        : base(new[] { tile1, tile2, tile3, tile4 })
    {
        ArrangeTiles();
    }

    /// <summary>
    /// 按规则重新排列暗杠的 4 张牌
    /// </summary>
    private void ArrangeTiles()
    {
        var reds = Tiles.Where(t => t.IsRed).ToList();
        var normals = Tiles.Where(t => !t.IsRed).OrderBy(t => t.To34Index()).ToList();

        if (reds.Count == 1)
        {
            _orderedTiles.AddRange(normals.Take(2));
            _orderedTiles.AddRange(reds.Take(1));
            _orderedTiles.AddRange(normals.Skip(2).Take(1));
        }
        else if (reds.Count == 2)
        {
            _orderedTiles.AddRange(normals.Take(2));
            _orderedTiles.AddRange(reds.Take(2));
        }
        else
        {
            _orderedTiles.AddRange(normals);
            _orderedTiles.AddRange(reds);
        }
    }

    public override string ToString()
    {
        return $"Ankan {string.Join("", _orderedTiles)}";
    }

    public string ToViewString()
    {
        return $"{string.Join("", _orderedTiles)}";
    }

    public bool IsYaokyuu() => _orderedTiles[0].IsYaokyuu();

    public override IEnumerator<Tile> GetEnumerator() => _orderedTiles.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public static FuuroAnkan FromAnkanEvent(AnkanEvent ev)
    {
        if (ev == null) throw new ArgumentNullException(nameof(ev));
        return new FuuroAnkan(
            Tile.FromString(ev.consumed[0]),
            Tile.FromString(ev.consumed[1]),
            Tile.FromString(ev.consumed[2]),
            Tile.FromString(ev.consumed[3])
        );
    }
}
