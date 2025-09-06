using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Networking.Protocol;

public class ClientTransportHost : MonoBehaviour
{
    public static ClientTransportHost Instance;

    private WebSocketTransport transport;
    private ClientNetworkFacade facade;
    private MessageRouter router;
    public RouterClient Api { get; private set; }
    private string serverUri = "ws://localhost:7777/";

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            router = new MessageRouter();
            transport = new WebSocketTransport();
            transport.RegisterHandler(async (id, msg) =>
                await router.OnRawMessageAsync(id, msg, CancellationToken.None));
            transport.RegisterDisconnectHandler(OnDisconnected);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void BindFacade(ClientNetworkFacade f)
    {
        facade = f;
        // 将 Handler 注册职责交由 Facade，Bridge 仅作为 Host
        facade.RegisterHandlers(router);
        Api = new RouterClient(transport, router);
        transport.StartClient(serverUri);
    }

    public void RegisterHandler(IMessageHandler handler) => router.Register(handler);

    // 通用事件发送（客户端→服务器）
    public void SendEventToServer(string route, object payload)
        => MessageRouter.SendEventToServer(transport, route, payload);

    private void OnDisconnected(int _)
    {
        // 断线后不再自动重连，交由 Facade/Core 切回登录界面
        MainThreadDispatcher.Post(() =>
        {
            try { facade?.OnTransportDisconnected(); } catch (Exception ex) { Debug.LogException(ex); }
        });
    }

    private async Task ReconnectAsync()
    {
        // 1) 释放旧 transport（忽略异常）
        try { if (transport != null) await transport.DisposeAsync(); } catch { }

        // 2) 重建 transport 并接回 router
        var newTransport = new WebSocketTransport();
        newTransport.RegisterHandler(async (id, msg) =>
            await router.OnRawMessageAsync(id, msg, CancellationToken.None));
        newTransport.RegisterDisconnectHandler(OnDisconnected);
        transport = newTransport;

        // 3) 重新注册 Handlers（清空后再次注册，避免重复）
        router.ClearHandlers();
        facade?.RegisterHandlers(router);

        // 4) 刷新 Api 绑定
        Api = new RouterClient(transport, router);

        // 5) 重连
        transport.StartClient(serverUri);

        // 6) 重连后主动同步当前房间缺失事件
        if (facade != null)
        {
            try { await facade.TriggerMjaiSyncAsync(); } catch { /* ignore sync errors on reconnect */ }
        }
    }
}
