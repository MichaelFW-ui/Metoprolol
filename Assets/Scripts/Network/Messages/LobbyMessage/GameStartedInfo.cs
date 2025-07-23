using Newtonsoft.Json;
using System.Collections.Generic;

public class GameStartedInfo : LobbyMessage
{
    [JsonProperty("room_id")]
    public string RoomId { get; set; }
    
    [JsonProperty("game_id")]
    public string GameId { get; set; }
    
    [JsonProperty("players")]
    public List<PlayerSeatInfo> Players { get; set; }
    
    [JsonProperty("initial_config")]
    public string InitialConfig { get; set; }

    public GameStartedInfo() => Type = LobbyMessage.ServerToClient.GameStarted;
}

public class PlayerSeatInfo
{
    [JsonProperty("player_id")]
    public string PlayerId { get; set; }
    
    [JsonProperty("in_game_id")] 
    public int InGameId { get; set; }
    
    [JsonProperty("initial_score")]
    public int InitialScore { get; set; }
}