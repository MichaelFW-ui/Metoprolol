using System;
using System.Collections.Generic;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Networking.Protocol;

public class ServerNetworkBridge : MonoBehaviour
{
    public static ServerNetworkBridge Instance;

    private WebSocketTransport transport;
    private ServerNetworkFacade facade;
    private MessageRouter router;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            transport = new WebSocketTransport();
            router = new MessageRouter();
            transport.RegisterHandler(async (id, msg) =>
                await router.OnRawMessageAsync(id, msg, CancellationToken.None));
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
        router.Register(new LobbyForwardHandler(f));
        router.Register(new MjaiEventsHandler(f));
        router.Register(new HeartbeatHandler(f));
        router.Register(new CreateRoomHandler(transport));
        transport.StartServer(7777);
    }

    private void OnDisconnected(int clientId)
    {
        facade?.OnClientDisconnected((ulong)clientId);
    }

    public void SendMjaiEventsToClient(ulong clientId, List<string> jsonEvents)
    {
        var env = new Envelope
        {
            Ver = 1,
            Type = MsgType.Event,
            Route = "mjai/events",
            Payload = JArray.FromObject(jsonEvents)
        };
        transport.Send((int)clientId, JsonConvert.SerializeObject(env));
    }

    public void BroadcastMjaiEvents(List<string> jsonEvents)
    {
        var env = new Envelope
        {
            Ver = 1,
            Type = MsgType.Event,
            Route = "mjai/events",
            Payload = JArray.FromObject(jsonEvents)
        };
        transport.Broadcast(JsonConvert.SerializeObject(env));
    }

    public void SendLobbyMessageToClient(ulong clientId, string lobbyJson)
    {
        try
        {
            var env = JsonConvert.DeserializeObject<Envelope>(lobbyJson);
            if (env == null) return;
            env.Type = MsgType.Event;
            transport.Send((int)clientId, JsonConvert.SerializeObject(env));
        }
        catch
        {
            // Drop non-conforming packets
        }
    }

    public void BroadcastLobbyMessage(string lobbyJson)
    {
        try
        {
            var env = JsonConvert.DeserializeObject<Envelope>(lobbyJson);
            if (env == null) return;
            env.Type = MsgType.Event;
            transport.Broadcast(JsonConvert.SerializeObject(env));
        }
        catch
        {
            // Drop non-conforming packets
        }
    }

    public void SendHeartbeat(long timestamp = 0)
    {
        var env = new Envelope
        {
            Ver = 1,
            Type = MsgType.Event,
            Route = "sys/heartbeat",
            Payload = timestamp
        };
        transport.Broadcast(JsonConvert.SerializeObject(env));
    }
}

