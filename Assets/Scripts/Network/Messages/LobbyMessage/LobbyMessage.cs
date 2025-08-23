using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public abstract class LobbyMessage
{
    // Client to Server 消息类型
    public static class ClientToServer
    {
        public const string Register = "register";
        public const string Login = "login";
        public const string CreateRoom = "create_room";
        public const string JoinRoom = "join_room";
        public const string Ready = "ready";
        public const string StartGame = "start_game";
        public const string RequestRecentGames = "request_recent_games";
        public const string RequestOnlinePlayers = "request_online_players";
        public const string RequestOnlineFriends = "request_online_friends";
        public const string RequestFriendInvites = "request_friend_invites";
    }

    // Server to Client 消息类型
    public static class ServerToClient
    {
        public const string OperationSuccess = "operation_success";
        public const string OperationFailed = "operation_failed";
        public const string RoomCreated = "room_created";
        public const string RoomJoined = "room_joined";
        public const string GameStarted = "game_started";
        public const string PlayerStatusUpdate = "player_status_update";
        public const string PlayerProfileInfo = "player_profile_info";
        public const string PlayerGamesInfo = "player_games_info";
    }

    [JsonProperty("type")]
    public string Type { get; set; }

    public static LobbyMessage Parse(string json)
    {
        var type = JObject.Parse(json)["type"]?.ToString();
        return type switch
        {
            ClientToServer.Register => JsonConvert.DeserializeObject<PlayerRegisterInfo>(json),
            ClientToServer.Login => JsonConvert.DeserializeObject<PlayerLoginInfo>(json),
            ClientToServer.CreateRoom => JsonConvert.DeserializeObject<CreateRoomRequest>(json),
            ClientToServer.JoinRoom => JsonConvert.DeserializeObject<JoinRoomRequest>(json),
            ClientToServer.Ready => JsonConvert.DeserializeObject<PlayerReadyInfo>(json),
            ClientToServer.StartGame => JsonConvert.DeserializeObject<StartGameRequest>(json),
            ClientToServer.RequestRecentGames => JsonConvert.DeserializeObject<RequestRecentGames>(json),
            ClientToServer.RequestOnlinePlayers => JsonConvert.DeserializeObject<RequestOnlinePlayers>(json),
            ClientToServer.RequestOnlineFriends => JsonConvert.DeserializeObject<RequestOnlineFriends>(json),
            ClientToServer.RequestFriendInvites => JsonConvert.DeserializeObject<RequestFriendInvites>(json),
            ServerToClient.OperationSuccess => JsonConvert.DeserializeObject<OperationResult>(json),
            ServerToClient.OperationFailed => JsonConvert.DeserializeObject<OperationResult>(json),
            ServerToClient.RoomCreated => JsonConvert.DeserializeObject<RoomCreatedInfo>(json),
            ServerToClient.RoomJoined => JsonConvert.DeserializeObject<RoomJoinedInfo>(json),
            ServerToClient.GameStarted => JsonConvert.DeserializeObject<GameStartedInfo>(json),
            ServerToClient.PlayerStatusUpdate => JsonConvert.DeserializeObject<PlayerStatusUpdate>(json),
            ServerToClient.PlayerProfileInfo => JsonConvert.DeserializeObject<PlayerProfileInfo>(json),
            ServerToClient.PlayerGamesInfo => JsonConvert.DeserializeObject<PlayerGamesInfo>(json),
            _ => throw new JsonException($"Unknown lobby message type: {type}")
        };
    }
}