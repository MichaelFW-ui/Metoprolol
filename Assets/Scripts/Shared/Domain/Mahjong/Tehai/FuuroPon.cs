using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;

public class FuuroPon : Fuuro, IEnumerable<Tile>
{
    public int FromPlayerId { get; private set; }
    public Tile CalledTile { get; private set; }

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

    public FuuroPon(Tile calledTile, Tile tile1, Tile tile2, int fromPlayerId)
        : base(new[] { calledTile, tile1, tile2 })
    {
        FromPlayerId = fromPlayerId;
        CalledTile = calledTile;

        _orderedTiles.Add(CalledTile);
        _orderedTiles.AddRange(
            Tiles.Where(t => !ReferenceEquals(t, CalledTile))
                 .OrderBy(t => t.To34Index())
        );
    }

    /// <summary>
    /// 从碰升级为加杠
    /// </summary>
    public FuuroKan Kakan(Tile addedTile)
    {
        return new FuuroKan(
            calledTile: this.CalledTile,
            otherTiles: _orderedTiles.Skip(1).Append(addedTile).ToList(), // 原来的两张+新加杠的牌
            fromPlayerId: this.FromPlayerId,
            isKakan: true
        );
    }

    public override string ToString()
    {
        return $"Pon {string.Join("", _orderedTiles)} ← Player{FromPlayerId}";
    }

    public string ToViewString(int thisId)
    {
        var relativePosition = (FromPlayerId - thisId + 4) % 4;
        var otherTiles = _orderedTiles.Where(t => !ReferenceEquals(t, CalledTile)).ToList();
        
        switch (relativePosition)
        {
            case 1: // 下家 - CalledTile放在第三张
                return $"{otherTiles[0]}{otherTiles[1]}{CalledTile}";
            case 2: // 对家 - CalledTile放在第二张
                return $"{otherTiles[0]}{CalledTile}{otherTiles[1]}";
            case 3: // 上家 - CalledTile放在第一张
                return $"{CalledTile}{otherTiles[0]}{otherTiles[1]}";
            default: // 不可能的情况
                throw new ArgumentException($"无法碰自己的牌, relativePosition:{relativePosition}");
        }
    }

    public bool IsYaokyuu() => Tiles[0].IsYaokyuu();

    public override IEnumerator<Tile> GetEnumerator() => _orderedTiles.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public static FuuroPon FromPonEvent(PonEvent ev)
    {
        if (ev == null) throw new ArgumentNullException(nameof(ev));
        return new FuuroPon(
            Tile.FromString(ev.pai),
            Tile.FromString(ev.consumed[0]),
            Tile.FromString(ev.consumed[1]),
            ev.target
        );
    }
}
