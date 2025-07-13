
public class Sutehai
{
    public Tile tile;
    public bool isDora;
    public bool isTedashi;
    public bool isRiichi;

    public override string ToString()
    {
        string dora = isDora ? "!" : "";
        string tedashi = isTedashi ? "" : "^";
        string riichi = isRiichi ? "|" : "";
        return tile.ToString() + dora + tedashi + riichi;
    }

    public Sutehai(Tile _tile, bool _isDora, bool _isTedashi, bool _isRiichi)
    {
        tile = _tile;
        isDora = _isDora;
        isTedashi = _isTedashi;
        isRiichi = _isRiichi;
    }
}
