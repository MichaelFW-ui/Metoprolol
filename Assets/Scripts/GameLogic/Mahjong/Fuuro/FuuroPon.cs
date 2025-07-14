public class FuuroPon : Fuuro
{
    public int FromPlayerId { get; private set; }

    public FuuroPon(Tile tile, int fromPlayerId) : base(new[] { tile, tile, tile })
    {
        FromPlayerId = fromPlayerId;
    }

    public FuuroKan Kakan()
    {
        return new FuuroKan(Tiles[0], FromPlayerId);
    }

    public override string ToString()
    {
        return $"Pon {string.Join("", Tiles)} ← Player{FromPlayerId}";
    }
    public bool IsYaokyuu() => Tiles[0].IsYaokyuu();
}
