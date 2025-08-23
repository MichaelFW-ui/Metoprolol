using System.Collections.Generic;
using UnityEngine;

public class NetworkFacade : MonoBehaviour, IServerNetworkHandler
{
    public static NetworkFacade Instance;

    private Dictionary<ulong, string> clientIdToPlayerId = new();
    private Dictionary<string, ulong> playerIdToClientId = new();

    private ServerGameCore serverCore;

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

    public void BindServerCore(ServerGameCore core)
    {
        serverCore = core;
    }

    private void BindPlayer(ulong clientId, string playerId)
    {
        clientIdToPlayerId[clientId] = playerId;
        playerIdToClientId[playerId] = clientId;
    }

    public void RemovePlayer(string playerId)
    {
        if (playerIdToClientId.TryGetValue(playerId, out var clientId))
        {
            playerIdToClientId.Remove(playerId);
            clientIdToPlayerId.Remove(clientId);
        }
    }

    public void SendMjaiEvents(string playerId, List<string> jsonEvents)
    {
        if (playerIdToClientId.TryGetValue(playerId, out var clientId))
        {
            NetworkBridge.Instance.SendMjaiEventsToClient(clientId, jsonEvents);
        }
    }

    public void BroadcastMjaiEvents(List<string> jsonEvents)
    {
        NetworkBridge.Instance.BroadcastMjaiEvents(jsonEvents);
    }

    public void SendLobbyMessage(string playerId, string lobbyJson)
    {
        if (playerIdToClientId.TryGetValue(playerId, out var clientId))
        {
            NetworkBridge.Instance.SendLobbyMessageToClient(clientId, lobbyJson);
        }
    }

    public void BroadcastLobbyMessage(string lobbyJson)
    {
        NetworkBridge.Instance.BroadcastLobbyMessage(lobbyJson);
    }

    public void SendLobbyMessageToServer(string playerId, string lobbyJson)
    {
        NetworkBridge.Instance.SendLobbyMessageToServer(playerId, lobbyJson);
    }

    public void SendPlayerActionToServer(string playerId, string json)
    {
        NetworkBridge.Instance.SendPlayerActionToServer(playerId, json);
    }

    public void SendHeartbeat(long timestamp = 0)
    {
        NetworkBridge.Instance.SendHeartbeat(timestamp);
    }

    // ===== IServerNetworkHandler =====
    public void OnPlayerAction(ulong clientId, string playerId, string json)
    {
        BindPlayer(clientId, playerId);
        serverCore.OnPlayerAction(playerId, json);
    }

    public void OnLobbyMessage(ulong clientId, string playerId, string json)
    {
        BindPlayer(clientId, playerId);
        serverCore.OnLobbyMessage(playerId, json);
    }

    public void OnSyncTimerReceived(ulong clientId, float timerLeft)
    {
        if (clientIdToPlayerId.TryGetValue(clientId, out var playerId))
        {
            serverCore.OnSyncTimerReceived(playerId, timerLeft);
        }
    }

    public void OnHeartbeatReceived(ulong clientId, long timestamp)
    {
        if (clientIdToPlayerId.TryGetValue(clientId, out var playerId))
        {
            serverCore.OnHeartbeatReceived(playerId, timestamp);
        }
    }

    public void OnClientDisconnected(ulong clientId)
    {
        if (clientIdToPlayerId.TryGetValue(clientId, out var playerId))
        {
            RemovePlayer(playerId);
            serverCore.HandlePlayerDisconnect(playerId);
        }
    }
}
