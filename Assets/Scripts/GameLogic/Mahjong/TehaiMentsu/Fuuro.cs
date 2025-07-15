using System.Linq;
using System.Collections.Generic;
public abstract class Fuuro : Mentsu
{
    public Fuuro(IEnumerable<Tile> tiles) : base(tiles)
    {

    }

    public abstract override string ToString();
}
