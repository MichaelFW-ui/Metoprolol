[System.Serializable]
public class LobbyMessageWrapper
{
    public string Type; // "ready", "login", "joined" 等
    public string Payload; // 被 JsonUtility 序列化的字符串
}

[System.Serializable]
public class PlayerLoginInfo
{
    public string PlayerId;
    public string Nickname;
    public string AvatarId;
    public string IPAddress;
    public string Password;
}


[System.Serializable]
public class PlayerJoinedInfo
{
    public string PlayerId;
    public string Nickname;
    public string AvatarId;
    public string IPAddress;
}


[System.Serializable]
public class ReadyInfo
{
    public string PlayerId;
    public string Nickname;
    public string AvatarUrl;
    public string IP;
    public string Password;
}
