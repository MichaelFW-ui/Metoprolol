using Newtonsoft.Json;

public class StartGameRequest : LobbyMessage
{
    [JsonProperty("player_id")]
    public string PlayerId { get; set; }
    
    [JsonProperty("room_id")]
    public string RoomId { get; set; }
    
    [JsonProperty("game_config")]
    public string GameConfig { get; set; }

    public StartGameRequest() => Type = LobbyMessage.ClientToServer.StartGame;
}