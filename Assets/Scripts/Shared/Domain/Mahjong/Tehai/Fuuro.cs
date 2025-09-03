using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Fuuro : IEnumerable<Tile>
{
    public List<Tile> Tiles { get; protected set; }

    public Tile Head() => Tiles[0];

    public Fuuro(IEnumerable<Tile> tiles)
    {
        Tiles = tiles.ToList();
    }

    virtual public IEnumerator<Tile> GetEnumerator() => Tiles.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
