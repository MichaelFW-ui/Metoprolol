using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Networking.Protocol;
using System.Security.Cryptography;
using UnityEngine;
using System.Net.Security;
public enum GameRoomState
{
    WaitingForPlayers,  // 等待玩家加入
    ReadyToStart,       // 房间已满，准备开始
    InProgress,         // 游戏进行中
    Finished            // 游戏结束
}

public enum InGameState
{
    Collecting,
    Processing
}
public struct CollectionsCompletedArgs
{
    public string RoomId { get; }
    public CollectionsCompletedArgs(string roomId)
    {
        RoomId = roomId;
    }
}
public class GameRoom
{
    private Game game;
    private readonly ServerStoredInfo storedInfo;

    private InGameState __ss = InGameState.Collecting;
    public Game CurrentGame => game;
    public string RoomId { get; private set; }  // 房间唯一标识符
    public string GameId { get; set; }       // 游戏实例ID (预留UUID支持)
    public string OwnerId { get; private set; }  // 房主玩家ID
    public MahjongSettings Settings { get; private set; }  // 房间规则设置
    public HashSet<string> Players { get; private set; }
    public HashSet<string> ReadyPlayers { get; private set; }
    public GameRoomState State { get; private set; }

    private const int MaxSeats = 4;
    private readonly bool[] seatOccupied = new bool[MaxSeats];
    private readonly Dictionary<string, int> playerSeats = new();

    private bool[] canActs;

    private bool kickoffPending;


// CurSeq表示收到的上一个事件。该发送CurSeq+1的事件了
    public int CurSeq { get; private set; }

    public event Action<CollectionsCompletedArgs> Completed;

    public bool lock_moveon = false;



    public GameRoom(string roomId, string ownerId, MahjongSettings settings, ServerStoredInfo storedInfo)
    {
        RoomId = roomId;
        OwnerId = ownerId;
        Settings = settings?.Clone() ?? MahjongSettings.CreateDefault();
        this.storedInfo = storedInfo;
        GameId = string.Empty; // 初始为空，游戏开始时分配
        Players = new HashSet<string>();
        ReadyPlayers = new HashSet<string>();
        State = GameRoomState.WaitingForPlayers;
        CurSeq = -1;
        kickoffPending = false;
    }

    public void SetState(GameRoomState state)
    {
        State = state;
    }

    /// <summary>
    /// 更新房间设置（仅房主可调用，且仅在等待玩家状态下）
    /// </summary>
    public bool UpdateSettings(string requesterId, MahjongSettings newSettings)
    {
        if (requesterId != OwnerId)
        {
            Debug.LogWarning($"[GameRoom:{RoomId}] Player {requesterId} is not the owner ({OwnerId}), cannot update settings");
            return false;
        }

        if (State != GameRoomState.WaitingForPlayers && State != GameRoomState.Finished)
        {
            Debug.LogWarning($"[GameRoom:{RoomId}] Cannot update settings in state {State}");
            return false;
        }

        Settings = newSettings?.Clone() ?? MahjongSettings.CreateDefault();
        Debug.Log($"[GameRoom:{RoomId}] Settings updated by owner {OwnerId}: {Settings}");
        return true;
    }

    /// <summary>
    /// 转移房主（当原房主离开时调用）
    /// </summary>
    /// <remarks>
    /// 新房主从 HashSet 中随机选取（First() 在 HashSet 上无序）。
    /// 这是设计意图：房主离开后，谁成为新房主本身没有业务意义，随机即可。
    /// </remarks>
    public string TransferOwnership()
    {
        if (Players.Count == 0)
        {
            OwnerId = null;
            return null;
        }

        // 随机选择一个玩家作为新房主（HashSet.First() 无序，符合预期）
        var newOwner = Players.First();
        OwnerId = newOwner;
        Debug.Log($"[GameRoom:{RoomId}] Ownership transferred to {newOwner}");
        return newOwner;
    }

    public bool IsFull() => Players.Count == 4;

    public bool AddPlayer(string playerId)
    {
        Debug.Log($"[GameRoom:{RoomId}] AddPlayer called with playerId={playerId}");

        // 检查玩家ID是否有效
        if (string.IsNullOrEmpty(playerId))
        {
            Debug.LogError($"[GameRoom:{RoomId}] AddPlayer failed: playerId is null or empty");
            return false;
        }

        // 检查玩家是否已经在房间中
        if (Players.Contains(playerId))
        {
            Debug.Log($"[GameRoom:{RoomId}] Player {playerId} is already in room, returning success");
            return true;
        }

        // 检查房间是否已满
        if (IsFull())
        {
            Debug.LogError($"[GameRoom:{RoomId}] AddPlayer failed: Room is full ({Players.Count}/4 players). Current players: [{string.Join(", ", Players)}]");
            return false;
        }

        Debug.Log($"[GameRoom:{RoomId}] Room not full ({Players.Count}/4), looking for available seat");

        // 寻找可用座位
        int selectedSeat = -1;
        var availableSeats = new List<int>();
        for (int seat = 0; seat < MaxSeats; seat++)
        {
            if (!seatOccupied[seat])
            {
                selectedSeat = seat;
                availableSeats.Add(seat);
                break;
            }
        }

        Debug.Log($"[GameRoom:{RoomId}] Available seats: [{string.Join(", ", availableSeats)}]");

        if (selectedSeat < 0)
        {
            Debug.LogError($"[GameRoom:{RoomId}] AddPlayer failed: No available seats found (this should not happen if IsFull() check passed)");
            return false;
        }

        // 分配座位给玩家
        seatOccupied[selectedSeat] = true;
        playerSeats[playerId] = selectedSeat;
        Players.Add(playerId);

        Debug.Log($"[GameRoom:{RoomId}] Player {playerId} added successfully. Assigned seat {selectedSeat}");
        Debug.Log($"[GameRoom:{RoomId}] Room now has {Players.Count} players: [{string.Join(", ", Players)}]");
        Debug.Log($"[GameRoom:{RoomId}] Seat occupancy: [{string.Join(", ", seatOccupied.Select((occupied, index) => $"Seat{index}:{(occupied ? "occupied" : "available")}"))}]");

        return true;
    }

    public bool SetPlayerReady(string playerId, bool isReady)
    {
        if (!Players.Contains(playerId)) return false;

        if (isReady)
            ReadyPlayers.Add(playerId);
        else
            ReadyPlayers.Remove(playerId);

        return true;
    }

    public List<string> GetReadyPlayers() => new List<string>(ReadyPlayers);

    public bool RemovePlayer(string playerId)
    {
        Debug.Log($"[GameRoom:{RoomId}] RemovePlayer called with playerId={playerId}");

        if (!Players.Contains(playerId))
        {
            Debug.LogWarning($"[GameRoom:{RoomId}] Player {playerId} is not in room, cannot remove");
            return false;
        }

        var currentSeat = playerSeats.TryGetValue(playerId, out var seat2) ? seat2 : -1;
        Debug.Log($"[GameRoom:{RoomId}] Removing player {playerId} from seat {currentSeat}");

        Players.Remove(playerId);
        ReadyPlayers.Remove(playerId);

        if (playerSeats.TryGetValue(playerId, out var seat))
        {
            seatOccupied[seat] = false;
            playerSeats.Remove(playerId);
            Debug.Log($"[GameRoom:{RoomId}] Freed seat {seat} for player {playerId}");
        }

        if (playerIdToInGameId.TryGetValue(playerId, out var inGameId))
        {
            playerIdToInGameId.Remove(playerId);
            inGameIdToPlayerId.Remove(inGameId);
            Debug.Log($"[GameRoom:{RoomId}] Removed in-game ID {inGameId} for player {playerId}");
        }

        Debug.Log($"[GameRoom:{RoomId}] Player {playerId} removed successfully. Room now has {Players.Count} players: [{string.Join(", ", Players)}]");
        Debug.Log($"[GameRoom:{RoomId}] Seat occupancy after removal: [{string.Join(", ", seatOccupied.Select((occupied, index) => $"Seat{index}:{(occupied ? "occupied" : "available")}"))}]");

        return true;
    }

    public void AssignInGameIds()
    {
        GameId = Guid.NewGuid().ToString();
        playerIdToInGameId.Clear();
        inGameIdToPlayerId.Clear();

        int inGameId = 0; // 玩家在游戏中的编号(0-3)
        var random = new System.Random();
        var shuffledPlayers = ReadyPlayers.ToList().OrderBy(x => random.Next()).ToList();

        foreach (var playerId in shuffledPlayers)
        {
            if (inGameId >= 4) break;

            playerIdToInGameId[playerId] = inGameId;
            inGameIdToPlayerId[inGameId] = playerId;
            inGameId++;
        }
    }

    private const int DefaultGameLength = 8;

    private static (ulong nonce, ulong key) GenerateSeed()
    {
        var buffer = new byte[16];
        RandomNumberGenerator.Fill(buffer);
        var nonce = BitConverter.ToUInt64(buffer, 0);
        var key = BitConverter.ToUInt64(buffer, 8);
        return (nonce, key);
    }

    /// <summary>
    /// 当所有玩家准备就绪时调用，要求四名玩家先发送 NoneEvent(Seq=0) 以完成资源加载，再进入正式对局循环。
    /// </summary>
    public void KickOff()
    {
        var seed = GenerateSeed();
        // 使用房间设置中的起始点数
        var initialScores = new int[] { Settings.StartingPoint, Settings.StartingPoint, Settings.StartingPoint, Settings.StartingPoint };

        game = new Game
        {
            Length = DefaultGameLength,
            Seed = seed,
            Kyoku = 0,
            Honba = 0,
            Kyotaku = 0,
            Scores = initialScores,
            KyokuStarted = false,
            Ended = false,
            InRenchan = false,
            Settings = Settings.Clone()  // 传递设置副本给Game实例
        };

        canActs = new bool[4] { true, true, true, true };
        currentReactions.Clear();
        CurSeq = -1;
        kickoffPending = true;
        SetState(GameRoomState.ReadyToStart);
        __ss = InGameState.Collecting;
    }

    // ID转换方法
    public int GetInGameId(string playerId) => playerIdToInGameId.TryGetValue(playerId, out var gid) ? gid : -1;
    public string GetPlayerId(int inGameId) => inGameIdToPlayerId.TryGetValue(inGameId, out var pid) ? pid : null;
    public int GetSeat(string playerId) => playerSeats.TryGetValue(playerId, out var seat) ? seat : -1;

    private Dictionary<string, int> playerIdToInGameId = new();
    private Dictionary<int, string> inGameIdToPlayerId = new();

    private Dictionary<string, MjaiEvent> currentReactions = new();

    public void UpdatePlayerAction(string playerId, MjaiEvent ev, long expectedSeq)
    {
        if (expectedSeq != CurSeq + 1)
        {
            return;
        }

        if (canActs == null || canActs.Length < 4)
        {
            return;
        }

        // 检查该玩家是否有权限行动（只有上一次Poll返回canActs为true的玩家才能行动）
        int playerIndex = GetInGameId(playerId);
        if (playerIndex >= 0 && playerIndex < 4 && !canActs[playerIndex])
        {
            Debug.Log($"{playerId} Sent {ev} but invalid");
            return;
        }

        if (!currentReactions.ContainsKey(playerId))
        {
            currentReactions[playerId] = ev;
        }
    }
public void SetCollecting()
    {
        __ss = InGameState.Collecting;
    }
    public void CheckMoveOn()
    {
        if (lock_moveon)
            return;
        if (__ss != InGameState.Collecting)
            return;
        // Debug.Log("Check");
        // 检查是否所有有权限行动的玩家都已经响应
        bool allActed = true;
        for (int i = 0; i < 4; i++)
        {
            bool shouldAwait = canActs != null && i < canActs.Length && canActs[i];
            if (shouldAwait)
            {
                var pid = GetPlayerId(i);
                if (string.IsNullOrEmpty(pid) || !currentReactions.ContainsKey(pid))
                {
                    allActed = false;
                    break;
                }
            }
        }

        if (allActed && currentReactions.Count > 0)
        {
            __ss = InGameState.Processing;
            Completed?.Invoke(new CollectionsCompletedArgs(RoomId));
            currentReactions.Clear();
        }
    }
    public List<MjaiEvent> Poll()
    {
        // 只收集有行动权限且已响应的玩家
        var actingReactions = new List<MjaiEvent>();
        for (int i = 0; i < 4; i++)
        {
            if (canActs == null || i >= canActs.Length || canActs[i])
            {
                string pid = GetPlayerId(i);
                if (!string.IsNullOrEmpty(pid) && currentReactions.TryGetValue(pid, out var reaction))
                {
                    actingReactions.Add(reaction);
                }
            }
        }

        var newactions = game.Poll(actingReactions.ToArray(), out canActs);
        game.Commit(actingReactions.ToArray());

        currentReactions.Clear();
        if (kickoffPending)
        {
            kickoffPending = false;
            SetState(GameRoomState.InProgress);
        }
        if (game.Ended)
        {
            FinishGame();
        }
        return newactions;
    }

    public List<List<MjaiEvent>> EventsFilter(List<MjaiEvent> mjais)
    {
        var result = new List<List<MjaiEvent>> { new(), new(), new(), new() };
        if (mjais == null || mjais.Count == 0)
        {
            return result;
        }

        foreach (var mjai in mjais)
        {
            var json = JsonConvert.SerializeObject(mjai);
            for (int seat = 0; seat < 4; seat++)
            {
                var filtered = FilterEventForSeat(json, seat);
                if (filtered != null)
                {
                    result[seat].Add(filtered);
                }
            }
        }

        return result;
    }

    public void UpdateCurSeq(int length) {
        CurSeq += length;
    }



    private void FinishGame()
    {
        State = GameRoomState.Finished;
        if (game == null) return;

        var result = game.EndGame();
        if (result == null) return;

        var playerIds = new string[4];
        for (int i = 0; i < playerIds.Length; i++)
        {
            playerIds[i] = inGameIdToPlayerId.TryGetValue(i, out var pid) ? pid : string.Empty;
        }
        result.PlayerIds = playerIds;

        var snapshot = new StoredGameResult
        {
            RoomId = RoomId,
            GameId = GameId,
            FinishedAtUtc = DateTime.UtcNow,
            PlayerIdToInGameId = new Dictionary<string, int>(playerIdToInGameId),
            InGameIdToPlayerId = new Dictionary<int, string>(inGameIdToPlayerId),
            Result = result,
            SettingsJson = Settings?.ToJson()  // 保存游戏规则设置
        };

        storedInfo?.SaveGameResult(snapshot);
    }

    public bool ValidateInputAction(string playerId, MjaiEvent ev, long expectedSeq) {
        if (expectedSeq != CurSeq + 1)
        {
            Debug.Log("CurSeq +1 is not expectedSeq");
            return false;
        }

        if (kickoffPending)
        {
            return ev != null && ev.Type == MjaiEvent.EventTypes.None;
        }

        if (game?._boardState == null)
        {
            return false;
        }

        return game._boardState.playerStates[GetInGameId(playerId)].ValidateReaction(ev);

    }

    private MjaiEvent FilterEventForSeat(string json, int seat)
    {
        if (string.IsNullOrEmpty(json))
        {
            return null;
        }

        var obj = JObject.Parse(json);
        var type = obj["type"]?.ToString();

        switch (type)
        {
            case MjaiEvent.EventTypes.StartKyoku:
                FilterStartKyokuForSeat(obj, seat);
                break;
            case MjaiEvent.EventTypes.Tsumo:
                FilterTsumoForSeat(obj, seat);
                break;
        }

        return MjaiEvent.Parse(obj.ToString(Formatting.None));
    }

    private void FilterStartKyokuForSeat(JObject obj, int seat)
    {
        if (obj["tehais"] is not JArray tehais)
        {
            return;
        }

        for (int index = 0; index < tehais.Count; index++)
        {
            if (index == seat)
            {
                continue;
            }

            tehais[index] = new JArray();
        }
    }

    private void FilterTsumoForSeat(JObject obj, int seat)
    {
        var actorToken = obj["actor"];
        if (actorToken == null)
        {
            return;
        }

        int actor = actorToken.Type switch
        {
            JTokenType.Integer => actorToken.Value<int>(),
            JTokenType.String when int.TryParse(actorToken.Value<string>(), out var parsed) => parsed,
            _ => -1
        };

        if (actor != seat)
        {
            obj["pai"] = JValue.CreateNull();
        }
    }
}
