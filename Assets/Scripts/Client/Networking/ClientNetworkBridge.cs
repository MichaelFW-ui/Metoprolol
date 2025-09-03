using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using Network.Messages;

public class ClientNetworkBridge : MonoBehaviour
{
    public static ClientNetworkBridge Instance;

    private INetworkTransport transport;
    private ClientNetworkFacade facade;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            transport = new WebSocketTransport();
            transport.RegisterHandler(HandleMessage);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void BindFacade(ClientNetworkFacade f)
    {
        facade = f;
        // transport.RegisterDisconnectHandler(_ => { });
        // transport.StartClient("ws://localhost:7777");

        var transport = new WebSocketTransport();
        // transport.RegisterHandler((_, msg) => UnityEngine.Debug.Log("S2C " + msg));
        transport.StartClient("ws://localhost:7070/");

        // 给服务器发
        transport.SendToServer("C2S:Hello");

    }

    private void HandleMessage(int clientId, string message)
    {
        var msg = JsonConvert.DeserializeObject<NetworkMessage>(message);
        switch (msg.Type)
        {
            case NetworkMessageType.MjaiEvents:
                var events = JsonConvert.DeserializeObject<List<string>>(msg.Payload);
                facade?.OnMjaiEventsReceived(events);
                break;
            case NetworkMessageType.Lobby:
                facade?.OnLobbyMessage(msg.Payload);
                break;
            case NetworkMessageType.SyncTimer:
                if (float.TryParse(msg.Payload, out var timer))
                {
                    facade?.OnSyncTimerReceived(timer);
                }
                break;
            case NetworkMessageType.Heartbeat:
                if (long.TryParse(msg.Payload, out var ts))
                {
                    facade?.OnHeartbeatReceived(ts);
                }
                break;
        }
    }

    public void SendPlayerActionToServer(string json)
    {
        var msg = new NetworkMessage { Type = NetworkMessageType.PlayerAction, Payload = json };
        transport.Send(0, JsonConvert.SerializeObject(msg));
    }

    public void SendLobbyMessageToServer(string lobbyJson)
    {
        var msg = new NetworkMessage { Type = NetworkMessageType.Lobby, Payload = lobbyJson };
        transport.Send(0, JsonConvert.SerializeObject(msg));
    }

    public void SendHeartbeat(long timestamp = 0)
    {
        var msg = new NetworkMessage { Type = NetworkMessageType.Heartbeat, Payload = timestamp.ToString() };
        transport.Send(0, JsonConvert.SerializeObject(msg));
    }
}
