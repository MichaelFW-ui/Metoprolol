using System.Collections.Generic;
public class StartGameEvent : MjaiEvent

{
    public List<string> names = new();
    public List<ulong>? seed;
}