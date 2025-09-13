using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System;
using Networking.Protocol;

public class ServerGameCore : MonoBehaviour
{
    private readonly ServerStoredInfo storedInfo = new();

    private readonly Dictionary<string, bool> _li = new();
    private readonly Dictionary<string, bool> _hu = new();
    private readonly Dictionary<string, bool> _ming = new();
    private readonly Dictionary<string, bool> _qie = new();

    // ========== 应用层：房间管理 ==========
    private readonly object _roomLock = new();
    private readonly Dictionary<string, GameRoom> _roomsById = new();
    private readonly Dictionary<string, string> _playerToRoom = new();
    private int _nextRoomId = 1;

    public bool TryRegister(string playerId, string passwordMd5)
    {
        return storedInfo.TryRegister(playerId, passwordMd5, playerId);
    }

    public bool TryLogin(string playerId, string passwordMd5)
    {
        return storedInfo.TryLogin(playerId, passwordMd5, out _);
    }

    public void SetLi(string playerId, bool on) => _li[playerId] = on;
    public bool GetLi(string playerId) => _li.TryGetValue(playerId, out var v) && v;
    public void SetHu(string playerId, bool on) => _hu[playerId] = on;
    public bool GetHu(string playerId) => _hu.TryGetValue(playerId, out var v) && v;
    public void SetMing(string playerId, bool on) => _ming[playerId] = on;
    public bool GetMing(string playerId) => _ming.TryGetValue(playerId, out var v) && v;
    public void SetQie(string playerId, bool on) => _qie[playerId] = on;
    public bool GetQie(string playerId) => _qie.TryGetValue(playerId, out var v) && v;

    public void OnCollectionCompleted(CollectionsCompletedArgs args)
    {
        var roomid = args.RoomId;
        var room = _roomsById[roomid];
        var reactions = room.Poll();
        DistributeGameReactions(roomid, reactions);
    }

    public void DistributeGameReactions(string roomId, List<MjaiEvent> reactions)
    {
        // TODO

    }
    public void OnMjaiAction(string playerId, MjaiEvent mjaiEvent, long expectedSeq, string roomId)
    {
        try
        {
            // 验证房间ID（如果提供）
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
                // 如果没有提供房间ID，获取玩家所在的房间
                roomId = GetRoomIdForPlayer(playerId);
                if (string.IsNullOrEmpty(roomId))
                {
                    Debug.LogWarning($"[ServerGameCore] Player {playerId} not in any room");
                    return;
                }
            }

            // 获取房间实例
            lock (_roomLock)
            {
                if (_roomsById.TryGetValue(roomId, out var room))
                {
                    // 将Mjai事件转发到房间处理
                    room.UpdatePlayerAction(playerId, mjaiEvent, expectedSeq);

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

    public void HandlePlayerDisconnect(string playerId)
    {
        // 等待阶段掉线：移出房间；进行中：保留以便重连继续。
        lock (_roomLock)
        {
            if (!_playerToRoom.TryGetValue(playerId, out var rid)) return;
            if (!_roomsById.TryGetValue(rid, out var room)) return;

            if (room.State == GameRoomState.WaitingForPlayers || room.State == GameRoomState.ReadyToStart)
            {
                // 等待阶段：直接移除
                room.RemovePlayer(playerId);
                _playerToRoom.Remove(playerId);

                // 房间空了可以考虑清理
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

    // 创建房间并让创建者加入
    public string CreateRoom(string ownerPlayerId)
    {
        lock (_roomLock)
        {
            var idInt = _nextRoomId++;
            var rid = idInt.ToString();
            var room = new GameRoom(idInt.ToString());
            room.SetState(GameRoomState.WaitingForPlayers);
            room.Completed += OnCollectionCompleted;
            _roomsById[rid] = room;

            // 让创建者加入
            if (room.AddPlayer(ownerPlayerId))
            {
                _playerToRoom[ownerPlayerId] = rid;
            }
            return rid;
        }
    }

    // 玩家加入指定房间
    public bool JoinRoom(string playerId, string roomId)
    {
        lock (_roomLock)
        {
            if (_playerToRoom.TryGetValue(playerId, out var cur) && cur == roomId)
                return true;

            if (!_roomsById.TryGetValue(roomId, out var room)) return false;

            // 如果在其它房间，先离开
            if (_playerToRoom.TryGetValue(playerId, out var oldRid) && _roomsById.TryGetValue(oldRid, out var oldRoom))
            {
                oldRoom.RemovePlayer(playerId);
                _playerToRoom.Remove(playerId);
                if (!oldRoom.Players.Any()) _roomsById.Remove(oldRid);
            }

            if (!room.AddPlayer(playerId)) return false;
            _playerToRoom[playerId] = roomId;
            return true;
        }
    }

    public void LeaveRoom(string playerId)
    {
        lock (_roomLock)
        {
            if (!_playerToRoom.TryGetValue(playerId, out var rid)) return;
            if (_roomsById.TryGetValue(rid, out var room))
            {
                room.RemovePlayer(playerId);
                if (!room.Players.Any()) _roomsById.Remove(rid);
            }
            _playerToRoom.Remove(playerId);
        }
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
            return room.GetInGameId(playerId);
        }
    }

    public void SetPlayerReady(string playerId, bool isReady)
    {
        lock (_roomLock)
        {
            if (_playerToRoom.TryGetValue(playerId, out var rid) && _roomsById.TryGetValue(rid, out var room))
            {
                room.SetPlayerReady(playerId, isReady);
                if (room.IsFull() && room.GetReadyPlayers().Count == 4)
                {
                    room.AssignInGameIds();
                    room.SetState(GameRoomState.InProgress);
                }
            }
        }
    }

    // ========== 对局规则与动作应用 ==========
    // 最小实现：总是通过，并把动作原样作为事件返回。
    public bool ValidateAndApplyAction(string playerId, string actionJson, out List<string> generatedEvents)
    {
        generatedEvents = new List<string> { actionJson };
        return true; // TODO: 替换为真实规则校验
    }
}
