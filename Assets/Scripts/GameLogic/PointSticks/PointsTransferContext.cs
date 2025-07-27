using System;
using System.Collections.Generic;
using UnityEngine;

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
    private int max5000Split = 0;

    public PointsTransferContext(IPointsTransferRule rule)
    {
        this.rule = rule;
    }

    public void SettleRon(List<PlayerPoints> players, PlayerPoints loser, PlayerPoints winner, int points)
    {
        rule.SettleRon(players, loser, winner, points, Kyoutaku);
        while (max5000Split > 0)
        {
            Merge1000Sticks(players);
        }
    }

    public void SettleTsumo(List<PlayerPoints> players, PlayerPoints winner, int tsumoKo, int tsumoOya, string oyaName)
    {
        rule.SettleTsumo(players, winner, tsumoKo, tsumoOya, oyaName, Kyoutaku);
        while (max5000Split > 0)
        {
            Merge1000Sticks(players);
        }
    }

    public void SettleRyukyoku(List<PlayerPoints> players, List<PlayerPoints> tenpaiPlayers)
    {
        rule.SettleRyukyoku(players, tenpaiPlayers, Kyoutaku);
    }

    public void ShowDetails(List<PlayerPoints> players)
    {
        rule.ShowDetails(players, Kyoutaku);
    }

    /// <summary>
    /// 处理立直点棒结算
    /// </summary>
    public void SettleRiichi(List<PlayerPoints> players, PlayerPoints riichiPlayer)
    {
        // 确保玩家有1000点棒
        if (!riichiPlayer.PointStick.Sticks.ContainsKey(1000) || riichiPlayer.PointStick.Sticks[1000] < 1)
        {
            TablePointsTransfer.Ensure1000(players);
        }

        // 扣除玩家1000点棒
        if (riichiPlayer.PointStick.Sticks[1000] >= 1)
        {
            riichiPlayer.PointStick.Sticks[1000]--;
            Kyoutaku.AddStick();
        }
        else
        {
            throw new Exception($"{riichiPlayer.Name} 无法支付立直棒1000点");
        }

        // 当场供达到5的倍数时，增加需要拆分的5000点棒数量
        if (Kyoutaku.KyoutakuSticks % 5 == 0 && Kyoutaku.KyoutakuSticks > 0)
        {
            max5000Split += 1; // 每满5根增加一次拆分机会
            Debug.Log($"[场供调整] 当前场供数: {Kyoutaku.KyoutakuSticks}, 新增拆分机会, 当前总拆分机会: {max5000Split}");
            
            // 立即执行拆分
            foreach (var player in players)
            {
                if (player.PointStick.Sticks.ContainsKey(5000) && player.PointStick.Sticks[5000] > 0)
                {
                    player.PointStick.Sticks[5000] -= 1;
                    if (!player.PointStick.Sticks.ContainsKey(1000))
                        player.PointStick.Sticks[1000] = 0;
                    player.PointStick.Sticks[1000] += 5;
                    Debug.Log($"[场供调整] {player.Name} 的1根5000点棒拆分为5根1000点棒");
                    break;
                }
            }
        }
    }

    /// <summary>
    /// 检查和牌时合并1000点棒(当数量>=6时合并为5000点棒)
    /// </summary>
    private void Merge1000Sticks(List<PlayerPoints> players)
    {
        foreach (var player in players)
        {
            if (player.PointStick.Sticks.ContainsKey(1000) &&
                player.PointStick.Sticks[1000] >= 6)
            {
                player.PointStick.Sticks[1000] -= 5;
                if (!player.PointStick.Sticks.ContainsKey(5000))
                    player.PointStick.Sticks[5000] = 0;
                player.PointStick.Sticks[5000] += 1;
                Debug.Log($"[点棒合并] {player.Name} 将5根1000点棒合并为1根5000点棒");
                break; // 每次只合并一组
            }
        }
        max5000Split -= 1;
    }
}
