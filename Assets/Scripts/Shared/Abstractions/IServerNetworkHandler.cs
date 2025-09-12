using Networking.Protocol;

public interface IServerNetworkHandler
{
    void OnMjaiAction(ulong clientId, MjaiActionReq req);
    MjaiBatchDto SyncMjai(ulong clientId, MjaiSyncReq req);
    void OnSyncTimerReceived(ulong clientId, float timerLeft);
    void OnHeartbeatReceived(ulong clientId, long timestamp);
    void OnClientDisconnected(ulong clientId);
}
