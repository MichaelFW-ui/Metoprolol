using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using Unity.Netcode;
using Network.Messages;

public class NetworkBridge : NetworkBehaviour
{
    public static NetworkBridge Instance;

    private IServerNetworkHandler serverHandler;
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
            if (serverHandler == null)
            {
                Debug.LogError("Server handler 未绑定到 NetworkBridge！");
                return;
            }
            RegisterServerReceivers(manager);
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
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

    public void BindServerHandler(IServerNetworkHandler handler)
    {
        serverHandler = handler;
    }

    public void BindClientCore(ClientGameCore core)
    {
        clientCore = core;
    }

    // ========== 服务端接收 ==========
    private void RegisterServerReceivers(CustomMessagingManager manager)
    {
        manager.RegisterNamedMessageHandler(MessageConstants.ServerReceives.PlayerAction, (clientId, reader) =>
        {
            reader.ReadValueSafe(out ActionC2SMessage msg);
            serverHandler?.OnPlayerAction(clientId, msg.PlayerId, msg.Json);
        });

        manager.RegisterNamedMessageHandler(MessageConstants.ServerReceives.LobbyMessage, (clientId, reader) =>
        {
            reader.ReadValueSafe(out LobbyC2SMessage msg);
            serverHandler?.OnLobbyMessage(clientId, msg.PlayerId, msg.Json);
        });

        manager.RegisterNamedMessageHandler(MessageConstants.ServerReceives.SyncTimer, (clientId, reader) =>
        {
            reader.ReadValueSafe(out SyncTimerMessage msg);
            if (msg.direction == SyncTimerMessage.Direction.Client2Server)
            {
                serverHandler?.OnSyncTimerReceived(clientId, msg.timerLeft);
            }
        });

        manager.RegisterNamedMessageHandler(MessageConstants.ServerReceives.Heartbeat, (clientId, reader) =>
        {
            reader.ReadValueSafe(out HeartbeatMessage msg);
            serverHandler?.OnHeartbeatReceived(clientId, msg.timestamp);
        });
    }

    // ========== 客户端接收 ==========
    private void RegisterClientReceivers(CustomMessagingManager manager)
    {
        manager.RegisterNamedMessageHandler(MessageConstants.ClientReceives.MjaiEvents, (clientId, reader) =>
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

        manager.RegisterNamedMessageHandler(MessageConstants.ClientReceives.LobbyMessage, (clientId, reader) =>
        {
            reader.ReadValueSafe(out LobbyS2CMessage msg);
            clientCore.OnLobbyMessage(msg.Json);
        });

        manager.RegisterNamedMessageHandler(MessageConstants.ClientReceives.SyncTimer, (clientId, reader) =>
        {
            reader.ReadValueSafe(out SyncTimerMessage msg);
            if (msg.direction == SyncTimerMessage.Direction.Server2Client)
            {
                clientCore.OnSyncTimerReceived(msg.timerLeft);
            }
        });

        manager.RegisterNamedMessageHandler(MessageConstants.ClientReceives.Heartbeat, (clientId, reader) =>
        {
            reader.ReadValueSafe(out HeartbeatMessage msg);
            clientCore.OnHeartbeatReceived(msg.timestamp);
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
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MessageConstants.ClientReceives.MjaiEvents, clientId, writer);
        }
    }

    public void SendMjaiEventsToClient(ulong clientId, List<string> jsonEvents)
    {
        using var writer = new FastBufferWriter(1024, Allocator.Temp);
        writer.WriteValueSafe((ushort)jsonEvents.Count);
        foreach (var json in jsonEvents)
        {
            writer.WriteValueSafe(new MjaiS2CEventMessage(json));
        }

        NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MessageConstants.ClientReceives.MjaiEvents, clientId, writer);
    }

    public void BroadcastLobbyMessage(string lobbyJson)
    {
        var msg = new LobbyS2CMessage(lobbyJson);
        using var writer = new FastBufferWriter(512, Allocator.Temp);
        writer.WriteValueSafe(msg);

        foreach (var clientId in NetworkManager.Singleton.ConnectedClientsIds)
        {
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MessageConstants.ClientReceives.LobbyMessage, clientId, writer);
        }
    }

    public void SendLobbyMessageToClient(ulong clientId, string lobbyJson)
    {
        var msg = new LobbyS2CMessage(lobbyJson);
        using var writer = new FastBufferWriter(512, Allocator.Temp);
        writer.WriteValueSafe(msg);

        NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MessageConstants.ClientReceives.LobbyMessage, clientId, writer);
    }

    // ========== 客户端发送 ==========

    public void SendPlayerActionToServer(string playerId, string jsonAction)
    {
        var msg = new ActionC2SMessage
        {
            PlayerId = playerId,
            Json = jsonAction
        };

        using var writer = new FastBufferWriter(512, Allocator.Temp);
        writer.WriteValueSafe(msg);

        NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MessageConstants.ServerReceives.PlayerAction, 0, writer);
    }

    public void SendLobbyMessageToServer(string playerId, string lobbyJson)
    {
        var msg = new LobbyC2SMessage(playerId, lobbyJson);
        using var writer = new FastBufferWriter(512, Allocator.Temp);
        writer.WriteValueSafe(msg);

        NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MessageConstants.ServerReceives.LobbyMessage, 0, writer);
    }


    public void SyncTimerToServer(float timerLeft)
    {
        // var msg = new SyncTimerMessage(
        //     SyncTimerMessage.Direction.Client2Server,
        //     timerLeft);
        // using var writer = new FastBufferWriter(128, Allocator.Temp);
        // writer.WriteValueSafe(msg);

        // NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MessageConstants.ServerReceives.SyncTimer, 0, writer);
    }

    public void SyncTimerToClient(ulong clientId, float timerLeft)
    {
        // var msg = new SyncTimerMessage(
        //     SyncTimerMessage.Direction.Server2Client,
        //     timerLeft);
        // using var writer = new FastBufferWriter(128, Allocator.Temp);
        // writer.WriteValueSafe(msg);


        // NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MessageConstants.ClientReceives.SyncTimer, clientId, writer);
    }

    public void SendHeartbeat(long timestamp = 0)
    {
        var msg = new HeartbeatMessage(timestamp);
        using var writer = new FastBufferWriter(64, Allocator.Temp);
        writer.WriteValueSafe(msg);

        if (IsServer)
        {
            foreach (var clientId in NetworkManager.Singleton.ConnectedClientsIds)
            {
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MessageConstants.ClientReceives.Heartbeat,
                clientId,
                writer);
            }
        }
        else
        {
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(MessageConstants.ServerReceives.Heartbeat,
            0,
            writer);
        }
    }

    private void OnClientDisconnected(ulong clientId)
    {
        serverHandler?.OnClientDisconnected(clientId);
    }

    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
        }
    }
}
