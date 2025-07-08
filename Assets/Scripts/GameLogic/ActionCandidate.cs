using System;
using System.Collections.Generic;

[Serializable]
public class ActionCandidate {
    public bool canChi = false;
    public bool canPon = false;
    public bool canAnkan = false;
    public bool canKakan = false;
    public bool canReach = false;
    public bool canHora = false;

    // 可打出的牌（打牌时选择）
    public List<string> discardChoices = new();

    public override string ToString() {
        return $"[Chi:{canChi} Pon:{canPon} Ankan:{canAnkan} Kakan:{canKakan} Reach:{canReach} Hora:{canHora} Discards:{string.Join(",", discardChoices)}]";
    }
}
