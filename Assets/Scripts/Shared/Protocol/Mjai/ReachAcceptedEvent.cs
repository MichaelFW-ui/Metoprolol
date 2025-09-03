public class ReachAcceptedEvent : MjaiEvent
{
    public byte actor;

    public override byte? Actor() => actor;
    public override bool IsInGameAnnounce() => true;
    public ReachAcceptedEvent() => Type = MjaiEvent.EventTypes.ReachAccepted;
}