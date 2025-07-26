using System.Collections.Generic;

public class PointsTransferContext
{
    private IPointsTransferRule rule;
    public KyoutakuManager Kyoutaku { get; private set; } = new KyoutakuManager();

    public PointsTransferContext(IPointsTransferRule rule)
    {
        this.rule = rule;
    }

    public void SettleRon(List<PlayerPoints> players, PlayerPoints loser, PlayerPoints winner, int points)
    {
        rule.SettleRon(players, loser, winner, points, Kyoutaku);
    }

    public void SettleTsumo(List<PlayerPoints> players, PlayerPoints winner, int tsumoKo, int tsumoOya, string oyaName)
    {
        rule.SettleTsumo(players, winner, tsumoKo, tsumoOya, oyaName, Kyoutaku);
    }

    public void SettleRyukyoku(List<PlayerPoints> players, List<PlayerPoints> tenpaiPlayers)
    {
        rule.SettleRyukyoku(players, tenpaiPlayers, Kyoutaku);
    }

    public void ShowDetails(List<PlayerPoints> players)
    {
        rule.ShowDetails(players, Kyoutaku);
    }
}
