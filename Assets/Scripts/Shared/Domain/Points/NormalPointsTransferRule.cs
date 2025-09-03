using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class NormalPointsTransferRule : IPointsTransferRule
{
    public void SettleRon(List<PlayerPoints> players, PlayerPoints loser, PlayerPoints winner, int points, KyoutakuManager kyoutaku)
    {
        if (kyoutaku.KyoutakuSticks > 0)
        {
            winner.PointStick.Sticks[1000] += kyoutaku.KyoutakuSticks;
            Debug.Log($"[场供] {winner.Name} 获得场供 {kyoutaku.KyoutakuSticks} 根1000棒");
            kyoutaku.Clear();
        }
        TablePointsTransfer.SettleRon(players, loser, winner, points);
    }

    public void SettleTsumo(List<PlayerPoints> players, PlayerPoints winner, int tsumoKo, int tsumoOya, string oyaName, KyoutakuManager kyoutaku)
    {
        if (kyoutaku.KyoutakuSticks > 0)
        {
            winner.PointStick.Sticks[1000] += kyoutaku.KyoutakuSticks;
            Debug.Log($"[场供] {winner.Name} 获得场供 {kyoutaku.KyoutakuSticks} 根1000棒");
            kyoutaku.Clear();
        }
        TablePointsTransfer.SettleTsumo(players, winner, tsumoKo, tsumoOya, oyaName);
    }

    public void SettleRyukyoku(List<PlayerPoints> players, List<PlayerPoints> tenpaiPlayers, KyoutakuManager kyoutaku)
    {
        int tenpaiCount = tenpaiPlayers.Count;
        if (tenpaiCount == 0 || tenpaiCount == 4) return;

        var notenPlayers = players.Except(tenpaiPlayers).ToList();

        if (tenpaiCount == 1)
        {
            var winner = tenpaiPlayers.First();
            foreach (var p in notenPlayers)
            {
                var pay = TablePointsTransfer.PayPoints(p, 1000, players.Where(x => x != p).ToList());
                TablePointsTransfer.ReceivePayment(winner.PointStick, pay);
            }
        }
        else if (tenpaiCount == 2)
        {
            for (int i = 0; i < 2; i++)
            {
                var winner = tenpaiPlayers[i];
                var payer = notenPlayers[i];
                var pay = TablePointsTransfer.PayPoints(payer, 1500, players.Where(x => x != payer).ToList());
                TablePointsTransfer.ReceivePayment(winner.PointStick, pay);
            }
        }
        else if (tenpaiCount == 3)
        {
            var payer = notenPlayers.First();
            foreach (var w in tenpaiPlayers)
            {
                var pay = TablePointsTransfer.PayPoints(payer, 1000, players.Where(x => x != payer).ToList());
                TablePointsTransfer.ReceivePayment(w.PointStick, pay);
            }
        }
    }

    public void ShowDetails(List<PlayerPoints> players, KyoutakuManager kyoutaku)
    {
        Debug.Log("===== 点棒与场供详情 =====");
        foreach (var p in players)
            Debug.Log(p);
        Debug.Log($"场供：{kyoutaku.KyoutakuSticks} 根1000棒（{kyoutaku.GetTotalPoints()}点）");
        Debug.Log($"总点数：{players.Sum(p => p.TotalPoints()) + kyoutaku.GetTotalPoints()}");
    }
}
