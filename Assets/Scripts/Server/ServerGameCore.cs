using UnityEngine;

public class ServerGameCore : MonoBehaviour, IServerGameCore
{
    public IServerAuthCore Auth { get; private set; }
    public IServerRoomCore Room { get; private set; }

    private readonly ServerStoredInfo storedInfo = new();
    public ServerStoredInfo StoredInfo => storedInfo;

    void Awake()
    {
        Auth = new ServerAuthCore(storedInfo);
        Room = new ServerRoomCore(storedInfo);
    }
}
