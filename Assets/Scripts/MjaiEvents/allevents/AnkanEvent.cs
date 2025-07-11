using System.Collections.Generic;
public class AnkanEvent : MjaiEvent
{
    public byte actor;
    public List<string> consumed;

    public override byte? Actor() => actor;
    public AnkanEvent() => Type = MjaiEvent.EventTypes.Ankan;
}