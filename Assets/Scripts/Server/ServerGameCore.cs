using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;


public class ServerGameCore : MonoBehaviour
{
    private const float HeartbeatInterval = 5f; // 心跳发送间隔(秒)
    private const float HeartbeatTimeout = 15f; // 心跳超时时间(秒)
    private Dictionary<string, float> lastHeartbeatTimes = new(); // 玩家最后心跳时间
    private Coroutine heartbeatCoroutine;
    // private Game game;

    private ServerStoredInfo storedInfo = new();

    private ServerLobby lobby;
    private Dictionary<string, int> playerIdToRoomId = new();  // playerId → roomId

    private OnlinePlayer[] onlinePlayers;

    private Dictionary<int, GameRoom> rooms = new();
    private ServerTimerManager serverTimerManager = new();



    public ServerGameCore()
    {
        heartbeatCoroutine = StartCoroutine(HeartbeatRoutine());
        // 初始化一个默认房间
        var defaultRoom = new GameRoom(1);
        rooms.Add(114, defaultRoom);
    }

    // 房间管理方法
    public bool CreateRoom(int roomId)
    {
        if (rooms.ContainsKey(roomId))
            return false;

        rooms.Add(roomId, new GameRoom(roomId));
        return true;
    }

    public bool RemoveRoom(int roomId)
    {
        if (!rooms.ContainsKey(roomId))
            return false;

        // 移除房间前清除所有玩家的映射
        foreach (var playerId in rooms[roomId].Players)
        {
            playerIdToRoomId.Remove(playerId);
        }

        return rooms.Remove(roomId);
    }

    public bool AddPlayerToRoom(string playerId, int roomId)
    {
        if (!rooms.TryGetValue(roomId, out var room) || !room.AddPlayer(playerId))
            return false;

        playerIdToRoomId[playerId] = roomId;
        return true;
    }

    public bool RemovePlayerFromRoom(string playerId)
    {
        if (!playerIdToRoomId.TryGetValue(playerId, out var roomId))
            return false;

        if (rooms.TryGetValue(roomId, out var room))
        {
            room.RemovePlayer(playerId);
        }

        return playerIdToRoomId.Remove(playerId);
    }


    private void HandlePlayerRegister(PlayerRegisterInfo info)
    {
        OperationResult result;
        string defaultNickname = info.PlayerId + new System.Random().Next(1000, 10000);
        if (!storedInfo.TryRegister(info.PlayerId, info.Password, defaultNickname))
        {
            Debug.LogError($"[Register] 注册失败：{info.PlayerId}");
            result = new OperationResult
            {
                Success = false,
                ErrorCode = 1,
                Message = "Register failed",
                RequestId = info.PlayerId
            };
        }
        else
        {
            Debug.Log($"[Register] 注册成功：{info.PlayerId}（{defaultNickname}）");
            result = new OperationResult
            {
                Success = true,
                ErrorCode = 0,
                Message = "Register success",
                RequestId = info.PlayerId
            };
        }

        result.Type = result.Success ? LobbyMessage.ServerToClient.OperationSuccess : LobbyMessage.ServerToClient.OperationFailed;
        var json = JsonConvert.SerializeObject(result);
        ServerNetworkFacade.Instance.SendLobbyMessage(info.PlayerId, json);
    }

    private void HandleReady(PlayerReadyInfo info)
    {
        // 确保玩家已加入房间
        if (!playerIdToRoomId.TryGetValue(info.PlayerId, out var roomId) ||
            !rooms.TryGetValue(roomId, out var room) ||
            !room.AddPlayer(info.PlayerId))
        {
            Debug.LogWarning($"[Ready] 无法将玩家 {info.PlayerId} 加入房间");
            return;
        }

        if (!rooms[roomId].SetPlayerReady(info.PlayerId, true))
        {
            Debug.LogWarning($"[Ready] 玩家 {info.PlayerId} 准备状态设置失败");
            return;
        }

        Debug.Log($"[Ready] 玩家准备完毕：{info.PlayerId}（{info.Nickname}）");

        // 检查房间是否已满
        if (rooms[roomId].IsFull() && rooms[roomId].ReadyPlayers.Count >= 4)
        {
            Debug.Log("[Ready] 房间已满，准备开始对局...");
            rooms[roomId].AssignInGameIds();
            // TODO: 启动游戏逻辑，进入 start_kyoku 等流程
        }
    }


    private void HandleLogin(PlayerLoginInfo login)
    {
        if (!storedInfo.TryLogin(login.PlayerId, login.Password, out var record))
        {
            Debug.LogError($"[Login] 登录失败：{login.PlayerId}");
            return;
        }

        Debug.Log($"[Login] 登录成功：{record.Nickname}（{record.IPAddress}）");

        // 广播玩家状态更新
        var statusUpdate = new PlayerStatusUpdate
        {
            PlayerId = record.PlayerId,
            Nickname = record.Nickname,
            AvatarId = record.AvatarId,
            IsOnline = true,
            RoomId = 0,
            IsReady = false,
            LastActiveTime = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        };

        var json = JsonConvert.SerializeObject(statusUpdate);
        ServerNetworkFacade.Instance.BroadcastLobbyMessage(json);

    }


    public void OnPlayerAction(string playerId, string json)
    {
        // Debug.Log($"[PlayerAction] {playerId}: {json}");
        // TODO: parse json and apply to game state
    }

    public void OnLobbyMessage(string playerId, string json)
    {
        var message = LobbyMessage.Parse(json);

        switch (message.Type)
        {
            case LobbyMessage.ClientToServer.Login:
                HandleLogin((PlayerLoginInfo)message);
                break;

            case LobbyMessage.ClientToServer.Ready:
                var ready = (PlayerReadyInfo)message;
                HandleReady(ready);
                break;

            // case LobbyMessage.ServerToClient.RoomJoined:
            //     var joined = (RoomJoinedInfo)message;
            //     // HandlePlayerJoined(joined);
            //     break;

            case LobbyMessage.ClientToServer.Register:
                var register = (PlayerRegisterInfo)message;
                HandlePlayerRegister(register);
                break;

            default:
                Debug.LogWarning($"Unknown LobbyMessage type: {message.Type}");
                break;
        }
    }


    public void OnSyncTimerReceived(string playerId, float timerLeft)
    {
        Debug.Log($"[SyncTimer] 剩余时间: {timerLeft}, 来自: {playerId}");
        // TODO: 更新UI计时器显示
    }

    public void OnHeartbeatReceived(string playerId, long timestamp)
    {
        Debug.Log($"[Heartbeat] 时间戳: {timestamp}, 来自: {playerId}");
        lastHeartbeatTimes[playerId] = Time.time;
    }

    private IEnumerator HeartbeatRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(HeartbeatInterval);
            
            // 发送心跳给所有客户端
            ServerNetworkFacade.Instance.SendHeartbeat();
            
            // 检测超时玩家
            var currentTime = Time.time;
            var timeoutPlayers = new List<string>();

            foreach (var kvp in lastHeartbeatTimes)
            {
                if (currentTime - kvp.Value > HeartbeatTimeout)
                {
                    timeoutPlayers.Add(kvp.Key);
                }
            }

            // 处理超时玩家
            foreach (var playerId in timeoutPlayers)
            {
                Debug.LogWarning($"[Heartbeat] 玩家 {playerId} 心跳超时");
                lastHeartbeatTimes.Remove(playerId);

                HandlePlayerDisconnect(playerId);
                ServerNetworkFacade.Instance.RemovePlayer(playerId);
                Debug.LogWarning($"[Heartbeat] 玩家 {playerId} 因心跳超时掉线");
            }
        }
    }

        public void HandlePlayerDisconnect(string playerId)
        {
            // 从房间移除玩家
            RemovePlayerFromRoom(playerId);

            // 广播玩家离线状态
            var statusUpdate = new PlayerStatusUpdate
            {
                PlayerId = playerId,
                IsOnline = false,
                LastActiveTime = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };

            var json = JsonConvert.SerializeObject(statusUpdate);
            ServerNetworkFacade.Instance.BroadcastLobbyMessage(json);
        }

    private void OnDestroy()
    {
        if (heartbeatCoroutine != null)
        {
            StopCoroutine(heartbeatCoroutine);
        }
    }
}

