using System.Linq;
using System.Collections.Generic;

public abstract class Mentsu
{
    public List<Tile> Tiles { get; protected set; }

    public Mentsu(IEnumerable<Tile> tiles)
    {
        Tiles = tiles.OrderBy(t => t.To34Index()).ToList();
    }

    public int To34Index()
    {
        return Tiles.First().To34Index();
    }

    public Tile Head() => Tiles[0];

    public abstract override string ToString();
}