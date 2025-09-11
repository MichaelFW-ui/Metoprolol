using UnityEngine;

public interface IKawaView
{
    void ClearAll();

    void AddTile(Tile tile, bool riichi);

    void TakeLastTile();

}
