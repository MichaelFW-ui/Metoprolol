using System.Collections.Generic;

/// <summary>
/// 这套Context然后使用不同的rule的方法需要了解一下。
/// 如果是我的话，我可能会写出来TablePointTransfer之后，写两个不同的Context类型了，
/// 都带场供，一个没有黑棒，一个有黑棒。
/// 但是这里把场供的context和规则分开了。
/// 而规则又需要特定的规范，Ron, Tsumo, Ryoukyoku的处理等，所以用了Interface。
/// 因此一共是这么几个文件，PointsTransferContext, KyoutakuManager, IPointsTransferRule(带着两个Normal和Debt)
/// 以及最重要的,TablePointsTransfer以及TablePointsTransferWithDebt。
/// 其实TablePointsTransfer就写了最重要的部分，但是是static的
/// 两个Rule则是合并了他们与KyoutakuManager
/// IPointsTransferRule是接口，
/// PointsTransferContext是最终的Context。
/// </summary>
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
