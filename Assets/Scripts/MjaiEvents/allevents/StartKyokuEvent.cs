using System.Collections.Generic;
public class StartKyokuEvent : MjaiEvent
{
    public string bakaze;
    public string dora_marker;
    public byte kyoku;
    public byte honba;
    public byte kyotaku;
    public byte oya;
    public int[] scores;
    public List<List<string>> tehais;

    public override byte? Actor() => oya;
    public StartKyokuEvent() => Type = MjaiEvent.EventTypes.StartKyoku;
}