public class ReadyInfo : LobbyMessage
{
    public string PlayerId;
    public string Nickname;
    public string AvatarUrl;
    public string IP;
    public string Password;

    public ReadyInfo() => Type = LobbyMessage.MessageTypes.Ready;
}
