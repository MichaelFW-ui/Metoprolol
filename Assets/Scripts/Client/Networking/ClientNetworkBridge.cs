using System;
using System.Collections.Generic;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Networking.Protocol;

public class ClientNetworkBridge : MonoBehaviour
{
    public static ClientNetworkBridge Instance;

    private WebSocketTransport transport;
    private ClientNetworkFacade facade;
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
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void BindFacade(ClientNetworkFacade f)
    {
        facade = f;
        router.Register(new ClientLobbyHandler(f));
        router.Register(new ClientMjaiHandler(f));
        router.Register(new ClientHeartbeatHandler(f));
        transport.StartClient("ws://localhost:7070/");
    }

    public void RegisterHandler(IMessageHandler handler)
    {
        router.Register(handler);
    }

    public void SendPlayerActionToServer(string json)
    {
        var env = new Envelope
        {
            Ver = 1,
            Type = MsgType.Request,
            Route = "mjai/events",
            RequestId = Guid.NewGuid().ToString("N"),
            Payload = JToken.Parse(json)
        };
        transport.SendToServer(JsonConvert.SerializeObject(env));
    }

    public void SendLobbyMessageToServer(string lobbyJson)
    {
        try
        {
            var env = JsonConvert.DeserializeObject<Envelope>(lobbyJson);
            if (env == null) return;
            transport.SendToServer(JsonConvert.SerializeObject(env));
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
        transport.SendToServer(JsonConvert.SerializeObject(env));
    }
}

