public class PlayerReadyInfo : LobbyMessage
{
    public string PlayerId;
    public string Nickname;
    public string AvatarUrl;
    public string IP;
    public string Password;

    public PlayerReadyInfo() => Type = LobbyMessage.ClientToServer.Ready;
}
