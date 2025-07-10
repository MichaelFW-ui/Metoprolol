using Unity.Netcode;
using Unity.Collections;

public struct InitialHandMessage : INetworkSerializable
{
    public int PlayerId;
    public FixedString128Bytes[] Tiles;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        for (int i = 0; i < Tiles.Length; i++)
        {
            serializer.SerializeValue(ref Tiles[i]);
        }
    }
}

public struct TilePlayedMessage : INetworkSerializable
{
    public int PlayerId;
    public FixedString128Bytes Tile;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref PlayerId);
        serializer.SerializeValue(ref Tile);
    }
}
