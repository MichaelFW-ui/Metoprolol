using System;

namespace Network.Messages
{
    public enum NetworkMessageType
    {
        Lobby,
        MjaiEvents,
        SyncTimer,
        Heartbeat
    }

    public class NetworkMessage
    {
        public NetworkMessageType Type { get; set; }
        public string Payload { get; set; }
    }
}
