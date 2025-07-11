using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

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
            AvatarId = login.AvatarId,
            IPAddress = login.IPAddress
        };

        var json = JsonConvert.SerializeObject(joinedMsg);
        NetworkBridge.Instance.BroadcastLobbyMessage(json);

    }


    public void OnPlayerAction(int playerId, string json)
    {
        // Debug.Log($"[PlayerAction] {playerId}: {json}");
        // TODO: parse json and apply to game state
    }

    public void OnLobbyMessage(ulong clientId, string json)
    {
        var message = LobbyMessage.Parse(json);

        switch (message.Type)
        {
            case "login":
                HandleLogin(clientId, (PlayerLoginInfo)message);
                break;

            case "ready":
                var ready = (ReadyInfo)message;
                // HandleReady(ready);
                break;

            case "joined":
                var joined = (PlayerJoinedInfo)message;
                // HandlePlayerJoined(joined);
                break;

            default:
                Debug.LogWarning($"Unknown LobbyMessage type: {message.Type}");
                break;
        }
    }



}
