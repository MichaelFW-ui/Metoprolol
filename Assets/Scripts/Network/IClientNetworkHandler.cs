using System.Collections.Generic;

public interface IClientNetworkHandler
{
    void OnMjaiEventsReceived(List<string> mjaiEvents);
    void OnLobbyMessage(string json);
    void OnSyncTimerReceived(float timerLeft);
    void OnHeartbeatReceived(long timestamp);
}
