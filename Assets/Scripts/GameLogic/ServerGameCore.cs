using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public class ServerGameCore  : MonoBehaviour
{
    private Dictionary<int, List<string>> playerHands = new();
    private Queue<string> tileWall = new();

    private ServerStoredInfo storedInfo = new();

    // ID映射关系
    private Dictionary<ulong, string> clientIdToPlayerId = new();  // clientId → playerId
    private Dictionary<string, ulong> playerIdToClientId = new();  // playerId → clientId
    private Dictionary<string, int> playerIdToGameId = new();      // playerId → gameId
    private Dictionary<int, string> gameIdToPlayerId = new();      // gameId → playerId
    private Dictionary<ulong, int> clientIdToGameId = new();       // clientId → gameId
    private Dictionary<int, ulong> gameIdToClientId = new();       // gameId → clientId
    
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

        // 若达到房间人数要求可以开始游戏
        if (readyPlayers.Count >= 4)
        {
            Debug.Log("[Ready] 房间已满，准备开始对局...");
            AssignGameIds();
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
        
        // 存储clientId和playerId的双向映射
        clientIdToPlayerId[clientId] = login.PlayerId;
        playerIdToClientId[login.PlayerId] = clientId;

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


    // 分配gameId (0-3)
    private void AssignGameIds()
    {
        var players = readyPlayers.ToList();
        
        for (int i = 0; i < players.Count && i < 4; i++)
        {
            string playerId = players[i];
            int gameId = i; // 按顺序分配0-3
            
            playerIdToGameId[playerId] = gameId;
            gameIdToPlayerId[gameId] = playerId;
            
            ulong clientId = playerIdToClientId[playerId];
            clientIdToGameId[clientId] = gameId;
            gameIdToClientId[gameId] = clientId;
        }
    }

    // ID转换方法
    public string GetPlayerId(ulong clientId) => clientIdToPlayerId.TryGetValue(clientId, out var pid) ? pid : null;
    public ulong GetClientId(string playerId) => playerIdToClientId.TryGetValue(playerId, out var cid) ? cid : 0;
    public int GetGameId(string playerId) => playerIdToGameId.TryGetValue(playerId, out var gid) ? gid : -1;
    public string GetPlayerId(int gameId) => gameIdToPlayerId.TryGetValue(gameId, out var pid) ? pid : null;
    public ulong GetClientId(int gameId) => gameIdToClientId.TryGetValue(gameId, out var cid) ? cid : 0;
    public int GetGameId(ulong clientId) => clientIdToGameId.TryGetValue(clientId, out var gid) ? gid : -1;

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


    public void OnSyncTimerReceived(ulong clientId, float timerLeft)
    {
        Debug.Log($"[SyncTimer] 剩余时间: {timerLeft}, 来自: {clientId}");
        // TODO: 更新UI计时器显示
    }

    public void OnHeartbeatReceived(ulong clientId, long timestamp)
    {
        Debug.Log($"[Heartbeat] 时间戳: {timestamp}, 来自: {clientId}");
        // TODO: 处理心跳逻辑
    }
}

