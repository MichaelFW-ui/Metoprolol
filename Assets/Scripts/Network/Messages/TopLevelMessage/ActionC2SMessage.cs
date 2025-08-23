using Unity.Netcode;

public struct ActionC2SMessage : INetworkSerializable
{
    public string PlayerId;
    public string Json;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref PlayerId);
        serializer.SerializeValue(ref Json);
    }

    public override string ToString() => Json;
}
