using Newtonsoft.Json;

public class JoinRoomRequest : LobbyMessage
{
    [JsonProperty("player_id")]
    public string PlayerId { get; set; }
    
    [JsonProperty("room_id")] 
    public string RoomId { get; set; }
    
    [JsonProperty("password")]
    public string Password { get; set; }

    public JoinRoomRequest() => Type = LobbyMessage.ClientToServer.JoinRoom;
}