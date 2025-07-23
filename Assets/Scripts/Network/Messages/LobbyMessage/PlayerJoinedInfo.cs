public class PlayerJoinedInfo : LobbyMessage
{
    public string PlayerId;
    public string Nickname;
    public string AvatarId;
    public string IPAddress;

    public string roomId;

    public PlayerJoinedInfo() => Type = LobbyMessage.MessageTypes.Joined;
}
