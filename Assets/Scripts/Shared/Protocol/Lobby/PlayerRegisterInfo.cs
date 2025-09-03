public class PlayerRegisterInfo : LobbyMessage
{
    public string PlayerId;
    // public string Nickname;
    public string Password;

    public PlayerRegisterInfo() => Type = LobbyMessage.ClientToServer.Register;
}
