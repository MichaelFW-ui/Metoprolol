using System.Collections.Generic;
using UnityEngine;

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

    public void SendLobbyMessageToServer(string lobbyJson)
    {
        ClientNetworkBridge.Instance.SendLobbyMessageToServer(lobbyJson);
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
        clientCore?.OnMjaiEventsReceived(mjaiEvents);
    }

    public void OnLobbyMessage(string json)
    {
        clientCore?.OnLobbyMessage(json);
    }

    public void OnSyncTimerReceived(float timerLeft)
    {
        clientCore?.OnSyncTimerReceived(timerLeft);
    }

    public void OnHeartbeatReceived(long timestamp)
    {
        clientCore?.OnHeartbeatReceived(timestamp);
    }
}

