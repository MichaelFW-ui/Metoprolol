public interface IServerNetworkHandler
{
    void OnPlayerAction(ulong clientId, string playerId, string json);
    void OnLobbyMessage(ulong clientId, string playerId, string json);
    void OnSyncTimerReceived(ulong clientId, float timerLeft);
    void OnHeartbeatReceived(ulong clientId, long timestamp);
    void OnClientDisconnected(ulong clientId);
}
