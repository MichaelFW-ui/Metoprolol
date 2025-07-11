public class TsumoEvent : MjaiEvent
{
    public byte actor;
    public string pai;

    public override byte? Actor() => actor;
}