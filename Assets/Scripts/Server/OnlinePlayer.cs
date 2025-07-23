using System.Collections.Generic;


public class OnlinePlayer
{
    public enum PlayerState
    {
        InLobby,
        InLobbyMatching,
        InRoomNotReady,
        InRoomReady,
        InRoomInGame
    }

    public string PlayerId;
    public string Nickname;
    public string AvatarUrl;

    public string IP;

    public PlayerState state;

}
