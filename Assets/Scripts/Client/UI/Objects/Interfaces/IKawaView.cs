using UnityEngine;

public interface IKawaView
{
    void ClearAll();

    TileView AddTile(Tile tile, bool riichi);

    void TakeLastTile();

}
