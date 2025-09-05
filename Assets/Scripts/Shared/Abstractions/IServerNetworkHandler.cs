public interface IServerNetworkHandler
{
    void OnMjaiEvents(ulong clientId, string json);
    void OnSyncTimerReceived(ulong clientId, float timerLeft);
    void OnHeartbeatReceived(ulong clientId, long timestamp);
    void OnClientDisconnected(ulong clientId);
}
