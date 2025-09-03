using Unity.Netcode;

public struct MjaiS2CEventMessage : INetworkSerializable
{
    public string Json;

    public MjaiS2CEventMessage(string json)
    {
        Json = json;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Json);
    }

    public override string ToString() => Json;
}
