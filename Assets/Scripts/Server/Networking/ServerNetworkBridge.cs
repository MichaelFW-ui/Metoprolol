using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using Network.Messages;
using System;

public class ServerNetworkBridge : MonoBehaviour
{
    public static ServerNetworkBridge Instance;

    private INetworkTransport transport;
    private ServerNetworkFacade facade;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            transport = new WebSocketTransport();
            transport.RegisterHandler(HandleMessage);
            transport.RegisterDisconnectHandler(OnDisconnected);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void BindFacade(ServerNetworkFacade f)
    {
        facade = f;
        // transport.StartServer(7777);
        // transport.RegisterHandler((id, msg) =>
        // {
        //     Console.WriteLine($"[{id}] {msg}");
        //     transport.Send(id, "S2C:Ack");
        // });
        // transport.RegisterDisconnectHandler(id => Console.WriteLine($"Disconnected {id}"));
        transport.StartServer(7777);

    }

    private void HandleMessage(int clientId, string message)
    {
        var msg = JsonConvert.DeserializeObject<NetworkMessage>(message);
        switch (msg.Type)
        {
            case NetworkMessageType.PlayerAction:
                facade?.OnPlayerAction((ulong)clientId, msg.Payload);
                break;
            case NetworkMessageType.Lobby:
                facade?.OnLobbyMessage((ulong)clientId, msg.Payload);
                break;
            case NetworkMessageType.SyncTimer:
                if (float.TryParse(msg.Payload, out var timer))
                {
                    facade?.OnSyncTimerReceived((ulong)clientId, timer);
                }
                break;
            case NetworkMessageType.Heartbeat:
                if (long.TryParse(msg.Payload, out var ts))
                {
                    facade?.OnHeartbeatReceived((ulong)clientId, ts);
                }
                break;
        }
    }

    private void OnDisconnected(int clientId)
    {
        facade?.OnClientDisconnected((ulong)clientId);
    }

    public void SendMjaiEventsToClient(ulong clientId, List<string> jsonEvents)
    {
        var payload = JsonConvert.SerializeObject(jsonEvents);
        var msg = new NetworkMessage { Type = NetworkMessageType.MjaiEvents, Payload = payload };
        transport.Send((int)clientId, JsonConvert.SerializeObject(msg));
    }

    public void BroadcastMjaiEvents(List<string> jsonEvents)
    {
        var payload = JsonConvert.SerializeObject(jsonEvents);
        var msg = new NetworkMessage { Type = NetworkMessageType.MjaiEvents, Payload = payload };
        transport.Broadcast(JsonConvert.SerializeObject(msg));
    }

    public void SendLobbyMessageToClient(ulong clientId, string lobbyJson)
    {
        var msg = new NetworkMessage { Type = NetworkMessageType.Lobby, Payload = lobbyJson };
        transport.Send((int)clientId, JsonConvert.SerializeObject(msg));
    }

    public void BroadcastLobbyMessage(string lobbyJson)
    {
        var msg = new NetworkMessage { Type = NetworkMessageType.Lobby, Payload = lobbyJson };
        transport.Broadcast(JsonConvert.SerializeObject(msg));
    }

    public void SendHeartbeat(long timestamp = 0)
    {
        var msg = new NetworkMessage { Type = NetworkMessageType.Heartbeat, Payload = timestamp.ToString() };
        transport.Broadcast(JsonConvert.SerializeObject(msg));
    }
}
