using System.Collections.Generic;
public class KakanEvent : MjaiEvent
{
    public byte actor;
    public string pai;
    public List<string> consumed;

    public override byte? Actor() => actor;

    public KakanEvent() => Type = MjaiEvent.EventTypes.Kakan;
}