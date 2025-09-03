using System.Collections.Generic;
public class PonEvent : MjaiEvent
{
    public byte actor;
    public byte target;
    public string pai;
    public List<string> consumed;

    public  override byte ?Actor() => actor;
    public PonEvent() => Type = MjaiEvent.EventTypes.Pon;
}