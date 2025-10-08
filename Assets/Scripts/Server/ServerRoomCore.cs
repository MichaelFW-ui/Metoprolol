using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System;
using Networking.Protocol;

public sealed class ServerRoomCore : IServerRoomCore
{
    private readonly ServerStoredInfo storedInfo;

    public ServerRoomCore(ServerStoredInfo storedInfo)
    {
        this.storedInfo = storedInfo;
    }

    private readonly object _roomLock = new();
    private readonly Dictionary<string, GameRoom> _roomsById = new();
    private readonly Dictionary<string, string> _playerToRoom = new();
    private int _nextRoomId = 1;

    public void OnCollectionCompleted(CollectionsCompletedArgs args)
    {
        var roomid = args.RoomId;
        var room = _roomsById[roomid];
        var reactions = room.Poll();
        DistributeGameReactions(roomid, reactions);
    }

    public void DistributeGameReactions(string roomId, List<MjaiEvent> reactions)
    {
        var room = _roomsById[roomId];
        var filtered = room.EventsFilter(reactions);
        for (int i = 0; i < 4; ++i)
        {
            var playerId = room.GetPlayerId(i);
            ServerNetworkFacade.Instance.SendMjaiBatch(playerId, filtered[i], roomId, room.CurSeq+1); 
        }
        room.UpdateCurSeq(reactions.Count);
    }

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

    public void HandlePlayerDisconnect(string playerId)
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
        lock (_roomLock)
        {
            var idInt = _nextRoomId++;
            var rid = idInt.ToString();
            var room = new GameRoom(idInt.ToString());
            room.SetState(GameRoomState.WaitingForPlayers);
            room.Completed += OnCollectionCompleted;
            _roomsById[rid] = room;

            if (room.AddPlayer(ownerPlayerId))
            {
                _playerToRoom[ownerPlayerId] = rid;
            }
            return rid;
        }
    }

    public bool JoinRoom(string playerId, string roomId)
    {
        lock (_roomLock)
        {
            if (_playerToRoom.TryGetValue(playerId, out var cur) && cur == roomId)
                return true;

            if (!_roomsById.TryGetValue(roomId, out var room)) return false;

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

    public RoomStartInfo SetPlayerReady(string playerId, bool isReady)
    {
        lock (_roomLock)
        {
            if (_playerToRoom.TryGetValue(playerId, out var rid) && _roomsById.TryGetValue(rid, out var room))
            {
                if (!room.SetPlayerReady(playerId, isReady))
                    return null;

                if (room.IsFull() && room.GetReadyPlayers().Count == 4)
                {
                    room.AssignInGameIds();
                    room.SetState(GameRoomState.InProgress);

                    var mapping = new Dictionary<string, int>();
                    foreach (var pid in room.Players)
                    {
                        mapping[pid] = room.GetInGameId(pid);
                    }

                    return new RoomStartInfo
                    {
                        RoomId = rid,
                        GameId = room.GameId,
                        PlayerInGameIds = mapping
                    };
                }
            }
        }
        return null;
    }

    public bool ValidateAndApplyAction(string playerId, string actionJson, out List<string> generatedEvents)
    {
        generatedEvents = new List<string> { actionJson };
        return true; // TODO: 替换为真实规则校验
    }
}
