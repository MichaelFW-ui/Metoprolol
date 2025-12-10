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
            public const string RoomSettingsUpdate = "lobby/room/settings/update";  // 房间设置更新（Request）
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
            public const string RoomReady = "lobby/room/ready/state";
            public const string RoomSettingsChanged = "lobby/room/settings/changed";  // 房间设置变更事件
            public const string RoomInfo = "lobby/room/info";                         // 房间完整信息事件
            public const string RoomLeft = "lobby/room/left";                         // 玩家离开房间事件
            public const string GameStarted = "match/started";
            public const string PlayerStatus = "lobby/player/status";
            public const string ProfileInfo = "lobby/profile/info";
            public const string PlayerGamesInfo = "lobby/profile/games";
            public const string Mjai = "mjai/events";
            public const string Heartbeat = "sys/heartbeat";
        }

        public static class InGame
        {
            public const string ToggleSet = "match/toggle/set"; // requires ToggleDto.Type
            public const string ToggleGet = "match/toggle/get"; // requires ToggleDto.Type
            public const string MjaiAction = "match/mjai/action";
            public const string MjaiSync = "match/mjai/sync";
            public const string Dice = "match/dice";

        }
    }
}
