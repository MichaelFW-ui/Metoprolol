using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System;
using Networking.Protocol;
using Server.AgentCore;

public sealed class ServerRoomCore : IServerRoomCore
{
    private readonly ServerStoredInfo storedInfo;
    private ServerAgentCore _agentCore;

    public ServerRoomCore(ServerStoredInfo storedInfo)
    {
        this.storedInfo = storedInfo;
    }

    /// <summary>
    /// 设置AgentCore引用
    /// </summary>
    public void SetAgentCore(ServerAgentCore agentCore)
    {
        _agentCore = agentCore;
        if (_agentCore != null)
        {
            // 订阅Agent响应事件
            _agentCore.OnAgentResponseReady += HandleAgentResponse;
        }
    }

    private readonly object _roomLock = new();
    private readonly Dictionary<string, GameRoom> _roomsById = new();
    private readonly Dictionary<string, string> _playerToRoom = new();
    private int _nextRoomId = 1;

    /// <summary>
    /// 处理Agent响应
    /// </summary>
    private void HandleAgentResponse(AgentResponse response)
    {
        try
        {
            // 将Agent响应当作普通玩家动作处理
            OnMjaiAction(response.PlayerId, response.ResponseEvent, response.ResponseSeq, response.RoomId);
            Debug.Log($"[ServerRoomCore] Processed agent response from {response.PlayerId}: {response.ResponseEvent.Type}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[ServerRoomCore] Failed to process agent response: {ex.Message}");
        }
    }

    public void CheckAllMoveOn()
    {
        foreach (var r in _roomsById.Values)
        {
            r.CheckMoveOn();
        }
    }

    #region Room Call

    public void OnPlayerActionCollectionCompleted(CollectionsCompletedArgs args)
    {
        var roomid = args.RoomId;
        var room = _roomsById[roomid];
        Debug.Log($"All collected. This is Seq {room.CurSeq + 1}");
        var reactions = room.Poll();
        DistributeGameReactions(roomid, reactions);
    }

    public void DistributeGameReactions(string roomId, List<MjaiEvent> reactions)
    {
        var room = _roomsById[roomId];
        var filtered = room.EventsFilter(reactions);
        room.lock_moveon = true;
        for (int i = 0; i < 4; ++i)
        {
            var playerId = room.GetPlayerId(i);

            // 检查是否为Agent玩家
            if (ServerAgentCore.IsAgentPlayer(playerId))
            {
                // Agent玩家：通过消息总线发送
                for (int j = 0; j < filtered[i].Count; ++j)
                {
                    _agentCore?.MessageBus.SendMessageToAgent(playerId, filtered[i][j], room.CurSeq + j + 1, roomId);
                    Debug.Log($"[ServerRoomCore] Sent {Newtonsoft.Json.JsonConvert.SerializeObject(filtered[i][j])} to agent {playerId} via message bus");
                }
            }
            else
            {
                // 普通玩家：通过网络发送
                ServerNetworkFacade.Instance.SendMjaiBatch(playerId, filtered[i], roomId, room.CurSeq + 1);
            }
        }
        room.UpdateCurSeq(reactions.Count);
        room.lock_moveon = false;
        room.SetCollecting();
    }
    #endregion

    #region Facade Call

    public void OnMjaiAction(string playerId, MjaiEvent mjaiEvent, long expectedSeq, string roomId)
    {
        try
        {
            if (!string.IsNullOrEmpty(roomId))
            {
                var playerRoomId = GetRoomIdForPlayer(playerId);
                if (playerRoomId != roomId)
                {
                    Debug.LogWarning($"[ServerGameCore] Player {playerId} room mismatch: expected {roomId}, actual {playerRoomId}");
                    return;
                }
            }
            else
            {
                roomId = GetRoomIdForPlayer(playerId);
                if (string.IsNullOrEmpty(roomId))
                {
                    Debug.LogWarning($"[ServerGameCore] Player {playerId} not in any room");
                    return;
                }
            }

            lock (_roomLock)
            {
                if (_roomsById.TryGetValue(roomId, out var room))
                {
                    if (!room.ValidateInputAction(playerId, mjaiEvent, expectedSeq))
                    {
                        Debug.LogWarning($"[ServerGameCore] {expectedSeq} Player {playerId} sent {mjaiEvent.Type} is not allowed");
                    }
                    else
                    {
                        room.UpdatePlayerAction(playerId, mjaiEvent, expectedSeq);

                    }

                    Debug.Log($"[ServerGameCore] Player {playerId} sent {mjaiEvent.Type} action in room {roomId} (seq: {expectedSeq})");
                }
                else
                {
                    Debug.LogWarning($"[ServerGameCore] Room {roomId} not found for player {playerId}");
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[ServerGameCore] Failed to process MjaiAction for player {playerId}: {ex.Message}");
        }
    }

    public MjaiBatchDto SyncMjai(string playerId, MjaiSyncReq req)
    {
        // TODO
        return new MjaiBatchDto { RoomId = req.RoomId, FromSeq = req.FromSeq, ToSeq = req.FromSeq, JsonEvents = new List<string>() };
    }

    public void OnSyncTimerReceived(string playerId, float timerLeft)
    {
    }

    public void OnHeartbeatReceived(string playerId, long timestamp)
    {
    }

    public void PlayerDisconnect(string playerId)
    {
        lock (_roomLock)
        {
            if (!_playerToRoom.TryGetValue(playerId, out var rid)) return;
            if (!_roomsById.TryGetValue(rid, out var room)) return;

            if (room.State == GameRoomState.WaitingForPlayers || room.State == GameRoomState.ReadyToStart)
            {
                room.RemovePlayer(playerId);
                _playerToRoom.Remove(playerId);

                if (!room.Players.Any())
                {
                    _roomsById.Remove(rid);
                }
            }
            else
            {
                // 对局中：保留
            }
        }
    }

    public string CreateRoom(string ownerPlayerId)
    {
        return CreateRoom(ownerPlayerId, null);
    }

    public string CreateRoom(string ownerPlayerId, MahjongSettings settings)
    {
        lock (_roomLock)
        {
            Debug.Log($"[ServerRoomCore] CreateRoom requested by player {ownerPlayerId}");

            var idInt = _nextRoomId++;
            var rid = idInt.ToString();
            Debug.Log($"[ServerRoomCore] Creating new room with ID {rid}");

            var room = new GameRoom(idInt.ToString(), ownerPlayerId, settings, storedInfo);
            room.SetState(GameRoomState.WaitingForPlayers);
            room.Completed += OnPlayerActionCollectionCompleted;
            _roomsById[rid] = room;

            Debug.Log($"[ServerRoomCore] Room {rid} created with settings: {room.Settings}, adding owner {ownerPlayerId}");

            if (room.AddPlayer(ownerPlayerId))
            {
                _playerToRoom[ownerPlayerId] = rid;
                Debug.Log($"[ServerRoomCore] Owner {ownerPlayerId} successfully added to room {rid}");
            }
            else
            {
                Debug.LogError($"[ServerRoomCore] Failed to add owner {ownerPlayerId} to newly created room {rid}");
            }

            Debug.Log($"[ServerRoomCore] Room {rid} creation completed. Total rooms: {_roomsById.Count}");
            return rid;
        }
    }

    /// <summary>
    /// 更新房间设置（仅房主可调用）
    /// </summary>
    /// <returns>成功返回true，失败返回false</returns>
    public bool UpdateRoomSettings(string playerId, string roomId, MahjongSettings newSettings)
    {
        lock (_roomLock)
        {
            if (!_roomsById.TryGetValue(roomId, out var room))
            {
                Debug.LogWarning($"[ServerRoomCore] UpdateRoomSettings failed: Room {roomId} not found");
                return false;
            }

            return room.UpdateSettings(playerId, newSettings);
        }
    }

    /// <summary>
    /// 获取房间设置
    /// </summary>
    public MahjongSettings GetRoomSettings(string roomId)
    {
        lock (_roomLock)
        {
            if (!_roomsById.TryGetValue(roomId, out var room))
            {
                return null;
            }
            return room.Settings?.Clone();
        }
    }

    /// <summary>
    /// 获取房主ID
    /// </summary>
    public string GetRoomOwnerId(string roomId)
    {
        lock (_roomLock)
        {
            if (!_roomsById.TryGetValue(roomId, out var room))
            {
                return null;
            }
            return room.OwnerId;
        }
    }

    public bool JoinRoom(string playerId, string roomId)
    {
        lock (_roomLock)
        {
            Debug.Log($"[ServerRoomCore] JoinRoom requested: playerId={playerId}, roomId={roomId}");

            // 检查玩家是否已经在目标房间中
            if (_playerToRoom.TryGetValue(playerId, out var cur) && cur == roomId)
            {
                Debug.Log($"[ServerRoomCore] Player {playerId} is already in room {roomId}, returning success");
                return true;
            }

            // 检查房间是否存在
            if (!_roomsById.TryGetValue(roomId, out var room))
            {
                Debug.LogError($"[ServerRoomCore] JoinRoom failed: Room {roomId} does not exist. Available rooms: [{string.Join(", ", _roomsById.Keys)}]");
                return false;
            }

            Debug.Log($"[ServerRoomCore] Room {roomId} found. Current state: State={room.State}, Players={room.Players.Count}/4");

            // 如果玩家已经在其他房间，需要先离开旧房间
            if (_playerToRoom.TryGetValue(playerId, out var oldRid))
            {
                Debug.Log($"[ServerRoomCore] Player {playerId} is currently in room {oldRid}, will leave first");

                if (_roomsById.TryGetValue(oldRid, out var oldRoom))
                {
                    bool removeSuccess = oldRoom.RemovePlayer(playerId);
                    Debug.Log($"[ServerRoomCore] Removed player {playerId} from old room {oldRid}: {removeSuccess}");

                    if (!oldRoom.Players.Any())
                    {
                        _roomsById.Remove(oldRid);
                        Debug.Log($"[ServerRoomCore] Old room {oldRid} was empty and has been removed");
                    }
                }
                else
                {
                    Debug.LogWarning($"[ServerRoomCore] Old room {oldRid} not found in _roomsById, but player was mapped to it");
                }
                _playerToRoom.Remove(playerId);
            }
            else
            {
                Debug.Log($"[ServerRoomCore] Player {playerId} was not in any room previously");
            }

            // 尝试将玩家添加到目标房间
            Debug.Log($"[ServerRoomCore] Attempting to add player {playerId} to room {roomId}");
            Debug.Log($"[ServerRoomCore] Room {roomId} details before adding: Players=[{string.Join(", ", room.Players)}], State={room.State}");

            bool addSuccess = room.AddPlayer(playerId);

            if (!addSuccess)
            {
                Debug.LogError($"[ServerRoomCore] JoinRoom failed: GameRoom.AddPlayer returned false for player {playerId} in room {roomId}");
                Debug.LogError($"[ServerRoomCore] Possible reasons: 1) Room is full (4/4), 2) Player ID is null/empty, 3) Player already in room, 4) No available seats");
                Debug.LogError($"[ServerRoomCore] Room {roomId} current status: Players={room.Players.Count}, State={room.State}");
                return false;
            }

            // 成功加入房间
            _playerToRoom[playerId] = roomId;
            Debug.Log($"[ServerRoomCore] Player {playerId} successfully joined room {roomId}");
            Debug.Log($"[ServerRoomCore] Room {roomId} now has {room.Players.Count} players: [{string.Join(", ", room.Players)}]");

            return true;
        }
    }

    public void LeaveRoom(string playerId)
    {
        LeaveRoomWithOwnerTransfer(playerId, out _);
    }

    /// <summary>
    /// 玩家离开房间，如果是房主则转移房主权限
    /// </summary>
    /// <param name="playerId">离开的玩家ID</param>
    /// <param name="newOwnerId">如果房主离开且有其他玩家，返回新房主ID；否则为null</param>
    /// <returns>房间ID，如果玩家不在任何房间则返回null</returns>
    public string LeaveRoomWithOwnerTransfer(string playerId, out string newOwnerId)
    {
        newOwnerId = null;
        string roomId = null;

        lock (_roomLock)
        {
            Debug.Log($"[ServerRoomCore] LeaveRoom requested by player {playerId}");

            if (!_playerToRoom.TryGetValue(playerId, out var rid))
            {
                Debug.LogWarning($"[ServerRoomCore] Player {playerId} is not in any room, cannot leave");
                return null;
            }

            roomId = rid;
            Debug.Log($"[ServerRoomCore] Player {playerId} is in room {rid}, removing from room");

            if (_roomsById.TryGetValue(rid, out var room))
            {
                bool wasOwner = room.OwnerId == playerId;

                bool removeSuccess = room.RemovePlayer(playerId);
                Debug.Log($"[ServerRoomCore] Removed player {playerId} from room {rid}: {removeSuccess}");
                Debug.Log($"[ServerRoomCore] Room {rid} now has {room.Players.Count} players: [{string.Join(", ", room.Players)}]");

                if (!room.Players.Any())
                {
                    _roomsById.Remove(rid);
                    Debug.Log($"[ServerRoomCore] Room {rid} is now empty and has been removed");
                }
                else if (wasOwner)
                {
                    // 房主离开，转移房主权限
                    newOwnerId = room.TransferOwnership();
                    Debug.Log($"[ServerRoomCore] Owner left room {rid}, new owner is {newOwnerId}");
                }
            }
            else
            {
                Debug.LogWarning($"[ServerRoomCore] Room {rid} not found in _roomsById, but player was mapped to it");
            }

            _playerToRoom.Remove(playerId);
            Debug.Log($"[ServerRoomCore] Player {playerId} has left room {rid}");
        }

        return roomId;
    }

    public string GetRoomIdForPlayer(string playerId)
    {
        lock (_roomLock)
        {
            return _playerToRoom.TryGetValue(playerId, out var rid) ? rid : null;
        }
    }

    public bool IsMemberOfRoom(string playerId, string roomId)
    {
        lock (_roomLock)
        {
            if (!_roomsById.TryGetValue(roomId, out var room)) return false;
            return room.Players.Contains(playerId);
        }
    }

    public List<string> GetRoomMembers(string roomId)
    {
        lock (_roomLock)
        {
            if (!_roomsById.TryGetValue(roomId, out var room)) return new List<string>();
            return room.Players.ToList();
        }
    }

    public int GetSeatInRoom(string playerId, string roomId)
    {
        lock (_roomLock)
        {
            if (!_roomsById.TryGetValue(roomId, out var room)) return -1;
            return room.GetSeat(playerId);
        }
    }

    public List<string> GetReadyPlayers(string roomId)
    {
        lock (_roomLock)
        {
            if (!_roomsById.TryGetValue(roomId, out var room)) return new List<string>();
            return room.GetReadyPlayers();
        }
    }

    public bool SetPlayerReady(string playerId, bool isReady)
    {
        RoomStartInfo startInfo = null;
        string roomId = null;
        bool readyApplied = false;
        Debug.Log($"Setting {playerId} ready");
        lock (_roomLock)
        {
            if (!_playerToRoom.TryGetValue(playerId, out var rid) || !_roomsById.TryGetValue(rid, out var room))
            {
                return false;
            }

            if (!room.SetPlayerReady(playerId, isReady))
            {
                return false;
            }

            roomId = rid;
            readyApplied = true;
            if (room.IsFull() && room.GetReadyPlayers().Count == 4 &&
                (room.State == GameRoomState.WaitingForPlayers || room.State == GameRoomState.Finished))
            {
                Debug.Log("Just Enough players");
                room.AssignInGameIds();
                room.KickOff();

                var mapping = new Dictionary<string, int>();
                foreach (var pid in room.Players)
                {
                    mapping[pid] = room.GetInGameId(pid);
                }

                startInfo = new RoomStartInfo
                {
                    RoomId = rid,
                    GameId = room.GameId,
                    PlayerInGameIds = mapping
                };
            }
        }

        if (!readyApplied || string.IsNullOrEmpty(roomId))
        {
            return false;
        }

        var facade = ServerNetworkFacade.Instance;
        facade.BroadcastRoomReady(roomId, playerId, isReady);
        Debug.Log($"Check startInfo {Newtonsoft.Json.JsonConvert.SerializeObject(startInfo)}");
        if (startInfo != null)
        {
            _agentCore.AgentSetInGameId(startInfo.PlayerInGameIds);
            facade.BroadcastGameStarted(startInfo);

        }

        return true;
    }

    public int GetCurSeq(string roomId)
    {
        lock (_roomLock)
        {
            if (_roomsById.TryGetValue(roomId, out var room))
            {
                return room.CurSeq;
            }
            return -1;
        }
    }
    #endregion
}
