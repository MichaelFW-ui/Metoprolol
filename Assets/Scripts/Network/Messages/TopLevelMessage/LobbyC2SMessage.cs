using Unity.Netcode;

public struct LobbyC2SMessage : INetworkSerializable
{
    public string PlayerId;
    public string Json;

    public LobbyC2SMessage(string playerId, string json)
    {
        PlayerId = playerId;
        Json = json;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref PlayerId);
        serializer.SerializeValue(ref Json);
    }

    public override string ToString() => Json;
}
