using System;
using System.Collections.Generic;
using System.Linq;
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

    // ✅ 保存最新一次结算的点棒交接记录
    public TransferResult LastTransferResult { get; private set; }

    public PointsTransferContext(IPointsTransferRule rule)
    {
        this.rule = rule;
    }

    public void SettleRon(List<PlayerPoints> players, PlayerPoints loser, PlayerPoints winner, int points)
    {
        var initial = Snapshot(players);
        rule.SettleRon(players, loser, winner, points, Kyoutaku);
        LastTransferResult = GenerateTransfers(initial, players);
        // 合并是偷偷的。在这之前，点棒交接的历史必须保持点棒数量总和不变。
        while (max5000Split > 0) Merge1000Sticks(players);

    }

    public void SettleTsumo(List<PlayerPoints> players, PlayerPoints winner, int tsumoKo, int tsumoOya, string oyaName)
    {
        var initial = Snapshot(players);
        rule.SettleTsumo(players, winner, tsumoKo, tsumoOya, oyaName, Kyoutaku);
        LastTransferResult = GenerateTransfers(initial, players);
        while (max5000Split > 0) Merge1000Sticks(players);

    }

    public void SettleRyukyoku(List<PlayerPoints> players, List<PlayerPoints> tenpaiPlayers)
    {
        var initial = Snapshot(players);
        rule.SettleRyukyoku(players, tenpaiPlayers, Kyoutaku);
        LastTransferResult = GenerateTransfers(initial, players);

    }

    public void ShowDetails(List<PlayerPoints> players)
    {
        rule.ShowDetails(players, Kyoutaku);

        if (LastTransferResult != null)
        {
            Debug.Log("===== ✅ 本次点棒交接明细 =====");
            foreach (var t in LastTransferResult.LoserToWinnerTransfers)
                Debug.Log($"[支付] {t.From} → {t.To}: {t.Denom}×{t.Count}");
            foreach (var t in LastTransferResult.WinnerToLoserTransfers)
                Debug.Log($"[找钱] {t.From} → {t.To}: {t.Denom}×{t.Count}");
        }
    }

    public void SettleRiichi(List<PlayerPoints> players, PlayerPoints riichiPlayer)
    {
        Debug.Log($"{riichiPlayer}");
        if (!riichiPlayer.PointStick.Sticks.ContainsKey(1000) || riichiPlayer.PointStick.Sticks[1000] < 1)
        {
            Debug.Log("Trying to Ensure 1000 for all");
            TablePointsTransfer.Ensure1000(players);
            Debug.Log($"补充之后{riichiPlayer}");
        }

        if (riichiPlayer.PointStick.Sticks[1000] >= 1)
        {
            riichiPlayer.PointStick.Sticks[1000]--;
            Kyoutaku.AddStick();
        }
        else
        {
            Debug.Log("为了简化逻辑，直接凭空换了。这种情况非常少见。到这里的唯一可能就是有5000点棒，但是没人能换开，因为1000点棒都在场供了。");
            max5000Split += 1;
            riichiPlayer.PointStick.Sticks[5000] -= 1;
            if (!riichiPlayer.PointStick.Sticks.ContainsKey(1000))
                riichiPlayer.PointStick.Sticks[1000] = 0;
            riichiPlayer.PointStick.Sticks[1000] += 5;
            Debug.Log($"[场供调整] {riichiPlayer.Name} 的1根5000点棒拆分为5根1000点棒");
            riichiPlayer.PointStick.Sticks[1000]--;
            Kyoutaku.AddStick();
            // throw new Exception($"{riichiPlayer.Name} 无法支付立直棒1000点");
        }

        if (Kyoutaku.KyoutakuSticks % 5 == 0 && Kyoutaku.KyoutakuSticks > 0)
        {
            max5000Split += 1;
            Debug.Log($"[场供调整] 当前场供数: {Kyoutaku.KyoutakuSticks}, 新增拆分机会, 当前总拆分机会: {max5000Split}");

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
                break;
            }
        }
        max5000Split -= 1;
    }

    // ========= 快照与两阶段转移 =========
    private List<PlayerPoints> Snapshot(List<PlayerPoints> players)
    {
        return players.Select(p => p.Clone()).ToList(); // 你需要在 PlayerPoints 中实现 Clone()
    }

    private TransferResult GenerateTransfers(List<PlayerPoints> initial, List<PlayerPoints> final)
    {
        var loserToWinner = new List<TransferRecord>();
        var winnerToLoser = new List<TransferRecord>();

        // 1. delta
        var delta = new Dictionary<string, Dictionary<int, int>>();
        for (int i = 0; i < initial.Count; i++)
        {
            var name = initial[i].Name;
            delta[name] = new Dictionary<int, int>();
            foreach (var denom in initial[i].PointStick.Sticks.Keys
                                        .Union(final[i].PointStick.Sticks.Keys))
            {
                int init = initial[i].PointStick.Sticks.ContainsKey(denom)
                    ? initial[i].PointStick.Sticks[denom] : 0;
                int fin = final[i].PointStick.Sticks.ContainsKey(denom)
                    ? final[i].PointStick.Sticks[denom] : 0;
                delta[name][denom] = fin - init;
            }
        }

        var winners = delta.Where(d => d.Value.Values.Sum() > 0).ToDictionary(d => d.Key, d => d.Value);
        var losers = delta.Where(d => d.Value.Values.Sum() < 0).ToDictionary(d => d.Key, d => d.Value);

        // 2. 第一阶段：输家支付赢家需求
        foreach (var loser in losers)
        {
            foreach (var denom in loser.Value.Keys.OrderByDescending(d => d))
            {
                while (loser.Value[denom] < 0)
                {
                    var winner = winners
                        .FirstOrDefault(w => w.Value.ContainsKey(denom) && w.Value[denom] > 0);
                    if (winner.Key == null) break;

                    int pay = Math.Min(-loser.Value[denom], winner.Value[denom]);
                    loserToWinner.Add(new TransferRecord(loser.Key, winner.Key, denom, pay));
                    loser.Value[denom] += pay;
                    winner.Value[denom] -= pay;
                }
            }
        }

        // 3. 第二阶段：赢家找钱返还输家
        foreach (var winner in winners)
        {
            foreach (var denom in winner.Value.Keys.OrderByDescending(d => d))
            {
                while (winner.Value[denom] > 0)
                {
                    var targetLoser = losers
                        .FirstOrDefault(l => l.Value.ContainsKey(denom) && l.Value[denom] < 0);
                    if (targetLoser.Key == null) break;

                    int refund = Math.Min(winner.Value[denom], -targetLoser.Value[denom]);
                    winnerToLoser.Add(new TransferRecord(winner.Key, targetLoser.Key, denom, refund));
                    winner.Value[denom] -= refund;
                    targetLoser.Value[denom] += refund;
                }
            }
        }

        return new TransferResult(loserToWinner, winnerToLoser);
    }
}

// ========= 辅助类 =========
public class TransferResult
{
    public List<TransferRecord> LoserToWinnerTransfers { get; }
    public List<TransferRecord> WinnerToLoserTransfers { get; }

    public TransferResult(List<TransferRecord> lw, List<TransferRecord> wl)
    {
        LoserToWinnerTransfers = lw;
        WinnerToLoserTransfers = wl;
    }
}

public class TransferRecord
{
    public string From;
    public string To;
    public int Denom;
    public int Count;

    public TransferRecord(string from, string to, int denom, int count)
    {
        From = from;
        To = to;
        Denom = denom;
        Count = count;
    }
}
