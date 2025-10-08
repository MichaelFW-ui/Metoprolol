using System.Collections.Generic;
using UnityEngine;

public interface IPlayerTehaiView
{
    void SetTehai(TehaiUIViewState curState, List<Tile> tehai, bool lastTsumo);

    void DahaiTehai(TehaiUIViewState curState, bool tsumoGiri);

    void ResetAll();
}
