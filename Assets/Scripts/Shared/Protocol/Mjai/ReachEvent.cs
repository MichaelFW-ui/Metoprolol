public class ReachEvent : MjaiEvent
{
    public byte actor;

    public override byte? Actor() => actor;
    public ReachEvent() => Type = MjaiEvent.EventTypes.Reach;
}