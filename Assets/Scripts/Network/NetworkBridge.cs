using UnityEngine;
using Unity.Netcode;
using Unity.Collections;
using System.Collections.Generic;

public class NetworkBridge : NetworkBehaviour
{
    public static NetworkBridge Instance;

    private ServerGameCore serverCore;
    private ClientGameCore clientCore;

    void Awake()
    {
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public override void OnNetworkSpawn()
    {
        var manager = NetworkManager.Singleton.CustomMessagingManager;

        if (IsServer)
        {
            serverCore = new ServerGameCore(this);
            RegisterServerReceiver(manager);
        }
        else
        {
            clientCore = new ClientGameCore();
            RegisterClientReceiver(manager);
        }
    }

    private void RegisterServerReceiver(CustomMessagingManager manager)
    {
        manager.RegisterNamedMessageHandler("TilePlayRequest", (clientId, reader) =>
        {
            TilePlayedMessage msg;
            reader.ReadValueSafe(out msg);
            serverCore.OnTilePlayRequest(msg.PlayerId, msg.Tile.ToString());

        });
    }

    private void RegisterClientReceiver(CustomMessagingManager manager)
    {
        manager.RegisterNamedMessageHandler("InitialHand", (clientId, reader) =>
        {
            var hand = new FixedString128Bytes[13];
            for (int i = 0; i < 13; i++)
                reader.ReadValueSafe(out hand[i]);
            clientCore.OnInitialHandReceived(hand);
        });

        manager.RegisterNamedMessageHandler("TilePlayed", (clientId, reader) =>
        {
            TilePlayedMessage msg;
            reader.ReadValueSafe(out msg);
            clientCore.OnOtherPlayerPlayed(msg.PlayerId, msg.Tile.ToString());
        });
    }

    public void SendInitialHand(int playerId, FixedString128Bytes[] tiles)
    {
        var writer = new FastBufferWriter(1024, Allocator.Temp);
        for (int i = 0; i < tiles.Length; i++)
            writer.WriteValueSafe(tiles[i]);
        var clientId = (ulong)playerId;
        NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("InitialHand", clientId, writer);
    }

    public void BroadcastTilePlayed(int playerId, string tile)
    {
        var msg = new TilePlayedMessage
        {
            PlayerId = playerId,
            Tile = tile
        };
        var writer = new FastBufferWriter(1024, Allocator.Temp);
        writer.WriteValueSafe(msg);
        foreach (var clientId in NetworkManager.Singleton.ConnectedClientsIds)
        {
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("TilePlayed", clientId, writer);
        }
    }
}
