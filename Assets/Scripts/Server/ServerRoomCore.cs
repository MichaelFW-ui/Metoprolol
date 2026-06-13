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
            ServerLog.Mjai($"AI响应 room={response.RoomId} seq={response.ResponseSeq} player={response.PlayerId} event={response.ResponseEvent.Type}");
        }
        catch (Exception ex)
        {
            ServerLog.Error("牌局", $"AI响应处理失败 player={response.PlayerId} {ServerLog.ExceptionSummary(ex)}");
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
        ServerLog.Mjai($"收齐响应 room={roomid} nextSeq={room.CurSeq + 1}");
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
                }

                ServerLog.Mjai(
                    $"下发AI room={roomId} player={playerId} from={room.CurSeq + 1} count={filtered[i].Count} types={ServerLog.EventTypes(filtered[i])}");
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
        ServerLog.Mjai(
            $"推进完成 room={roomId} curSeq={room.CurSeq} events={reactions.Count} types={ServerLog.EventTypes(reactions)}");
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
                    ServerLog.Warn("牌局", $"房间不匹配 player={playerId} expected={roomId} actual={playerRoomId}");
                    return;
                }
            }
            else
            {
                roomId = GetRoomIdForPlayer(playerId);
                if (string.IsNullOrEmpty(roomId))
                {
                    ServerLog.Warn("牌局", $"玩家不在房间 player={playerId}");
                    return;
                }
            }

            lock (_roomLock)
            {
                if (_roomsById.TryGetValue(roomId, out var room))
                {
                    if (!room.ValidateInputAction(playerId, mjaiEvent, expectedSeq))
                    {
                        ServerLog.Warn(
                            "牌局",
                            $"拒绝动作 room={roomId} seq={expectedSeq} curSeq={room.CurSeq} player={playerId} event={mjaiEvent.Type}");
                    }
                    else
                    {
                        room.UpdatePlayerAction(playerId, mjaiEvent, expectedSeq);
                        ServerLog.Mjai(
                            $"收到动作 room={roomId} seq={expectedSeq} player={playerId} event={mjaiEvent.Type}");
                    }
                }
                else
                {
                    ServerLog.Warn("牌局", $"房间不存在 room={roomId} player={playerId}");
                }
            }
        }
        catch (Exception ex)
        {
            ServerLog.Error("牌局", $"动作处理失败 player={playerId} room={roomId} {ServerLog.ExceptionSummary(ex)}");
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
            var idInt = _nextRoomId++;
            var rid = idInt.ToString();

            var room = new GameRoom(idInt.ToString(), ownerPlayerId, settings, storedInfo);
            room.SetState(GameRoomState.WaitingForPlayers);
            room.Completed += OnPlayerActionCollectionCompleted;
            _roomsById[rid] = room;

            if (room.AddPlayer(ownerPlayerId))
            {
                _playerToRoom[ownerPlayerId] = rid;
                ServerLog.Room($"创建 room={rid} owner={ownerPlayerId} settings={room.Settings}");
            }
            else
            {
                ServerLog.Error("房间", $"创建失败：房主入座失败 room={rid} owner={ownerPlayerId}");
            }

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
                ServerLog.Warn("房间", $"设置更新失败：房间不存在 room={roomId} player={playerId}");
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
            // 检查玩家是否已经在目标房间中
            if (_playerToRoom.TryGetValue(playerId, out var cur) && cur == roomId)
            {
                ServerLog.Room($"重复加入 room={roomId} player={playerId}");
                return true;
            }

            // 检查房间是否存在
            if (!_roomsById.TryGetValue(roomId, out var room))
            {
                ServerLog.Error("房间", $"加入失败：房间不存在 room={roomId} player={playerId} available={ServerLog.Players(_roomsById.Keys)}");
                return false;
            }

            // 如果玩家已经在其他房间，需要先离开旧房间
            if (_playerToRoom.TryGetValue(playerId, out var oldRid))
            {
                if (_roomsById.TryGetValue(oldRid, out var oldRoom))
                {
                    bool removeSuccess = oldRoom.RemovePlayer(playerId);
                    ServerLog.Room($"换房 oldRoom={oldRid} newRoom={roomId} player={playerId} removed={removeSuccess}");

                    if (!oldRoom.Players.Any())
                    {
                        _roomsById.Remove(oldRid);
                        ServerLog.Room($"移除空房 room={oldRid}");
                    }
                }
                else
                {
                    ServerLog.Warn("房间", $"玩家房间索引残留 oldRoom={oldRid} player={playerId}");
                }
                _playerToRoom.Remove(playerId);
            }

            bool addSuccess = room.AddPlayer(playerId);

            if (!addSuccess)
            {
                ServerLog.Error(
                    "房间",
                    $"加入失败 room={roomId} player={playerId} state={room.State} count={room.Players.Count}/4 members={ServerLog.Players(room.Players)}");
                return false;
            }

            // 成功加入房间
            _playerToRoom[playerId] = roomId;
            ServerLog.Room(
                $"加入 room={roomId} player={playerId} seat={room.GetSeat(playerId)} count={room.Players.Count}/4 members={ServerLog.Players(room.Players)}");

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
            if (!_playerToRoom.TryGetValue(playerId, out var rid))
            {
                ServerLog.Warn("房间", $"离开失败：玩家不在房间 player={playerId}");
                return null;
            }

            roomId = rid;

            if (_roomsById.TryGetValue(rid, out var room))
            {
                bool wasOwner = room.OwnerId == playerId;

                bool removeSuccess = room.RemovePlayer(playerId);
                ServerLog.Room(
                    $"离开 room={rid} player={playerId} removed={removeSuccess} count={room.Players.Count}/4 members={ServerLog.Players(room.Players)}");

                if (!room.Players.Any())
                {
                    _roomsById.Remove(rid);
                    ServerLog.Room($"移除空房 room={rid}");
                }
                else if (wasOwner)
                {
                    // 房主离开，转移房主权限
                    newOwnerId = room.TransferOwnership();
                }
            }
            else
            {
                ServerLog.Warn("房间", $"玩家房间索引残留 room={rid} player={playerId}");
            }

            _playerToRoom.Remove(playerId);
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
            ServerLog.Room($"准备 room={rid} player={playerId} ready={isReady} readyCount={room.GetReadyPlayers().Count}/4");
            if (room.IsFull() && room.GetReadyPlayers().Count == 4 &&
                (room.State == GameRoomState.WaitingForPlayers || room.State == GameRoomState.Finished))
            {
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
        if (startInfo != null)
        {
            _agentCore.AgentSetInGameId(startInfo.PlayerInGameIds);
            facade.BroadcastGameStarted(startInfo);
            foreach (var agentPlayerId in startInfo.PlayerInGameIds.Keys)
            {
                if (ServerAgentCore.IsAgentPlayer(agentPlayerId))
                {
                    _agentCore.SendNoneEvent(agentPlayerId, startInfo.RoomId, 0);
                }
            }
            ServerLog.Room(
                $"开局 room={startInfo.RoomId} game={startInfo.GameId} mapping={ServerLog.Seats(startInfo.PlayerInGameIds)}");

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
