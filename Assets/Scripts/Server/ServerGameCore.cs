using UnityEngine;

public class ServerGameCore : MonoBehaviour
{
    public IServerAuthCore Auth { get; private set; }
    public IServerRoomCore Room { get; private set; }

    void Awake()
    {
        Auth = new ServerAuthCore();
        Room = new ServerRoomCore();
    }
}
