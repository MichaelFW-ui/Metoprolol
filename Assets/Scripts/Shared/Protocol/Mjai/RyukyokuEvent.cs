using UnityEngine.Playables;

public class RyukyokuEvent : MjaiEvent
{
    public enum RyukyokuType
    {
        None,               // No specific type (default / unknown)
        ExhaustiveDraw,     // 荒牌流局 — No tiles left in the wall
        NineTerminals,      // 九種九牌流局 — Nine or more different terminals/honors at start
        FourRiichi,         // 四家立直流局 — All four players declared Riichi
        FourKans,           // 四槓散了 — Four Kans declared in total
        TripleRon,          // 三家和流局 — Three players ron on the same discard
        FourWindDraw,       // 四風連打流局 — All four players discard the same wind at the start
    }

    public int[] deltas { get; private set; }            // Score adjustments for each player
    public RyukyokuType TypeReason; // Type of draw (reason)

    public RyukyokuEvent(RyukyokuType reason = RyukyokuType.None, int[]? deltas = null)
    {
        Type = MjaiEvent.EventTypes.Ryukyoku;
        TypeReason = reason;
        this.deltas = deltas ?? new int[4];
    }
}