using Newtonsoft.Json;

public class PlayerStatusUpdate : LobbyMessage
{
    [JsonProperty("player_id")]
    public string PlayerId { get; set; }
    
    [JsonProperty("nickname")]
    public string Nickname { get; set; }
    
    [JsonProperty("avatar_id")]
    public string AvatarId { get; set; }
    
    [JsonProperty("is_online")]
    public bool IsOnline { get; set; }
    
    [JsonProperty("room_id")]
    public string RoomId { get; set; }
    
    [JsonProperty("is_ready")]
    public bool IsReady { get; set; }
    
    [JsonProperty("last_active_time")]
    public long LastActiveTime { get; set; }

    public PlayerStatusUpdate() => Type = LobbyMessage.ServerToClient.PlayerStatusUpdate;
}