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

    public void OnMjaiEventsReceived(List<string> mjaiEvents)
{
    foreach (var json in mjaiEvents)
    {
        Debug.Log($"[MJAI] {json}");
        // TODO: 解析 json，更新 UI/状态
    }
}

public void OnLobbyMessage(string json)
{
    Debug.Log($"[Lobby] {json}");
    // TODO: 解析 lobby 控制指令，如 join_room / start_game 等
}

}
