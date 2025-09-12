using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// UIDomain中，自家永远是0. 下家1，对家2，上家3.
/// </summary>
public interface ITableView
{
    void SetOya(int oyaUIDomain);

    void SetDice(int dice);

    void YamaDrawInitialTiles();

    void YamaDrawOneTile();

    void YamaDrawOneTileFromRinnshan();

    void RevealDoraIndicator(int idx, Tile tile);

    void TsumoTile(int playerIdUIDomain, Tile tile);

    void Dahai(int playerIdUIDomain, Tile tile, bool riichi);

    void RemoveLastPai(int playerIdUIDomain);

    void AddFuuro(int playerIdUIDomain, Fuuro fuuroTranslated);

    void SetTehai(int playerIdUIDomain, Tehai tehai);

    void TehaiLayDownAnim(int playerIdUIDomain, LayDownDirection direction);
}
