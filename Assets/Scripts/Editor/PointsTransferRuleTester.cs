#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;

public static class PointsTransferRuleTester
{
    [MenuItem("Tools/Mahjong/普通规则压力测试(全量日志)")]
    public static void TestNormalRule() => RunTest(new NormalPointsTransferRule());

    [MenuItem("Tools/Mahjong/黑点棒规则压力测试(全量日志)")]
    public static void TestDebtRule() => RunTest(new DebtPointsTransferRule());

    private static void RunTest(IPointsTransferRule rule)
    {
        Debug.Log($"===== 🀄 {rule.GetType().Name} 压力测试开始 =====");

        var players = new List<PlayerPoints>
        {
            new PlayerPoints("A"),
            new PlayerPoints("B"),
            new PlayerPoints("C"),
            new PlayerPoints("D")
        };

        var context = new PointsTransferContext(rule);
        bool isDebtRule = rule is DebtPointsTransferRule;

        try
        {
            for (int i = 0; i < 500; i++)
            {
                Debug.Log($"-------- 第 {i + 1} 局开始 --------");

                // ✅ 场供投入
                foreach (var p in players)
                {
                    if (context.Kyoutaku.KyoutakuSticks < 5 &&
                        UnityEngine.Random.value < 0.1f &&
                        p.PointStick.Sticks.ContainsKey(1000) &&
                        p.PointStick.Sticks[1000] > 0)
                    {
                        try
                        {
                            // var pay = TablePointsTransfer.PayPointsop, 1000, players.Where(x => x != p).ToList());
                            p.PointStick.Sticks[1000] -= 1;
                            context.Kyoutaku.AddStick();
                            Debug.Log($"[场供] {p.Name} 投入 1 根1000棒");
                            PrintPlayersState(players, context);
                        }
                        catch (Exception e)
                        {
                            Debug.LogWarning($"⚠ 场供投入失败：{p.Name} 当前总点数 {p.TotalPoints()} - {e.Message}");
                        }
                    }
                }

                bool isRon = UnityEngine.Random.value > 0.5f;
                if (isRon)
                {
                    var loser = players[UnityEngine.Random.Range(0, players.Count)];
                    var winner = players.Where(p => p != loser).OrderBy(_ => Guid.NewGuid()).First();
                    int amt = new[] { 1000, 1300, 2000, 5200, 7700, 9600 }[UnityEngine.Random.Range(0, 6)];

                    if (!isDebtRule && loser.TotalPoints() < amt)
                        continue;

                    try
                    {
                        context.SettleRon(players, loser, winner, amt);
                        Debug.Log($"[荣和] {loser.Name} → {winner.Name} {amt} 点");
                        PrintPlayersState(players, context);
                    }
                    catch (Exception e)
                    {
                        PrintErrorState(players, context, $"荣和支付失败 {loser.Name}→{winner.Name} {amt} 点", e);
                        throw;
                    }
                }
                else
                {
                    var winner = players[UnityEngine.Random.Range(0, players.Count)];
                    var oya = players[UnityEngine.Random.Range(0, players.Count)].Name;
                    int tsumoKo = new[] { 500, 1000, 2000, 2600 }[UnityEngine.Random.Range(0, 4)];
                    int tsumoOya = new[] { 1000, 2000, 3900 }[UnityEngine.Random.Range(0, 3)];

                    if (!isDebtRule &&
                        players.Any(p => p != winner && p.TotalPoints() < (p.Name == oya ? tsumoOya : tsumoKo)))
                        continue;

                    try
                    {
                        context.SettleTsumo(players, winner, tsumoKo, tsumoOya, oya);
                        Debug.Log($"[自摸] Winner={winner.Name} oya={oya} tsumoKo={tsumoKo} tsumoOya={tsumoOya}");
                        PrintPlayersState(players, context);
                    }
                    catch (Exception e)
                    {
                        PrintErrorState(players, context, $"自摸支付失败 Winner={winner.Name}", e);
                        throw;
                    }
                }

                // ✅ 荒牌流局（普通规则下防止负分）
                if (UnityEngine.Random.value < 0.1f)
                {
                    var tenpaiPlayers = players.Where(_ => UnityEngine.Random.value > 0.5f).ToList();
                    if (!isDebtRule)
                    {
                        if (players.Count == tenpaiPlayers.Count)
                            continue;
                        int pay = 3000 / (players.Count - tenpaiPlayers.Count);
                        bool skip = false;
                        foreach (var p in players.Except(tenpaiPlayers))
                        {
                            if (p.TotalPoints() < pay) { skip = true; break; }
                        }
                        if (skip) continue;
                    }

                    try
                    {
                        context.SettleRyukyoku(players, tenpaiPlayers);
                        Debug.Log($"[荒牌流局] 听牌人数：{tenpaiPlayers.Count} → [{string.Join(",", tenpaiPlayers.Select(t => t.Name))}]");
                        PrintPlayersState(players, context);
                    }
                    catch (Exception e)
                    {
                        PrintErrorState(players, context, $"荒牌流局结算失败", e);
                        throw;
                    }
                }

                TablePointsTransfer.Ensure1000(players);
                PrintPlayersState(players, context);

                int totalPoints = players.Sum(p => p.TotalPoints()) + context.Kyoutaku.GetTotalPoints();
                if (!isDebtRule && totalPoints != 100000)
                {
                    PrintErrorState(players, context, $"总点数异常 {totalPoints}", null);
                    throw new Exception($"点数异常：{totalPoints}");
                }

                if (!isDebtRule)
                {
                    foreach (var pl in players)
                    {
                        if (pl.TotalPoints() < 0)
                            Debug.LogWarning($"⚠ {pl.Name} 负分出现（可能已击飞）");
                    }
                }

                Debug.Log($"-------- 第 {i + 1} 局结束 --------");
            }

            context.ShowDetails(players);
            Debug.Log($"===== ✅ {rule.GetType().Name} 测试通过 =====");
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ 测试失败: {e.Message}");
        }
    }

    /// <summary>
    /// 打印完整的玩家棒子分布与场供
    /// </summary>
    private static void PrintPlayersState(List<PlayerPoints> players, PointsTransferContext context)
    {
        foreach (var p in players)
        {
            string sticks = string.Join(", ", p.PointStick.Sticks.OrderBy(kv => kv.Key)
                .Select(kv => $"{kv.Key}:{kv.Value}"));
            Debug.Log($"[{p.Name}] 总点数={p.TotalPoints()} | 棒子=({sticks})");
        }
        Debug.Log($"[场供] {context.Kyoutaku.KyoutakuSticks} 根 ({context.Kyoutaku.GetTotalPoints()} 点)");

        if (context is { } && context.GetType() == typeof(PointsTransferContext))
        {
            foreach (var p in players)
            {
                int debt = TablePointsTransferWithDebt.GetDebtPoints(p);
                if (debt > 0)
                    Debug.Log($"[黑棒债务] {p.Name}: {debt}点 (净点数 {TablePointsTransferWithDebt.GetNetPoints(p)})");
            }
        }
    }

    /// <summary>
    /// 打印错误状态
    /// </summary>
    private static void PrintErrorState(List<PlayerPoints> players, PointsTransferContext context, string message, Exception e)
    {
        Debug.LogError($"❌ {message}");
        if (e != null) Debug.LogError($"异常信息：{e.Message}");
        PrintPlayersState(players, context);
    }
}
#endif
