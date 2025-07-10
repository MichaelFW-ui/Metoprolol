using System.Collections.Generic;
using Unity.Collections;

public class ServerGameCore
{
    private NetworkBridge bridge;
    private Dictionary<int, List<string>> playerHands = new();
    private Queue<string> tileWall = new();

    public ServerGameCore(NetworkBridge bridge)
    {
        this.bridge = bridge;
        InitWall();
        Deal();
    }

    void InitWall()
    {
        // var wall = MahjongTileGenerator.GenerateShuffledWall();
        List<string> wall = new();
        tileWall = new Queue<string>(wall);
    }

    void Deal()
    {
        for (int pid = 0; pid < 4; pid++)
        {
            var hand = new List<string>();
            for (int i = 0; i < 13; i++)
                hand.Add(tileWall.Dequeue());
            playerHands[pid] = hand;

            var fixedTiles = new FixedString128Bytes[13];
            for (int i = 0; i < 13; i++)
                fixedTiles[i] = hand[i];
            bridge.SendInitialHand(pid, fixedTiles);
        }
    }

    public void OnTilePlayRequest(int playerId, string tile)
    {
        if (!playerHands[playerId].Contains(tile)) return;
        playerHands[playerId].Remove(tile);
        bridge.BroadcastTilePlayed(playerId, tile);
    }
}
