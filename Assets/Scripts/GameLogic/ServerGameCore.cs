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

    private Dictionary<ulong, string> clientIdToPlayerId = new();
    private HashSet<string> readyPlayers = new();


    public ServerGameCore()
    {
    }


    private void HandlePlayerRegister(PlayerRegisterInfo info)
    {
        if (!storedInfo.TryRegister(info.PlayerId, info.Password, info.Nickname))
        {
            Debug.LogError($"[Register] 注册失败：{info.PlayerId}");
            return;
        }

        Debug.Log($"[Register] 注册成功：{info.PlayerId}（{info.Nickname}）");
    }

    private void HandleReady(ReadyInfo info)
    {
        if (readyPlayers.Contains(info.PlayerId))
        {
            Debug.LogWarning($"[Ready] 玩家 {info.PlayerId} 已经准备");
            return;
        }

        readyPlayers.Add(info.PlayerId);
        Debug.Log($"[Ready] 玩家准备完毕：{info.PlayerId}（{info.Nickname}）");

        // 若达到房间人数要求可以开始游戏（示例）
        if (readyPlayers.Count >= 4)
        {
            Debug.Log("[Ready] 房间已满，准备开始对局...");
            // TODO: 启动游戏逻辑，进入 start_kyoku 等流程
        }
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
            case LobbyMessage.MessageTypes.Login:
                HandleLogin(clientId, (PlayerLoginInfo)message);
                break;

            case LobbyMessage.MessageTypes.Ready:
                var ready = (ReadyInfo)message;
                // HandleReady(ready);
                break;

            case LobbyMessage.MessageTypes.Joined:
                var joined = (PlayerJoinedInfo)message;
                // HandlePlayerJoined(joined);
                break;
            
            case LobbyMessage.MessageTypes.Register:
                var register = (PlayerRegisterInfo)message;
                HandlePlayerRegister(register);
                break;

            default:
                Debug.LogWarning($"Unknown LobbyMessage type: {message.Type}");
                break;
        }
    }



}
