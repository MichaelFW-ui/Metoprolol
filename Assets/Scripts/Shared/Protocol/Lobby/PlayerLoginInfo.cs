public class PlayerLoginInfo : LobbyMessage
{
    public string PlayerId;
    // public string Nickname;
    // public string AvatarId;
    public string IPAddress;
    public string Password;

    public PlayerLoginInfo() => Type = LobbyMessage.ClientToServer.Login;
}
