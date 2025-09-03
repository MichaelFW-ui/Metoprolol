public class RoomJoinedInfo : LobbyMessage
{
    public string PlayerId;
    public string Nickname;
    public string AvatarId;
    public string IPAddress;

    public int roomId;

    public RoomJoinedInfo() => Type = LobbyMessage.ServerToClient.RoomJoined;
}
