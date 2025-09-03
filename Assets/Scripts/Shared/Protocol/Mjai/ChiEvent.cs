using System.Collections.Generic;
public class ChiEvent : MjaiEvent
{
    public byte actor;
    public byte target;
    public string pai;
    public List<string> consumed;

    public override byte? Actor() => actor;

    public ChiEvent() => Type = MjaiEvent.EventTypes.Chi;
}