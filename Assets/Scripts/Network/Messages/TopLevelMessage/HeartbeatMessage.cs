using Unity.Collections;
using Unity.Netcode;

public struct HeartbeatMessage : INetworkSerializable
{
    public long timestamp; // 可选时间戳字段

    public HeartbeatMessage(long timestamp = 0)
    {
        this.timestamp = timestamp;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref timestamp);
    }
}