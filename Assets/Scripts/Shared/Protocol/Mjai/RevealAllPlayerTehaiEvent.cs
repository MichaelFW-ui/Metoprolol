using System.Collections.Generic;

public class RevealAllPlayerTehaiEvent : MjaiEvent
{
    public List<List<string>> tehais = new();
    public List<string> tsumoHais = new();

    public RevealAllPlayerTehaiEvent()
    {
        Type = EventTypes.RevealAllPlayerTehai;
    }
}
