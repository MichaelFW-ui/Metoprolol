using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public class NetworkFacade : MonoBehaviour, IServerNetworkHandler, IClientNetworkHandler
{
    public static NetworkFacade Instance;

    private Dictionary<ulong, string> clientIdToPlayerId = new();
    private Dictionary<string, ulong> playerIdToClientId = new();

    private ServerGameCore serverCore;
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

    public void BindServerCore(ServerGameCore core)
    {
        serverCore = core;
    }

    public void BindClientCore(IClientNetworkHandler core)
    {
        clientCore = core;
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

    public void SendLobbyMessageToServer(string lobbyJson)
    {
        NetworkBridge.Instance.SendLobbyMessageToServer(lobbyJson);
    }

    public void SendPlayerActionToServer(string json)
    {
        NetworkBridge.Instance.SendPlayerActionToServer(json);
    }

    public void SendHeartbeat(long timestamp = 0)
    {
        NetworkBridge.Instance.SendHeartbeat(timestamp);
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

    // ===== IServerNetworkHandler =====
    public void OnPlayerAction(ulong clientId, string json)
    {
        if (clientIdToPlayerId.TryGetValue(clientId, out var playerId))
        {
            serverCore.OnPlayerAction(playerId, json);
        }
    }

    public void OnLobbyMessage(ulong clientId, string json)
    {
        try
        {
            var obj = JObject.Parse(json);
            var playerId = obj["player_id"]?.ToString() ?? obj["PlayerId"]?.ToString();
            if (!string.IsNullOrEmpty(playerId))
            {
                BindPlayer(clientId, playerId);
            }
        }
        catch (JsonException)
        {
            // ignore malformed json
        }

        string boundId = clientIdToPlayerId.TryGetValue(clientId, out var pid) ? pid : null;
        serverCore.OnLobbyMessage(boundId, json);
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
