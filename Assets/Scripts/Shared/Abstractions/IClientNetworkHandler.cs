using System.Collections.Generic;
using Networking.Protocol;

public interface IClientNetworkHandler
{
    void OnMjaiEventsReceived(List<string> mjaiEvents);
    void OnSyncTimerReceived(float timerLeft);
    void OnHeartbeatReceived(long timestamp);
    void OnPlayerStatusReceived(PlayerStatusDto status);
    void OnTransportDisconnected();
}
