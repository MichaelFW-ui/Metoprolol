using System.Collections.Generic;
using UnityEngine;
using Networking.Protocol;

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
        ClientNetworkBridge.Instance.SendPlayerActionToServer(json);
    }

    public void SendHeartbeat(long timestamp = 0)
    {
        ClientNetworkBridge.Instance.SendHeartbeat(timestamp);
    }

    // ===== IClientNetworkHandler =====
    public void OnMjaiEventsReceived(List<string> mjaiEvents)
    {
        var events = new List<string>(mjaiEvents);
        MainThreadDispatcher.Post(() => clientCore?.OnMjaiEventsReceived(events));
    }


    public RouterClient Api => ClientNetworkBridge.Instance.Api;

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
}
