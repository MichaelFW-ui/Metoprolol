using System.Collections.Generic;
using System.Linq;
using Networking.Protocol;

public sealed class MockServerGameCore : IServerGameCore
{
    public IServerAuthCore Auth { get; }
    public IServerRoomCore Room { get; }

    public MockServerGameCore()
    {
        Auth = new MockServerAuthCore();
        Room = new MockServerRoomCore();
    }
}

public sealed class MockServerAuthCore : IServerAuthCore
{
    private readonly HashSet<string> registered = new();
    private readonly Dictionary<(string playerId, ToggleType type), bool> toggles = new();

    public bool TryRegister(string playerId, string passwordMd5)
    {
        if (string.IsNullOrEmpty(playerId)) return false;
        return registered.Add(playerId);
    }

    public bool TryLogin(string playerId, string passwordMd5)
    {
        return registered.Contains(playerId);
    }

    public void SetToggle(string playerId, ToggleType type, bool on)
    {
        toggles[(playerId ?? string.Empty, type)] = on;
    }

    public bool GetToggle(string playerId, ToggleType type)
    {
        return toggles.TryGetValue((playerId ?? string.Empty, type), out var on) && on;
    }
}

public sealed class MockServerRoomCore : IServerRoomCore
{
    private sealed class RoomData
    {
        public string RoomId;
        public Dictionary<string, int> Seats = new();
        public HashSet<string> Ready = new();
    }

    private readonly Dictionary<string, RoomData> rooms = new();
    private readonly Dictionary<string, string> playerToRoom = new();
    private int nextRoomId = 1;

    public void OnCollectionCompleted(CollectionsCompletedArgs args) { }

    public void DistributeGameReactions(string roomId, List<MjaiEvent> reactions) { }

    public void OnMjaiAction(string playerId, MjaiEvent mjaiEvent, long expectedSeq, string roomId) { }

    public MjaiBatchDto SyncMjai(string playerId, MjaiSyncReq req)
    {
        return new MjaiBatchDto
        {
            RoomId = req?.RoomId ?? string.Empty,
            FromSeq = req?.FromSeq ?? 0,
            ToSeq = req?.FromSeq ?? -1,
            JsonEvents = new List<string>()
        };
    }

    public void OnSyncTimerReceived(string playerId, float timerLeft) { }

    public void OnHeartbeatReceived(string playerId, long timestamp) { }

    public void HandlePlayerDisconnect(string playerId)
    {
        LeaveRoom(playerId);
    }

    public string CreateRoom(string ownerPlayerId)
    {
        var id = $"room-{nextRoomId++}";
        var room = new RoomData { RoomId = id };
        rooms[id] = room;
        if (!string.IsNullOrEmpty(ownerPlayerId))
        {
            JoinRoom(ownerPlayerId, id);
        }
        return id;
    }

    public bool JoinRoom(string playerId, string roomId)
    {
        if (string.IsNullOrEmpty(playerId) || string.IsNullOrEmpty(roomId)) return false;
        if (!rooms.TryGetValue(roomId, out var room)) return false;
        if (room.Seats.ContainsKey(playerId)) return true;
        if (room.Seats.Count >= 4) return false;

        int seat = Enumerable.Range(0, 4).First(idx => !room.Seats.Values.Contains(idx));
        room.Seats[playerId] = seat;
        playerToRoom[playerId] = roomId;
        return true;
    }

    public void LeaveRoom(string playerId)
    {
        if (!playerToRoom.TryGetValue(playerId, out var rid)) return;
        if (rooms.TryGetValue(rid, out var room))
        {
            room.Seats.Remove(playerId);
            room.Ready.Remove(playerId);
            if (room.Seats.Count == 0)
            {
                rooms.Remove(rid);
            }
        }
        playerToRoom.Remove(playerId);
    }

    public string GetRoomIdForPlayer(string playerId)
    {
        return playerToRoom.TryGetValue(playerId, out var rid) ? rid : null;
    }

    public bool IsMemberOfRoom(string playerId, string roomId)
    {
        return playerToRoom.TryGetValue(playerId, out var rid) && rid == roomId;
    }

    public List<string> GetRoomMembers(string roomId)
    {
        if (rooms.TryGetValue(roomId, out var room))
            return room.Seats.Keys.ToList();
        return new List<string>();
    }

    public int GetSeatInRoom(string playerId, string roomId)
    {
        if (rooms.TryGetValue(roomId, out var room) && room.Seats.TryGetValue(playerId, out var seat))
            return seat;
        return -1;
    }

    public List<string> GetReadyPlayers(string roomId)
    {
        if (rooms.TryGetValue(roomId, out var room))
            return room.Ready.ToList();
        return new List<string>();
    }

    public RoomStartInfo SetPlayerReady(string playerId, bool isReady)
    {
        if (!playerToRoom.TryGetValue(playerId, out var roomId)) return null;
        if (!rooms.TryGetValue(roomId, out var room)) return null;

        if (isReady) room.Ready.Add(playerId); else room.Ready.Remove(playerId);

        if (room.Ready.Count == room.Seats.Count && room.Seats.Count > 0)
        {
            return new RoomStartInfo
            {
                RoomId = roomId,
                GameId = $"game-{roomId}",
                PlayerInGameIds = room.Seats.ToDictionary(kv => kv.Key, kv => kv.Value)
            };
        }

        return null;
    }

    public bool ValidateAndApplyAction(string playerId, string actionJson, out List<string> generatedEvents)
    {
        generatedEvents = new List<string>();
        return true;
    }
}
