using System.Collections.Generic;
using UnityEngine;

public interface IPlayerTehaiView
{
    void SetTehai(TehaiUIViewState curState, Tehai tehai, bool lastTsumo);

    void DahaiTehai(TehaiUIViewState curState, bool tsumoGiri);

    void ResetAll();
}
