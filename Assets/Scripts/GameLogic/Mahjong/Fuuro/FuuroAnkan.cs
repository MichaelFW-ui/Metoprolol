public class FuuroAnkan : Fuuro
{
    public FuuroAnkan(Tile tile) : base(new[] { tile, tile, tile, tile }) { }

    public override string ToString()
    {
        return $"Ankan {string.Join("", Tiles)}";
    }

    public bool IsYaokyuu() => Tiles[0].IsYaokyuu();
}
