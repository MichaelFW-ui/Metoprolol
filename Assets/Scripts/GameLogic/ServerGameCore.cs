using System.Collections.Generic;
using Unity.Collections;

public class ServerGameCore
{
    private Dictionary<int, List<string>> playerHands = new();
    private Queue<string> tileWall = new();

    public ServerGameCore()
    {
        InitWall();
    }

    void InitWall()
    {
        // var wall = MahjongTileGenerator.GenerateShuffledWall();
        List<string> wall = new();
        tileWall = new Queue<string>(wall);
    }

    

    public void OnTilePlayRequest(int playerId, string tile)
    {
        
    }

    public void OnPlayerAction(int playerId, string json)
{
    // Debug.Log($"[PlayerAction] {playerId}: {json}");
    // TODO: parse json and apply to game state
}

public void OnLobbyMessage(ulong clientId, string json)
{
    // Debug.Log($"[LobbyMessage] From {clientId}: {json}");
    // TODO: parse json and apply to lobby logic
}

}
