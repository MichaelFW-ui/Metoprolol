using System;

/// <summary>
/// 包含玩家名称与点棒
/// </summary>
public class PlayerPoints
{
    public string Name { get; private set; }
    public PointStick PointStick { get; set; }

    public PlayerPoints(string name)
    {
        Name = name;
        PointStick = new PointStick();
    }

    public int TotalPoints() => PointStick.TotalPoints();

    public PlayerPoints Clone()
    {
        return new PlayerPoints(Name)
        {
            PointStick = PointStick.Clone()
        };
    }

    public override string ToString() => $"{Name}: {PointStick}";
}
