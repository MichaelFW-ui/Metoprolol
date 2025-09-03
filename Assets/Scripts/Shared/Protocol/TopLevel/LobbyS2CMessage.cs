using Unity.Netcode;

public struct LobbyS2CMessage : INetworkSerializable
{
    public string Json;

    public LobbyS2CMessage(string json)
    {
        Json = json;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Json);
    }

    public override string ToString() => Json;
}
