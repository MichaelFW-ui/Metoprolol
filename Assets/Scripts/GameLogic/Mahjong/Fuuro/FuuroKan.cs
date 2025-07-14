public class FuuroKan : Fuuro
{
    public int FromPlayerId { get; private set; }

    public FuuroKan(Tile tile, int fromPlayerId) : base(new[] { tile, tile, tile, tile })
    {
        FromPlayerId = fromPlayerId;
    }

    public override string ToString()
    {
        return $"Kan {string.Join("", Tiles)} ← Player{FromPlayerId}";
    }

    public bool IsYaokyuu() => Tiles[0].IsYaokyuu();
}
