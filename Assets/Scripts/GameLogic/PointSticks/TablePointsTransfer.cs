using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine; // 用于 Debug.Log

/// <summary>
/// 点棒交接与找零逻辑（最终修正版，保证点数守恒，并输出详细日志）
/// </summary>
public static class TablePointsTransfer
{
    // ========= 支付与组合 =========
    public static bool CanPayExact(Dictionary<int, int> sticks, int amount, bool mustKeep1000 = true)
    {
        return PayExact(sticks, amount, mustKeep1000) != null;
    }

    public static Dictionary<int, int> PayExact(Dictionary<int, int> sticks, int amount, bool mustKeep1000 = true)
    {
        var keys = sticks.Keys.OrderByDescending(x => x).ToList();
        var combo = new Dictionary<int, int>();
        foreach (var k in keys) combo[k] = 0;

        if (DFS(0, amount)) return combo;
        return null;

        bool DFS(int index, int remain)
        {
            if (remain == 0) return true;
            if (index >= keys.Count) return false;

            int s = keys[index];
            int maxUse = Math.Min(sticks[s], remain / s);

            if (s == 1000 && mustKeep1000)
                maxUse = Math.Min(Math.Max(sticks[s] - 1, 0), maxUse);

            for (int use = maxUse; use >= 0; use--)
            {
                combo[s] = use;
                if (DFS(index + 1, remain - s * use))
                    return true;
            }
            combo[s] = 0;
            return false;
        }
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

        var candidates = new List<(int steps, int moveSum, int otherPlayers,
                                   Dictionary<int, int> cur, List<Dictionary<int, int>> others, List<string> path)>();
        int minStep = int.MaxValue;

        while (heap.Count > 0)
        {
            var (steps, moveSum, path, state) = heap.Dequeue();
            var (curSticks, otherSticks) = (Clone(state.Item1), state.Item2.Select(Clone).ToList());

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
                        .Count(s => s.Any(kv => kv.Value != others[otherSticks.IndexOf(s)].PointStick.Sticks[kv.Key]));
                    candidates.Add((steps, moveSum, otherPlayers, curSticks, otherSticks, path));
                }
                continue;
            }

            if (steps > 20) continue;

            for (int i = 0; i < otherSticks.Count; i++)
            {
                foreach (var big in ExchangeTargets.Keys)
                {
                    if (!curSticks.ContainsKey(big) || curSticks[big] <= 0) continue;

                    foreach (var (small, qty) in ExchangeTargets[big])
                    {
                        if (!otherSticks[i].ContainsKey(small) || otherSticks[i][small] < qty)
                            continue;

                        var newCur = Clone(curSticks);
                        var newOthers = otherSticks.Select(Clone).ToList();

                        newCur[big]--;
                        if (!newCur.ContainsKey(small)) newCur[small] = 0;
                        newCur[small] += qty;

                        newOthers[i][small] -= qty;
                        if (!newOthers[i].ContainsKey(big)) newOthers[i][big] = 0;
                        newOthers[i][big]++;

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

        var best = candidates
            .OrderBy(c => c.otherPlayers)
            .ThenBy(c => c.moveSum)
            .First();

        return (best.cur, best.others, best.path);
    }

    // ========= 支付与补充 =========
    public static Dictionary<int, int> PayPoints(PlayerPoints payer, int amount, List<PlayerPoints> others, bool mustKeep1000 = true)
    {
        int beforePayer = payer.TotalPoints();
        bool autoMustKeep1000 = mustKeep1000 && payer.TotalPoints() - amount >= 1000;

        // ✅ 尝试直接支付
        var combo = PayExact(payer.PointStick.Sticks, amount, autoMustKeep1000);
        if (combo != null)
        {
            ApplyPayment(payer.PointStick, combo);
            CheckPaymentConsistency(beforePayer, payer, amount, "直接支付");
            return combo;
        }

        // ✅ 尝试换棒
        (var finalSticks, var finalOthers, var exchanges) =
            SearchOptimalExchange(payer, others, s => CanPayExact(s, amount, autoMustKeep1000));

        if (finalSticks == null)
            throw new Exception($"{payer.Name} 无法支付 {amount}");

        payer.PointStick.Sticks = finalSticks;
        for (int i = 0; i < others.Count; i++)
            others[i].PointStick.Sticks = finalOthers[i];

        if (exchanges?.Count > 0)
        {
            Debug.Log("[找零日志] " + string.Join(", ", exchanges));
            PrintStickChanges(payer, others, "找零后状态");
        }

        var finalCombo = PayExact(payer.PointStick.Sticks, amount, autoMustKeep1000);
        if (finalCombo == null)
            throw new Exception($"找零后无法支付：{payer.Name}");

        ApplyPayment(payer.PointStick, finalCombo);
        CheckPaymentConsistency(beforePayer, payer, amount, "找零后支付");

        return finalCombo;
    }
public static void Ensure1000(List<PlayerPoints> players)
{
    foreach (var p in players)
    {
        if (!p.PointStick.Sticks.ContainsKey(1000) || p.PointStick.Sticks[1000] == 0)
        {
                if (p.TotalPoints() < 1000)
                    continue;
            Debug.Log($"[Ensure1000] {p.Name} 缺少1000棒，尝试交换补足");

            var others = players.Where(x => x != p).ToList();

            foreach (var other in others)
            {
                // 必须保证对方至少留1根1000
                while ((!p.PointStick.Sticks.ContainsKey(1000) || p.PointStick.Sticks[1000] == 0) &&
                       other.PointStick.Sticks.ContainsKey(1000) && other.PointStick.Sticks[1000] > 1)
                {
                    int have500 = p.PointStick.Sticks.ContainsKey(500) ? p.PointStick.Sticks[500] : 0;
                    int have100 = p.PointStick.Sticks.ContainsKey(100) ? p.PointStick.Sticks[100] : 0;

                    // ✅ 1. 2×500 ↔ 1×1000
                    if (have500 >= 2)
                    {
                        p.PointStick.Sticks[500] -= 2;
                        if (!p.PointStick.Sticks.ContainsKey(1000)) p.PointStick.Sticks[1000] = 0;
                        p.PointStick.Sticks[1000]++;

                        other.PointStick.Sticks[1000]--;
                        if (!other.PointStick.Sticks.ContainsKey(500)) other.PointStick.Sticks[500] = 0;
                        other.PointStick.Sticks[500] += 2;

                        Debug.Log($"[强制交换] {p.Name} 用2×500换{other.Name}的1×1000");
                        continue;
                    }

                    // ✅ 2. 1×500 + 5×100 ↔ 1×1000
                    if (have500 >= 1 && have100 >= 5)
                    {
                        p.PointStick.Sticks[500]--;
                        p.PointStick.Sticks[100] -= 5;
                        if (!p.PointStick.Sticks.ContainsKey(1000)) p.PointStick.Sticks[1000] = 0;
                        p.PointStick.Sticks[1000]++;

                        other.PointStick.Sticks[1000]--;
                        if (!other.PointStick.Sticks.ContainsKey(500)) other.PointStick.Sticks[500] = 0;
                        other.PointStick.Sticks[500]++;
                        if (!other.PointStick.Sticks.ContainsKey(100)) other.PointStick.Sticks[100] = 0;
                        other.PointStick.Sticks[100] += 5;

                        Debug.Log($"[强制交换] {p.Name} 用1×500+5×100换{other.Name}的1×1000");
                        continue;
                    }

                    // ✅ 3. 10×100 ↔ 1×1000
                    if (have100 >= 10)
                    {
                        p.PointStick.Sticks[100] -= 10;
                        if (!p.PointStick.Sticks.ContainsKey(1000)) p.PointStick.Sticks[1000] = 0;
                        p.PointStick.Sticks[1000]++;

                        other.PointStick.Sticks[1000]--;
                        if (!other.PointStick.Sticks.ContainsKey(100)) other.PointStick.Sticks[100] = 0;
                        other.PointStick.Sticks[100] += 10;

                        Debug.Log($"[强制交换] {p.Name} 用10×100换{other.Name}的1×1000");
                        continue;
                    }
                    

                    // ✅ 5. 尝试换大棒：1×10000 ↔ 5000*2
                    if (p.PointStick.Sticks.ContainsKey(10000) && p.PointStick.Sticks[10000] > 0 &&
                        other.PointStick.Sticks[5000] >= 2)
                    {
                        p.PointStick.Sticks[10000]--;
                        if (!p.PointStick.Sticks.ContainsKey(1000)) p.PointStick.Sticks[1000] = 0;
                        p.PointStick.Sticks[5000] += 2;

                        other.PointStick.Sticks[5000] -= 2;
                        if (!other.PointStick.Sticks.ContainsKey(10000)) other.PointStick.Sticks[10000] = 0;
                        other.PointStick.Sticks[10000]++;

                        Debug.Log($"[强制交换] {p.Name} 用1×10000换{other.Name}的2x5000");
                    }

                    // ✅ 4. 尝试换大棒：1×5000 ↔ 5×1000
                        if (p.PointStick.Sticks.ContainsKey(5000) && p.PointStick.Sticks[5000] > 0 &&
                            other.PointStick.Sticks[1000] > 5)
                        {
                            p.PointStick.Sticks[5000]--;
                            if (!p.PointStick.Sticks.ContainsKey(1000)) p.PointStick.Sticks[1000] = 0;
                            p.PointStick.Sticks[1000] += 5;

                            other.PointStick.Sticks[1000] -= 5;
                            if (!other.PointStick.Sticks.ContainsKey(5000)) other.PointStick.Sticks[5000] = 0;
                            other.PointStick.Sticks[5000]++;

                            Debug.Log($"[强制交换] {p.Name} 用1×5000换{other.Name}的5×1000");
                            continue;
                        }


                    break; // 这家换不了就找下一家
                }

                if (p.PointStick.Sticks.ContainsKey(1000) && p.PointStick.Sticks[1000] > 0)
                    break;
            }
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

    private static void CheckPaymentConsistency(int beforePayer, PlayerPoints payer, int paid, string stage)
    {
        int afterPayer = payer.TotalPoints();
        if (beforePayer - afterPayer != paid)
        {
            Debug.LogError($"❌ 点数异常[{stage}] {payer.Name} 应支付 {paid}，实际 {beforePayer - afterPayer}");
            throw new Exception($"点数异常[{stage}]");
        }
    }

    private static void PrintStickChanges(PlayerPoints payer, List<PlayerPoints> others, string stage)
    {
        string PayerSticks = string.Join(", ", payer.PointStick.Sticks.OrderBy(kv => kv.Key)
            .Select(kv => $"{kv.Key}:{kv.Value}"));
        Debug.Log($"[{stage}] {payer.Name} | {PayerSticks}");

        foreach (var o in others)
        {
            string sticks = string.Join(", ", o.PointStick.Sticks.OrderBy(kv => kv.Key)
                .Select(kv => $"{kv.Key}:{kv.Value}"));
            Debug.Log($"[{stage}] {o.Name} | {sticks}");
        }
    }
}
