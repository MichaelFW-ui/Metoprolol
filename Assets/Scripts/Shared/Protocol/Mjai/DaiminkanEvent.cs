using System.Collections.Generic;
public class DaiminkanEvent : MjaiEvent
{
    public byte actor;
    public byte target;
    public string pai;
    public List<string> consumed;

    public override byte? Actor() => actor;

    public DaiminkanEvent() => Type = MjaiEvent.EventTypes.Daiminkan;
}