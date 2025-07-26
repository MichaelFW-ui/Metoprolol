using System.Collections.Generic;
using UnityEngine;

public class DebtPointsTransferRule : IPointsTransferRule
{
    public void SettleRon(List<PlayerPoints> players, PlayerPoints loser, PlayerPoints winner, int points, KyoutakuManager kyoutaku)
    {
        if (kyoutaku.KyoutakuSticks > 0)
        {
            winner.PointStick.Sticks[1000] += kyoutaku.KyoutakuSticks;
            Debug.Log($"[场供] {winner.Name} 获得场供 {kyoutaku.KyoutakuSticks} 根1000棒");
            kyoutaku.Clear();
        }
        TablePointsTransferWithDebt.SafeSettleRon(players, loser, winner, points);
    }

    public void SettleTsumo(List<PlayerPoints> players, PlayerPoints winner, int tsumoKo, int tsumoOya, string oyaName, KyoutakuManager kyoutaku)
    {
        if (kyoutaku.KyoutakuSticks > 0)
        {
            winner.PointStick.Sticks[1000] += kyoutaku.KyoutakuSticks;
            Debug.Log($"[场供] {winner.Name} 获得场供 {kyoutaku.KyoutakuSticks} 根1000棒");
            kyoutaku.Clear();
        }
        TablePointsTransferWithDebt.SafeSettleTsumo(players, winner, tsumoKo, tsumoOya, oyaName);
    }

    public void SettleRyukyoku(List<PlayerPoints> players, List<PlayerPoints> tenpaiPlayers, KyoutakuManager kyoutaku)
    {
        // 荒牌流局沿用普通规则，支付前自动借债由 TablePointsTransferWithDebt 内部处理
        new NormalPointsTransferRule().SettleRyukyoku(players, tenpaiPlayers, kyoutaku);
    }

    public void ShowDetails(List<PlayerPoints> players, KyoutakuManager kyoutaku)
    {
        new NormalPointsTransferRule().ShowDetails(players, kyoutaku);
        TablePointsTransferWithDebt.ShowDebts(players);
    }
}
