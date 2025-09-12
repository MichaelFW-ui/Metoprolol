using Networking.Protocol;

public interface IClientNetworkHandler
{
    void OnMjaiBatchReceived(MjaiBatchDto batch);
    void OnSyncTimerReceived(float timerLeft);
    void OnHeartbeatReceived(long timestamp);
    void OnPlayerStatusReceived(PlayerStatusDto status);
    void OnTransportDisconnected();
}
