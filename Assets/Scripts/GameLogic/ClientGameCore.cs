using Unity.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ClientGameCore
{
    private List<string> hand = new();
    private List<string> river = new();

    public void OnInitialHandReceived(FixedString128Bytes[] tiles)
    {
        hand.Clear();
        foreach (var tile in tiles)
            hand.Add(tile.ToString());

        UIManager.Instance?.UpdateHand(hand);
    }

    public void OnOtherPlayerPlayed(int playerId, string tile)
    {
        river.Add(tile);
        UIManager.Instance?.UpdateRiver(river);
    }
}
