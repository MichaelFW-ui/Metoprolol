public class RyukyokuEvent : MjaiEvent
{
    public int[]? deltas;

    public RyukyokuEvent() => Type = MjaiEvent.EventTypes.Ryukyoku;
}