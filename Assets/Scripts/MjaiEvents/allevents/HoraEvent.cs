using System.Collections.Generic;
public class HoraEvent : MjaiEvent
{
    public byte actor;
    public byte target;
    public int[] deltas;
    public List<string> ura_markers;

    public YakuResultCompressed yaku;

    public override byte? Actor() => actor;
    public override bool IsInGameAnnounce() => true;

    public HoraEvent() => Type = MjaiEvent.EventTypes.Hora;
}