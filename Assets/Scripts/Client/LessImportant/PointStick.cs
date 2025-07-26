using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 表示一名玩家所持有的所有点棒
/// </summary>
public class PointStick
{
    public Dictionary<int, int> Sticks { get; set; }

    public PointStick()
    {
        Sticks = new Dictionary<int, int>
        {
            {10000, 1},
            {5000, 2},
            {1000, 4},
            {500, 1},
            {100, 5}
        };
    }



    public PointStick(Dictionary<int, int> sticks)
    {
        Sticks = sticks.ToDictionary(kv => kv.Key, kv => kv.Value);
    }

    public int TotalPoints()
    {
        return Sticks.Sum(kv => kv.Key * kv.Value);
    }

    public PointStick Clone()
    {
        return new PointStick(Sticks);
    }

    public override string ToString()
    {
        string sticksStr = string.Join(", ", Sticks.OrderByDescending(kv => kv.Key)
                                                   .Select(kv => $"{kv.Key}:{kv.Value}"));
        return $"[{sticksStr}] total={TotalPoints()}";
    }
}
