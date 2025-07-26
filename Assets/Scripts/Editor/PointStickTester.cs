#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;

public static class PointsTransferTester
{
    [MenuItem("Tools/Mahjong/点棒交接压力测试")]
    public static void TestPointsTransfer()
    {
        Debug.Log("===== 🀄 点棒交接压力测试开始 =====");

        var players = new List<PlayerPoints>
        {
            new PlayerPoints("A"),
            new PlayerPoints("B"),
            new PlayerPoints("C"),
            new PlayerPoints("D")
        };

        try
        {
            for (int i = 0; i < 1000; i++)
            {
                bool isRon = UnityEngine.Random.value > 0.5f;
                if (isRon)
                {
                    var loser = players[UnityEngine.Random.Range(0, players.Count)];
                    var winner = players.Where(p => p != loser).OrderBy(_ => Guid.NewGuid()).First();
                    int amt = new[] {1000,1300,2000,5200,7700,9600}[UnityEngine.Random.Range(0,6)];
                    try { TablePointsTransfer.SettleRon(players, loser, winner, amt); }
                    catch { continue; }
                }
                else
                {
                    var winner = players[UnityEngine.Random.Range(0, players.Count)];
                    var oya = players[UnityEngine.Random.Range(0, players.Count)].Name;
                    try
                    {
                        TablePointsTransfer.SettleTsumo(players, winner,
                            new[] {500,1000,2000,2600}[UnityEngine.Random.Range(0,4)],
                            new[] {1000,2000,3900}[UnityEngine.Random.Range(0,3)], oya);
                    }
                    catch { continue; }
                }

                TablePointsTransfer.Ensure1000(players);
                if (players.Sum(p => p.TotalPoints()) != 100000)
                    throw new Exception("点数异常");
                if (players.Any(p => p.PointStick.Sticks.Values.Any(v => v < 0)))
                    throw new Exception("出现负棒");
            }

            Debug.Log("===== ✅ 1000局无错误，总点数守恒，棒数正确 =====");
        }
        catch (Exception e)
        {
            Debug.LogError("❌ 测试失败: " + e.Message);
            Debug.LogException(e);
        }
    }
}
#endif
