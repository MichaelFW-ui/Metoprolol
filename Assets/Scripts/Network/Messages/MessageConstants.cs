using System;

namespace Network.Messages
{
    public static class MessageConstants
    {
        // 服务端接收的消息
        public static class ServerReceives
        {
            public const string PlayerAction = "PlayerAction";
            public const string LobbyMessage = "LobbyMessage";
            public const string SyncTimer = "SyncTimer";
            public const string Heartbeat = "Heartbeat";
        }

        // 客户端接收的消息
        public static class ClientReceives
        {
            public const string LobbyMessage = "LobbyMessage";
            public const string SyncTimer = "SyncTimer";
            public const string Heartbeat = "Heartbeat";
            public const string MjaiEvents = "MjaiEvents";
        }
    }
}