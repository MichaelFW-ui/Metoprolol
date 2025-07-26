using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine; // 用于 Debug.Log

/// <summary>
/// 点棒交接与找零逻辑
/// </summary>
public static class TablePointsTransfer
{
    // ========= 支付与组合 =========
    public static bool CanPayExact(Dictionary<int, int> sticks, int amount, bool mustKeep1000 = true)
    {
        int remain = amount;
        foreach (var s in sticks.Keys.OrderByDescending(x => x))
        {
            int use = Math.Min(sticks[s], remain / s);
            if (s == 1000 && mustKeep1000)
                use = Math.Min(Math.Max(sticks[s] - 1, 0), remain / s);
            remain -= s * use;
        }
        return remain == 0;
    }

    public static Dictionary<int, int> PayExact(Dictionary<int, int> sticks, int amount, bool mustKeep1000 = true)
    {
        int remain = amount;
        var combo = new Dictionary<int, int>();
        foreach (var s in sticks.Keys.OrderByDescending(x => x))
        {
            int use = Math.Min(sticks[s], remain / s);
            if (s == 1000 && mustKeep1000)
                use = Math.Min(Math.Max(sticks[s] - 1, 0), remain / s);
            combo[s] = use;
            remain -= s * use;
        }
        return remain == 0 ? combo : null;
    }

    public static void ApplyPayment(PointStick stick, Dictionary<int, int> combo)
    {
        foreach (var kv in combo)
            stick.Sticks[kv.Key] -= kv.Value;
    }

    public static void ReceivePayment(PointStick stick, Dictionary<int, int> combo)
    {
        foreach (var kv in combo)
            stick.Sticks[kv.Key] += kv.Value;
    }

    // ========= 交换规则 =========
    public static readonly Dictionary<int, List<(int, int)>> ExchangeTargets = new Dictionary<int, List<(int, int)>>
    {
        {1000, new List<(int, int)>{(500,2)}},
        {500, new List<(int, int)>{(100,5)}},
        {5000, new List<(int, int)>{(1000,5)}},
        {10000, new List<(int, int)>{(5000,2)}}
    };

    // ========= 全局最优搜索 =========
    public static (Dictionary<int, int> cur, List<Dictionary<int, int>> others, List<string> path)
    SearchOptimalExchange(PlayerPoints player, List<PlayerPoints> others, Func<Dictionary<int, int>, bool> checkFunc)
    {
        var startState = (
            Clone(player.PointStick.Sticks),
            others.Select(o => Clone(o.PointStick.Sticks)).ToList()
        );

        var visited = new HashSet<string>();
        var heap = new SimplePriorityQueue<(int steps, int moveSum, List<string> path,
                                           (Dictionary<int, int>, List<Dictionary<int, int>>) state)>();

        heap.Enqueue((0, 0, new List<string>(), startState), (0, 0));

        // ==== 新增：记录所有符合条件的最优候选 ====
        var candidates = new List<(int steps, int moveSum, int otherPlayers,
                                   Dictionary<int, int> cur, List<Dictionary<int, int>> others, List<string> path)>();
        int minStep = int.MaxValue;

        while (heap.Count > 0)
        {
            var (steps, moveSum, path, state) = heap.Dequeue();
            var (curSticks, otherSticks) = (Clone(state.Item1), state.Item2.Select(Clone).ToList());

            if (curSticks.Values.Any(v => v < 0) || otherSticks.Any(s => s.Values.Any(v => v < 0)))
                continue;

            string key = MakeKey(curSticks, otherSticks);
            if (visited.Contains(key)) continue;
            visited.Add(key);

            if (checkFunc(curSticks))
            {
                if (steps < minStep)
                {
                    minStep = steps;
                    candidates.Clear();
                }
                if (steps == minStep)
                {
                    int otherPlayers = otherSticks
                        .Select((s, i) => s)
                        .Count(s => s.Any(kv => kv.Value != others[otherSticks.IndexOf(s)].PointStick.Sticks[kv.Key]));

                    candidates.Add((steps, moveSum, otherPlayers, curSticks, otherSticks, path));
                }
                continue;
            }

            if (steps > 6) continue;

            for (int i = 0; i < otherSticks.Count; i++)
            {
                foreach (var big in ExchangeTargets.Keys)
                {
                    if (!curSticks.ContainsKey(big) || curSticks[big] <= 0) continue;
                    foreach (var (small, qty) in ExchangeTargets[big])
                    {
                        if (!otherSticks[i].ContainsKey(small) || otherSticks[i][small] < qty) continue;

                        var newCur = Clone(curSticks);
                        var newOthers = otherSticks.Select(Clone).ToList();

                        newCur[big]--;
                        if (!newCur.ContainsKey(small)) newCur[small] = 0;
                        newCur[small] += qty;

                        newOthers[i][small] -= qty;
                        if (!newOthers[i].ContainsKey(big)) newOthers[i][big] = 0;
                        newOthers[i][big]++;

                        if (newCur.Values.Any(v => v < 0) || newOthers.Any(s => s.Values.Any(v => v < 0))) continue;

                        var newPath = new List<string>(path)
                    {
                        $"{player.Name}->{others[i].Name} {big}换{qty}x{small}"
                    };

                        heap.Enqueue((steps + 1, moveSum + big + small * qty, newPath, (newCur, newOthers)),
                                     (steps + 1, moveSum + big + small * qty));
                    }
                }
            }
        }

        if (candidates.Count == 0) return (null, null, null);

        // ==== 从候选中选最优 ====
        var best = candidates
            .OrderBy(c => c.otherPlayers) // ✅ 优先其他玩家数最少
            .ThenBy(c => c.moveSum)       // ✅ 再按金额流动最小
            .First();

        return (best.cur, best.others, best.path);
    }


    // ========= 支付与补充 =========
    public static Dictionary<int, int> PayPoints(PlayerPoints payer, int amount, List<PlayerPoints> others, bool mustKeep1000 = true)
    {
        if (amount > payer.TotalPoints())
            throw new Exception($"{payer.Name} 点数不足，无法支付 {amount}");

        var combo = PayExact(payer.PointStick.Sticks, amount, mustKeep1000);
        if (combo != null)
        {
            ApplyPayment(payer.PointStick, combo);
            return combo;
        }

        (var finalSticks, var finalOthers, var exchanges) =
            SearchOptimalExchange(payer, others, s => CanPayExact(s, amount, mustKeep1000));

        if (finalSticks == null)
            throw new Exception($"{payer.Name} 无法支付 {amount}");

        payer.PointStick.Sticks = finalSticks;
        for (int i = 0; i < others.Count; i++)
            others[i].PointStick.Sticks = finalOthers[i];

        if (exchanges?.Count > 0)
            Debug.Log("[找零日志] " + string.Join(", ", exchanges));

        combo = PayExact(payer.PointStick.Sticks, amount, mustKeep1000);
        ApplyPayment(payer.PointStick, combo);
        return combo;
    }

    public static void Ensure1000(List<PlayerPoints> players)
    {
        foreach (var p in players)
        {
            if (!p.PointStick.Sticks.ContainsKey(1000) || p.PointStick.Sticks[1000] == 0)
            {
                var others = players.Where(x => x != p).ToList();
                (var finalSticks, var finalOthers, var exchanges) =
                    SearchOptimalExchange(p, others, s => s.ContainsKey(1000) && s[1000] > 0);

                if (finalSticks == null) continue;

                p.PointStick.Sticks = finalSticks;
                for (int i = 0; i < others.Count; i++)
                    others[i].PointStick.Sticks = finalOthers[i];

                if (exchanges?.Count > 0)
                    Debug.Log("[补充1000棒日志] " + string.Join(", ", exchanges));
            }
        }
    }

    public static void SettleRon(List<PlayerPoints> players, PlayerPoints loser, PlayerPoints winner, int points)
    {
        var pay = PayPoints(loser, points, players.Where(p => p != loser).ToList());
        ReceivePayment(winner.PointStick, pay);
    }

    public static void SettleTsumo(List<PlayerPoints> players, PlayerPoints winner, int tsumoKo, int tsumoOya, string oyaName)
    {
        foreach (var p in players)
        {
            if (p == winner) continue;
            int amt = p.Name == oyaName ? tsumoOya : tsumoKo;
            var pay = PayPoints(p, amt, players.Where(x => x != p).ToList());
            ReceivePayment(winner.PointStick, pay);
        }
    }

    // ========= 工具 =========
    public static Dictionary<int, int> Clone(Dictionary<int, int> d) =>
        d.ToDictionary(kv => kv.Key, kv => kv.Value);

    public static string MakeKey(Dictionary<int, int> cur, List<Dictionary<int, int>> others)
    {
        string c = string.Join(",", cur.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}:{kv.Value}"));
        string o = string.Join("|", others.Select(s =>
            string.Join(",", s.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}:{kv.Value}"))));
        return c + "||" + o;
    }
}
