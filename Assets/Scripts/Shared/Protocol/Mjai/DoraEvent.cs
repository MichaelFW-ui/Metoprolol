public class DoraEvent : MjaiEvent
{
    public string dora_marker;

    public override bool IsInGameAnnounce() => true;
    public DoraEvent() =>Type = MjaiEvent.EventTypes.Dora;

}