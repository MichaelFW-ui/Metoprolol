
public class ChiPon
{
    public Tile[] consumed = new Tile[2];
    public Tile targetTile;

    public override string ToString()
    {
        return $"({consumed[0]}{consumed[1]}+{targetTile})";
    }
}