using Newtonsoft.Json;

public class CreateRoomRequest : LobbyMessage
{
    [JsonProperty("player_id")]
    public string PlayerId { get; set; }
    
    [JsonProperty("room_name")]
    public string RoomName { get; set; }
    
    [JsonProperty("max_players")]
    public int MaxPlayers { get; set; } = 4;

    public CreateRoomRequest() => Type = LobbyMessage.ClientToServer.CreateRoom;
}