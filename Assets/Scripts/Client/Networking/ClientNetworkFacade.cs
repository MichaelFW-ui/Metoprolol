using System.Collections.Generic;
using UnityEngine;
using Networking.Protocol;
using Newtonsoft.Json.Linq;

public class ClientNetworkFacade : MonoBehaviour, IClientNetworkHandler
{
    public static ClientNetworkFacade Instance;

    private IClientNetworkHandler clientCore;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void BindClientCore(IClientNetworkHandler core)
    {
        clientCore = core;
    }

    public void SendPlayerActionToServer(string json)
    {
        // 玩家动作作为事件上报到服务器
        ClientTransportHost.Instance.SendEventToServer(RoutesDefs.Events.Mjai, JToken.Parse(json));
    }

    public void SendHeartbeat(long timestamp = 0)
    {
        ClientTransportHost.Instance.SendEventToServer(RoutesDefs.Events.Heartbeat, timestamp);
    }

    // ===== IClientNetworkHandler =====
    public void OnMjaiEventsReceived(List<string> mjaiEvents)
    {
        var events = new List<string>(mjaiEvents);
        MainThreadDispatcher.Post(() => clientCore?.OnMjaiEventsReceived(events));
    }


    public RouterClient Api => ClientTransportHost.Instance.Api;

    public void OnSyncTimerReceived(float timerLeft)
    {
        MainThreadDispatcher.Post(() => clientCore?.OnSyncTimerReceived(timerLeft));
    }

    public void OnHeartbeatReceived(long timestamp)
    {
        MainThreadDispatcher.Post(() => clientCore?.OnHeartbeatReceived(timestamp));
    }

    public void OnPlayerStatusReceived(PlayerStatusDto status)
    {
        MainThreadDispatcher.Post(() => clientCore?.OnPlayerStatusReceived(status));
    }

    // 由 Facade 统一注册客户端 Handler
    public void RegisterHandlers(MessageRouter router)
    {
        router.Register(new ClientMjaiHandler(this));
        router.Register(new ClientHeartbeatHandler(this));
        router.Register(new ClientPlayerStatusHandler(this));
    }
}
