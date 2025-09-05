using UnityEngine;

public class ServerGameCore : MonoBehaviour
{
    private readonly ServerStoredInfo storedInfo = new();

    public bool TryRegister(string playerId, string passwordMd5)
    {
        return storedInfo.TryRegister(playerId, passwordMd5, playerId);
    }

    public bool TryLogin(string playerId, string passwordMd5)
    {
        return storedInfo.TryLogin(playerId, passwordMd5, out _);
    }

    public void OnMjaiEvents(string playerId, string json)
    {
        // TODO: handle game events
    }

    public void OnSyncTimerReceived(string playerId, float timerLeft)
    {
    }

    public void OnHeartbeatReceived(string playerId, long timestamp)
    {
    }

    public void HandlePlayerDisconnect(string playerId)
    {
    }

    public string CreateRoom(string playerId)
    {
        return "NOT IMPLEMENTED";
    }
}
