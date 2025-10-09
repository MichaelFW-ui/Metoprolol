#if !UNITY_SERVER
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

    private INetworkTransport transport;
    private ClientNetworkFacade facade;
    private MessageRouter router;
    public RouterClient Api { get; private set; }
    private string serverUri = "ws://localhost:7777/";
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

    public void BindFacade(ClientNetworkFacade f)
    {
        facade = f;
        // 确保 router 已初始化
        if (router == null)
        {
            router = new MessageRouter();
        }
        // 将 Handler 注册职责交由 Facade，Bridge 仅作为 Host
        facade.RegisterHandlers(router);
        Api = new RouterClient(transport, router);
        if (!manualStart)
        {
            transport.StartClient(serverUri);
        }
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
        AttachTransport(new WebSocketTransport());

        // 3) 重新注册 Handlers（清空后再次注册，避免重复）
        router.ClearHandlers();
        facade?.RegisterHandlers(router);

        // 4) 刷新 Api 绑定
        Api = new RouterClient(transport, router);

        // 5) 重连
        if (!manualStart)
        {
            transport.StartClient(serverUri);
        }

    }

    // ===== Testing Helpers =====
    public void SetManualStartMode(bool manual) => manualStart = manual;

    public void UseTransportForTesting(INetworkTransport customTransport)
    {
        AttachTransport(customTransport);
        Api = new RouterClient(transport, router);
    }

    public void StartClientManually(string uri) => transport.StartClient(uri);

    public void ShutdownTransport()
    {
        try { transport?.DisposeAsync().AsTask().Wait(); }
        catch { }
    }
}
#endif
