using System.Collections.Generic;
public class HoraEvent : MjaiEvent
{
    public byte actor;
    public byte target;

    // actor==target，是自摸；否则，actor和牌，target放铳。
    public int[] deltas;
    public List<string> ura_markers;

    public AgariYakuAndDoraResultCompressed yaku;

    public string tehai;
    public string fuuro;
    public string winningTile;



    public override byte? Actor() => actor;
    public override bool IsInGameAnnounce() => true;

    public HoraEvent() => Type = MjaiEvent.EventTypes.Hora;
}