public class DahaiEvent : MjaiEvent
{
    public byte actor;
    public string pai;
    public bool tsumogiri;

    public override byte? Actor() => actor;

    public DahaiEvent() => Type = MjaiEvent.EventTypes.Dahai;
}