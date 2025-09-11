using System.Collections.Generic;
using UnityEngine;

public interface ITableView
{
    void SetOya(int oya);

    void SetDice(int dice);

    void DrawInitialTiles();

    void DrawOneTile();

    void DrawOneTileFromRinnshan();

    void RevealDoraIndicator(int idx, Tile tile);

    void TsumoTile(int playerId, Tile tile);

    void Dahai(int playerId, Tile tile, bool riichi);

    void RemoveLastPai(int playerId);

    void AddFuuro(int playerId, Fuuro fuuro);

    void TehaiLayDown(int playerId, LayDownDirection direction);
}
