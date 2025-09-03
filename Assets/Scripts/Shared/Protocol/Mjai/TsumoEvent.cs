public class TsumoEvent : MjaiEvent
{
    public byte actor;
    public string pai;

    public override byte? Actor() => actor;

    public TsumoEvent() => Type = MjaiEvent.EventTypes.Tsumo;
}