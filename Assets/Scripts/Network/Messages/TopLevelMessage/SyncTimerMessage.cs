using Unity.Collections;
using Unity.Netcode;

public struct SyncTimerMessage : INetworkSerializable
{
    public enum Direction
    {
        Client2Server,
        Server2Client
    }

    public Direction direction;
    public float timerLeft;

    public SyncTimerMessage(Direction direction, float timerLeft)
    {
        this.direction = direction;
        this.timerLeft = timerLeft;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref direction);
        serializer.SerializeValue(ref timerLeft);
    }
}