using System.Collections.Generic;

public interface IPointsTransferRule
{
    void SettleRon(List<PlayerPoints> players, PlayerPoints loser, PlayerPoints winner, int points, KyoutakuManager kyoutaku);
    void SettleTsumo(List<PlayerPoints> players, PlayerPoints winner, int tsumoKo, int tsumoOya, string oyaName, KyoutakuManager kyoutaku);
    void SettleRyukyoku(List<PlayerPoints> players, List<PlayerPoints> tenpaiPlayers, KyoutakuManager kyoutaku);
    void ShowDetails(List<PlayerPoints> players, KyoutakuManager kyoutaku);
}
