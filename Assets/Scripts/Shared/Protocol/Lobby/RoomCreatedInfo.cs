using Newtonsoft.Json;
using System.Collections.Generic;

public class RoomCreatedInfo : LobbyMessage
{
    [JsonProperty("room_id")]
    public int RoomId { get; set; }
    
    
    [JsonProperty("host_player_id")]
    public string HostPlayerId { get; set; }
    
    
    [JsonProperty("current_players")]
    public List<string> CurrentPlayers { get; set; }

    public RoomCreatedInfo() => Type = LobbyMessage.ServerToClient.RoomCreated;
}