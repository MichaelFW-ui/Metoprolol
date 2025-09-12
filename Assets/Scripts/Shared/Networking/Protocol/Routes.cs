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
            public const string LiSet = "match/li/set";
            public const string LiGet = "match/li/get";
            public const string HuSet = "match/hu/set";
            public const string HuGet = "match/hu/get";
            public const string MingSet = "match/ming/set";
            public const string MingGet = "match/ming/get";
            public const string QieSet = "match/qie/set";
            public const string QieGet = "match/qie/get";
            public const string MjaiAction = "match/mjai/action";
            public const string MjaiSync = "match/mjai/sync";
            public const string Dice = "match/dice";

        }
    }
}
