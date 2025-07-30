using Unity.Collections;
using Unity.Netcode;

public struct SyncTimerMessage : INetworkSerializable
{
    public enum Direction : byte
    {
        Client2Server = 0,
        Server2Client = 1
    }

    public Direction direction;

    public int roomId;
    public int playerId;

    public float timerLeft;

    public SyncTimerMessage(Direction direction, int roomId, int playerId, float timerLeft)
    {
        this.direction = direction;
        this.roomId = roomId;
        this.playerId = playerId;
        this.timerLeft = timerLeft;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref direction);
        serializer.SerializeValue(ref roomId);
        serializer.SerializeValue(ref playerId);
        serializer.SerializeValue(ref timerLeft);
    }
}
