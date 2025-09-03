using Newtonsoft.Json;

public class CreateRoomRequest : LobbyMessage
{
    [JsonProperty("player_id")]
    public string PlayerId { get; set; }

    [JsonProperty("room_id")]
    public int RoomId { get; set; }
    

    public CreateRoomRequest() => Type = LobbyMessage.ClientToServer.CreateRoom;
}