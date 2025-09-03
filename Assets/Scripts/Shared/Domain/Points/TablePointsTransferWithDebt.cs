using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 带黑点棒借债规则的点棒交接逻辑（封装 TablePointsTransfer）
/// </summary>
public static class TablePointsTransferWithDebt
{
    private static Dictionary<string, int> debts = new Dictionary<string, int>();

    /// <summary>
    /// 借债逻辑：不足则借黑点棒
    /// </summary>
    private static void BorrowIfNeeded(PlayerPoints payer, int amount)
    {
        if (payer.TotalPoints() >= amount) return;

        int need = Mathf.CeilToInt((amount - payer.TotalPoints()) / 10000f);
        if (!debts.ContainsKey(payer.Name))
            debts[payer.Name] = 0;

        debts[payer.Name] += need;

        if (!payer.PointStick.Sticks.ContainsKey(10000))
            payer.PointStick.Sticks[10000] = 0;

        payer.PointStick.Sticks[10000] += need;

        Debug.Log($"[黑点棒记录] {payer.Name} 借了 {need} 根10000黑棒，总债务：{debts[payer.Name]} 根");
    }

    /// <summary>
    /// 荣和（自动借债）
    /// </summary>
    public static void SafeSettleRon(List<PlayerPoints> players, PlayerPoints loser, PlayerPoints winner, int points)
    {
        BorrowIfNeeded(loser, points);
        TablePointsTransfer.SettleRon(players, loser, winner, points);
    }

    /// <summary>
    /// 自摸（自动借债）
    /// </summary>
    public static void SafeSettleTsumo(List<PlayerPoints> players, PlayerPoints winner, int tsumoKo, int tsumoOya, string oyaName)
    {
        foreach (var p in players)
        {
            if (p == winner) continue;
            int amt = p.Name == oyaName ? tsumoOya : tsumoKo;
            BorrowIfNeeded(p, amt);
        }
        TablePointsTransfer.SettleTsumo(players, winner, tsumoKo, tsumoOya, oyaName);
    }

    /// <summary>
    /// 获取玩家总债务（点数）
    /// </summary>
    public static int GetDebtPoints(PlayerPoints player)
    {
        return debts.ContainsKey(player.Name) ? debts[player.Name] * 10000 : 0;
    }

    /// <summary>
    /// 获取最终结算点数（扣除债务）
    /// </summary>
    public static int GetNetPoints(PlayerPoints player)
    {
        return player.TotalPoints() - GetDebtPoints(player);
    }

    /// <summary>
    /// 打印所有玩家债务与最终结算点
    /// </summary>
    public static void ShowDebts(List<PlayerPoints> players)
    {
        Debug.Log("===== 黑点棒借债记录 =====");
        foreach (var p in players)
        {
            int debt = GetDebtPoints(p);
            Debug.Log($"{p.Name} 债务：{debt} 点，最终结算：{GetNetPoints(p)}");
        }
    }

    /// <summary>
    /// 荒牌流局（自动借债）
    /// </summary>
    public static void SafeSettleRyukyoku(List<PlayerPoints> players, List<PlayerPoints> tenpaiPlayers, KyoutakuManager kyoutaku)
    {
        int tenpaiCount = tenpaiPlayers.Count;
        int notenCount = players.Count - tenpaiCount;
        if (notenCount == 0 || tenpaiCount == 0) return;

        int totalPoints = 3000;
        int payEach = totalPoints / notenCount;
        int receiveEach = totalPoints / tenpaiCount;

        // ✅ 非听牌者支付前，若不足则自动借债
        foreach (var p in players)
        {
            if (!tenpaiPlayers.Contains(p))
            {
                BorrowIfNeeded(p, payEach);
            }
        }

        // ✅ 使用正常结算逻辑（此时 TablePointsTransfer 不会再因点数不足报错）
        new NormalPointsTransferRule().SettleRyukyoku(players, tenpaiPlayers, kyoutaku);

        Debug.Log($"[流局结算] 听牌者{tenpaiCount}人，每人+{receiveEach}；未听牌者{notenCount}人，每人-{payEach}");
    }

}
