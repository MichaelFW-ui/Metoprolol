using Unity.Netcode;

public struct LobbyC2SMessage : INetworkSerializable
{
    public string Json;

    public LobbyC2SMessage(string json)
    {
        Json = json;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Json);
    }

    public override string ToString() => Json;
}
