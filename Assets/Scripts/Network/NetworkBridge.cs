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
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject); // 保证单例
        }
    }

    public override void OnNetworkSpawn()
    {
        var manager = NetworkManager.Singleton.CustomMessagingManager;

        if (IsServer)
        {
            if (serverCore == null)
            {
                Debug.LogError("ServerGameCore 未绑定到 NetworkBridge！");
                return;
            }
            RegisterServerReceivers(manager);
        }
        else
        {
            if (clientCore == null)
            {
                Debug.LogError("ClientGameCore 未绑定到 NetworkBridge！");
                return;
            }
            RegisterClientReceivers(manager);
        }
    }

    // ===== 由外部绑定 Core 对象 =====

    public void BindServerCore(ServerGameCore core)
    {
        serverCore = core;
    }

    public void BindClientCore(ClientGameCore core)
    {
        clientCore = core;
    }

    // ========== 服务端接收 ==========
    private void RegisterServerReceivers(CustomMessagingManager manager)
    {
        manager.RegisterNamedMessageHandler("PlayerAction", (clientId, reader) =>
        {
            reader.ReadValueSafe(out ActionC2SMessage msg);
            serverCore.OnPlayerAction(msg.PlayerId, msg.Json);
        });

        manager.RegisterNamedMessageHandler("LobbyMessage", (clientId, reader) =>
        {
            reader.ReadValueSafe(out LobbyC2SMessage msg);
            serverCore.OnLobbyMessage(clientId, msg.Json);
        });
    }

    // ========== 客户端接收 ==========
    private void RegisterClientReceivers(CustomMessagingManager manager)
    {
        manager.RegisterNamedMessageHandler("MjaiEvents", (clientId, reader) =>
        {
            reader.ReadValueSafe(out ushort count);
            var eventList = new List<string>();
            for (int i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out MjaiS2CEventMessage evt);
                eventList.Add(evt.Json);
            }
            clientCore.OnMjaiEventsReceived(eventList);
        });

        manager.RegisterNamedMessageHandler("LobbyMessage", (clientId, reader) =>
        {
            reader.ReadValueSafe(out LobbyS2CMessage msg);
            clientCore.OnLobbyMessage(msg.Json);
        });
    }

    // ========== 服务端发送 ==========

    public void BroadcastMjaiEvents(List<string> jsonEvents)
    {
        using var writer = new FastBufferWriter(2048, Allocator.Temp);
        writer.WriteValueSafe((ushort)jsonEvents.Count);
        foreach (var json in jsonEvents)
        {
            writer.WriteValueSafe(new MjaiS2CEventMessage(json));
        }

        foreach (var clientId in NetworkManager.Singleton.ConnectedClientsIds)
        {
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("MjaiEvents", clientId, writer);
        }
    }

    public void SendMjaiEventsToPlayer(ulong clientId, List<string> jsonEvents)
    {
        using var writer = new FastBufferWriter(1024, Allocator.Temp);
        writer.WriteValueSafe((ushort)jsonEvents.Count);
        foreach (var json in jsonEvents)
        {
            writer.WriteValueSafe(new MjaiS2CEventMessage(json));
        }

        NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("MjaiEvents", clientId, writer);
    }

    public void BroadcastLobbyMessage(string lobbyJson)
    {
        var msg = new LobbyS2CMessage(lobbyJson);
        using var writer = new FastBufferWriter(512, Allocator.Temp);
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

        using var writer = new FastBufferWriter(512, Allocator.Temp);
        writer.WriteValueSafe(msg);

        NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("PlayerAction", 0, writer);
    }

    public void SendLobbyMessage(string lobbyJson)
    {
        var msg = new LobbyC2SMessage(lobbyJson);
        using var writer = new FastBufferWriter(512, Allocator.Temp);
        writer.WriteValueSafe(msg);

        NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("LobbyMessage", 0, writer);
    }
}
