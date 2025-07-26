#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;

public static class PointsTransferRuleTester
{
    [MenuItem("Tools/Mahjong/普通规则压力测试")]
    public static void TestNormalRule() => RunTest(new NormalPointsTransferRule());

    [MenuItem("Tools/Mahjong/黑点棒规则压力测试")]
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

        try
        {
            for (int i = 0; i < 500; i++)
            {
                bool isRon = UnityEngine.Random.value > 0.5f;
                if (isRon)
                {
                    var loser = players[UnityEngine.Random.Range(0, players.Count)];
                    var winner = players.Where(p => p != loser).OrderBy(_ => Guid.NewGuid()).First();
                    int amt = new[] {1000,1300,2000,5200,7700,9600}[UnityEngine.Random.Range(0,6)];
                    context.SettleRon(players, loser, winner, amt);
                }
                else
                {
                    var winner = players[UnityEngine.Random.Range(0, players.Count)];
                    var oya = players[UnityEngine.Random.Range(0, players.Count)].Name;
                    context.SettleTsumo(players, winner,
                        new[] {500,1000,2000,2600}[UnityEngine.Random.Range(0,4)],
                        new[] {1000,2000,3900}[UnityEngine.Random.Range(0,3)],
                        oya);
                }

                if (UnityEngine.Random.value < 0.1f) // 偶尔模拟荒牌流局
                {
                    var tenpaiPlayers = players.Where(_ => UnityEngine.Random.value > 0.5f).ToList();
                    context.SettleRyukyoku(players, tenpaiPlayers);
                }

                TablePointsTransfer.Ensure1000(players);

                int totalPoints = players.Sum(p => p.TotalPoints()) + context.Kyoutaku.GetTotalPoints();
                if (totalPoints != 100000)
                    throw new Exception("点数异常：" + totalPoints);
                if (players.Any(p => p.PointStick.Sticks.Values.Any(v => v < 0)))
                    throw new Exception("出现负棒");
            }

            context.ShowDetails(players);
            Debug.Log($"===== ✅ {rule.GetType().Name} 测试通过 =====");
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ 测试失败: {e.Message}");
            Debug.LogException(e);
        }
    }
}
#endif
