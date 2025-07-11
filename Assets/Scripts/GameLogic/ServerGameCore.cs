using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;


public class ServerGameCore
{
    private Dictionary<int, List<string>> playerHands = new();
    private Queue<string> tileWall = new();

    private ServerStoredInfo storedInfo = new();



    public ServerGameCore()
    {
        InitWall();
    }

    void InitWall()
    {
        // var wall = MahjongTileGenerator.GenerateShuffledWall();
        List<string> wall = new();
        tileWall = new Queue<string>(wall);
    }






    private void HandleLogin(ulong clientId, PlayerLoginInfo login)
    {
        if (!storedInfo.TryLogin(login.PlayerId, login.Password, out var record))
        {
            Debug.LogError($"[Login] 登录失败：{login.PlayerId}");
            return;
        }

        storedInfo.UpdateLoginInfo(login);
        Debug.Log($"[Login] 登录成功：{login.Nickname}（{login.IPAddress}）");

        // 可广播给其他人
        var joinedMsg = new PlayerJoinedInfo
        {
            PlayerId = login.PlayerId,
            Nickname = login.Nickname,
            AvatarId = login.AvatarId
        };

        var json = JsonUtility.ToJson(joinedMsg);
        var _warpper = new LobbyMessageWrapper
        {
            Type = "Joined",
            Payload = json
        };
        json = JsonUtility.ToJson(_warpper);
        NetworkBridge.Instance.BroadcastLobbyMessage(json);
    }


    public void OnPlayerAction(int playerId, string json)
    {
        // Debug.Log($"[PlayerAction] {playerId}: {json}");
        // TODO: parse json and apply to game state
    }

   public void OnLobbyMessage(ulong clientid, string json)
{
    var wrapper = JsonUtility.FromJson<LobbyMessageWrapper>(json);

    switch (wrapper.Type)
    {
        case "ready":
            var readyInfo = JsonUtility.FromJson<ReadyInfo>(wrapper.Payload);
            // HandleReady(readyInfo);
            break;

        case "login":
            var loginInfo = JsonUtility.FromJson<PlayerLoginInfo>(wrapper.Payload);
            HandleLogin(clientid, loginInfo);
            break;

        case "joined":
            var joinedInfo = JsonUtility.FromJson<PlayerJoinedInfo>(wrapper.Payload);
            // HandlePlayerJoined(joinedInfo);
            break;

        default:
            Debug.LogWarning($"Unknown LobbyMessage type: {wrapper.Type}");
            break;
    }
}


}
