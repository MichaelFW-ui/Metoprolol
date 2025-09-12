namespace Networking.Protocol
{
    public static class RoutesDefs
    {
        public static class Lobby
        {
            public const string Register = "lobby/auth/register";
            public const string Login = "lobby/auth/login";
            public const string ProfileGet = "lobby/profile/get";
            public const string RoomCreate = "lobby/room/create";
            public const string RoomJoin = "lobby/room/join";
            public const string RoomLeave = "lobby/room/leave";
            public const string RoomReady = "lobby/room/ready";
            public const string StartGame = "match/start";
            public const string RecentGames = "lobby/recent/list";
            public const string OnlinePlayers = "lobby/online/players";
            public const string OnlineFriends = "lobby/online/friends";
            public const string FriendInvites = "lobby/friend/invites";
        }

        public static class Events
        {
            public const string RoomCreated = "lobby/room/created";
            public const string RoomJoined = "lobby/room/joined";
            public const string GameStarted = "match/started";
            public const string PlayerStatus = "lobby/player/status";
            public const string ProfileInfo = "lobby/profile/info";
            public const string PlayerGamesInfo = "lobby/profile/games";
            public const string Mjai = "mjai/events";
            public const string Heartbeat = "sys/heartbeat";
        }

        public static class InGame
        {
            public const string Li = "match/li/toggle";
            public const string Hu = "match/hu/toggle";
            public const string Ming = "match/ming/toggle";
            public const string Qie = "match/qie/toggle";
            public const string MjaiAction = "match/mjai/action";   // Client → Server: 玩家动作（Request）
            public const string MjaiAck = "match/mjai/ack";      // Client → Server: 批量确认（Request or Publish）
            public const string MjaiSync = "match/mjai/sync";     // Client → Server: 断线补发（Request）
            public const string Dice = "match/dice";
            
        }
    }
}
