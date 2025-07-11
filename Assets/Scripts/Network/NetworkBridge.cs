using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using Unity.Netcode;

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
            RegisterServerReceivers(manager);
        }
        else
        {
            clientCore = new ClientGameCore();
            RegisterClientReceivers(manager);
        }
    }

    // ========== 服务端接收 ==========
    private void RegisterServerReceivers(CustomMessagingManager manager)
    {
        manager.RegisterNamedMessageHandler("PlayerAction", (clientId, reader) =>
        {
            ActionC2SMessage msg;
            reader.ReadValueSafe(out msg);
            serverCore.OnPlayerAction(msg.PlayerId, msg.Json);
        });

        manager.RegisterNamedMessageHandler("LobbyMessage", (clientId, reader) =>
        {
            LobbyC2SMessage msg;
            reader.ReadValueSafe(out msg);
            serverCore.OnLobbyMessage(clientId, msg.Json);
        });
    }

    // ========== 客户端接收 ==========
    private void RegisterClientReceivers(CustomMessagingManager manager)
    {
        manager.RegisterNamedMessageHandler("MjaiEvents", (clientId, reader) =>
        {
            ushort count;
            reader.ReadValueSafe(out count);

            var eventList = new List<string>();
            for (int i = 0; i < count; i++)
            {
                MjaiS2CEventMessage evt;
                reader.ReadValueSafe(out evt);
                eventList.Add(evt.Json);
            }

            clientCore.OnMjaiEventsReceived(eventList);
        });

        manager.RegisterNamedMessageHandler("LobbyMessage", (clientId, reader) =>
        {
            LobbyS2CMessage msg;
            reader.ReadValueSafe(out msg);
            clientCore.OnLobbyMessage(msg.Json);
        });
    }

    // ========== 服务端发送 ==========

    public void BroadcastMjaiEvents(List<string> jsonEvents)
    {
        var writer = new FastBufferWriter(2048, Allocator.Temp);
        writer.WriteValueSafe((ushort)jsonEvents.Count);
        foreach (var json in jsonEvents)
        {
            var msg = new MjaiS2CEventMessage(json);
            writer.WriteValueSafe(msg);
        }

        foreach (var clientId in NetworkManager.Singleton.ConnectedClientsIds)
        {
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("MjaiEvents", clientId, writer);
        }
    }

    public void SendMjaiEventsToPlayer(ulong clientId, List<string> jsonEvents)
    {
        var writer = new FastBufferWriter(1024, Allocator.Temp);
        writer.WriteValueSafe((ushort)jsonEvents.Count);
        foreach (var json in jsonEvents)
        {
            var msg = new MjaiS2CEventMessage(json);
            writer.WriteValueSafe(msg);
        }

        NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("MjaiEvents", clientId, writer);
    }

    public void BroadcastLobbyMessage(string lobbyJson)
    {
        var msg = new LobbyS2CMessage(lobbyJson);
        var writer = new FastBufferWriter(512, Allocator.Temp);
        writer.WriteValueSafe(msg);

        foreach (var clientId in NetworkManager.Singleton.ConnectedClientsIds)
        {
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("LobbyMessage", clientId, writer);
        }
    }

    // ========== 客户端发送 ==========

    public void SendPlayerAction(string jsonAction)
    {
        var msg = new ActionC2SMessage
        {
            PlayerId = (int)NetworkManager.Singleton.LocalClientId,
            Json = jsonAction
        };

        var writer = new FastBufferWriter(512, Allocator.Temp);
        writer.WriteValueSafe(msg);

        NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("PlayerAction", 0, writer);
    }

    public void SendLobbyMessage(string lobbyJson)
    {
        var msg = new LobbyC2SMessage(lobbyJson);
        var writer = new FastBufferWriter(512, Allocator.Temp);
        writer.WriteValueSafe(msg);

        NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("LobbyMessage", 0, writer);
    }
}
