using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// UIDomain中，自家永远是0. 下家1，对家2，上家3.
/// </summary>
public interface ITableView
{
    // void SetOya(int oyaUIDomain);

    // void SetDice(int dice);

    void YamaDrawInitialTiles(int dice);

    void YamaDrawOneTile();

    void YamaDrawOneTileFromRinnshan();

    void RevealDoraIndicator(int idx, Tile tile);

    void TsumoTile(int playerIdUIDomain, List<Tile> tehai, Tile tile);

    // void DahaiYama(int playerIdUIDomain, Tile tile, bool riichi);

    void DahaiTehai(int playerIdUIDomain, int idx, bool tsumoGiri, bool riichi, Tile actualTile);

    void RemoveLastPai(int playerIdUIDomain);

    void AddFuuro(int playerIdUIDomain, Fuuro fuuroTranslated);

    void AddFuuroOnlyMeld(int playerIdUIDomain, Fuuro fuuroTranslated);

    // void FuuroTehai(int playerIdUIDomain, FuuroType fuuroType, List<Tile> tiles, int consumedFrom);

    // void AnkanTehai(int playerIdUIDomain, Tile tile);

    void ClearMelds(int playerIdUIDomain);

    void SetTehaiOnTable(int playerIdUIDomain, List<Tile> tehai);

    // void TehaiLayDownAnim(int playerIdUIDomain, LayDownDirection direction);

    void PlayerTsumoAgari(int playerIdUIDomain, Tehai tehai, Tile tile);
    void PlayerRonAgari(int playerIdUIDomain, Tehai tehai);
    void PlayerRyukyoku(int playerIdUIDomain, Tehai tehai, bool layForward);
}
