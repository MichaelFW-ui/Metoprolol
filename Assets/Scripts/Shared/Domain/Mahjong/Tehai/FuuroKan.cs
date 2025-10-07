using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;

public class FuuroKan : Fuuro, IEnumerable<Tile>
{
    public int FromPlayerId { get; private set; }
    public Tile CalledTile { get; private set; }
    public bool IsKakan { get; private set; } // true=加杠, false=大明杠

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

    /// <summary>
    /// 大明杠（直接由4张牌构成）
    /// </summary>
    public FuuroKan(Tile calledTile, Tile tile1, Tile tile2, Tile tile3, int fromPlayerId)
        : base(new[] { calledTile, tile1, tile2, tile3 })
    {
        FromPlayerId = fromPlayerId;
        CalledTile = calledTile;
        IsKakan = false;

        _orderedTiles.Add(CalledTile);
        _orderedTiles.AddRange(
            Tiles.Where(t => !ReferenceEquals(t, CalledTile))
                 .OrderBy(t => t.To34Index())
        );
    }

    /// <summary>
    /// 加杠（由Pon升级）
    /// 加杠的牌在第四个。
    /// </summary>
    public FuuroKan(Tile calledTile, List<Tile> otherTiles, int fromPlayerId, bool isKakan)
        : base(new[] { calledTile }.Concat(otherTiles).ToArray())
    {
        FromPlayerId = fromPlayerId;
        CalledTile = calledTile;
        IsKakan = isKakan;

        _orderedTiles.Add(CalledTile);
        _orderedTiles.AddRange(
            Tiles.Where(t => !ReferenceEquals(t, CalledTile))
                 .OrderBy(t => t.To34Index())
        );
    }

    public override string ToString()
    {
        string type = IsKakan ? "Kakan(加杠)" : "Minkan(大明杠)";
        return $"{type} {string.Join("", _orderedTiles)} ← Player{FromPlayerId}";
    }

    public string ToViewString(int thisId)
    {
        var relativePosition = (FromPlayerId - thisId + 4) % 4;
        var otherTiles = _orderedTiles.Where(t => !ReferenceEquals(t, CalledTile)).ToList();
        
        switch (relativePosition)
        {
            case 1: // 下家 - CalledTile放在第四张
                return $"{otherTiles[0]}{otherTiles[1]}{otherTiles[2]}{CalledTile}";
            case 2: // 对家 - CalledTile放在第二张
                return $"{otherTiles[0]}{CalledTile}{otherTiles[1]}{otherTiles[2]}";
            case 3: // 上家 - CalledTile放在第一张
                return $"{CalledTile}{otherTiles[0]}{otherTiles[1]}{otherTiles[2]}";
            default: // 不可能的情况
                throw new ArgumentException("无法碰自己的牌");
        }
    }

    public bool IsYaokyuu() => Tiles[0].IsYaokyuu();

    public override IEnumerator<Tile> GetEnumerator() => _orderedTiles.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public static FuuroKan FromDaiminkanEvent(DaiminkanEvent ev)
    {
        if (ev == null) throw new ArgumentNullException(nameof(ev));
        return new FuuroKan(
            Tile.FromString(ev.pai),
            Tile.FromString(ev.consumed[0]),
            Tile.FromString(ev.consumed[1]),
            Tile.FromString(ev.consumed[2]),
            ev.target
        );
    }

    public static FuuroKan FromKakanEvent(KakanEvent ev, int fromPlayerId)
    {
        if (ev == null) throw new ArgumentNullException(nameof(ev));
        return new FuuroKan(
            Tile.FromString(ev.pai),
            ev.consumed.Select(Tile.FromString).ToList(),
            fromPlayerId,
            true
        );
    }
}
