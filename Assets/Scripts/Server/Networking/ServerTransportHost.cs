using System;
using System.Collections.Generic;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Networking.Protocol;

public class ServerTransportHost : MonoBehaviour
{
    public static ServerTransportHost Instance;

    private INetworkTransport transport;
    private ServerNetworkFacade facade;
    private MessageRouter router;
    private bool manualStart;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            router = new MessageRouter();
            AttachTransport(new WebSocketTransport());
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void AttachTransport(INetworkTransport newTransport)
    {
        transport = newTransport;
        transport.RegisterHandler(async (id, msg) =>
            await router.OnRawMessageAsync(id, msg, CancellationToken.None));
        transport.RegisterDisconnectHandler(OnDisconnected);
    }

    public void BindFacade(ServerNetworkFacade f)
    {
        facade = f;
        // 确保 router 已初始化
        if (router == null)
        {
            router = new MessageRouter();
        }
        // 将 Handler 注册职责交由 Facade，Bridge 仅作为 Host
        facade.RegisterHandlers(router, transport);
        if (!manualStart)
        {
            transport.StartServer(7777);
        }
    }

    private void OnDisconnected(int clientId)
    {
        MainThreadDispatcher.Post(() =>
            facade?.OnClientDisconnected((ulong)clientId));
    }

    // 通用事件发送（服务器→客户端/广播）
    public void SendEventToClient(ulong clientId, string route, object payload)
        => MessageRouter.SendEventToClient(transport, (int)clientId, route, payload);

    public void BroadcastEvent(string route, object payload)
        => MessageRouter.BroadcastEvent(transport, route, payload);

    // 新增：按客户端列表广播（用于按房间推送）
    public void BroadcastListEvent(List<int> clientIds, string route, object payload)
    {
        var env = new Envelope
        {
            Ver = 1,
            Type = MsgType.Event,
            Route = route,
            Ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            Payload = payload is JToken jt ? jt : JToken.FromObject(payload)
        };
        var json = JsonConvert.SerializeObject(env);
        transport.BroadcastList(clientIds, json);
    }

    // ===== Testing Helpers =====
    public void SetManualStartMode(bool manual) => manualStart = manual;

    public void UseTransportForTesting(INetworkTransport customTransport)
    {
        AttachTransport(customTransport);
    }

    public void StartServerManually(int port) => transport.StartServer(port);

    public void ShutdownTransport()
    {
        try { transport?.DisposeAsync().AsTask().Wait(); }
        catch { }
    }
}
