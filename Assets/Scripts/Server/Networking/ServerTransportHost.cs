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
        // 将 Handler 注册职责交由 Facade，Bridge 仅作为 Host
        facade.RegisterHandlers(router, transport);
        transport.StartServer(7777);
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
}
