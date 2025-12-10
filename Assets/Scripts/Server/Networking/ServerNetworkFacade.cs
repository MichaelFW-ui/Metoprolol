using System.Collections.Concurrent;
using System.Collections.Generic;
using UnityEngine;
using Networking.Protocol;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.ComponentModel;
using System;
using System.Linq;
public class ServerNetworkFacade : MonoBehaviour, IServerNetworkHandler
{
    public static ServerNetworkFacade Instance;

    private ConcurrentDictionary<ulong, string> clientIdToPlayerId = new();
    private ConcurrentDictionary<string, ulong> playerIdToClientId = new();

    private IServerGameCore serverCore;

    // ------------------------------------------------------------------
    // 初始化 / 绑定
    // ------------------------------------------------------------------
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void BindServerCore(IServerGameCore core) => serverCore = core;

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void BindPlayer(ulong clientId, string playerId)
    {
        clientIdToPlayerId[clientId] = playerId;
        playerIdToClientId[playerId] = clientId;
    }

    public void RemovePlayer(string playerId)
    {
        if (playerIdToClientId.TryGetValue(playerId, out var clientId))
        {
            playerIdToClientId.TryRemove(playerId, out _);
            clientIdToPlayerId.TryRemove(clientId, out _);
        }
    }

    // ------------------------------------------------------------------
    // 出站：服务器 → 客户端（对局事件）
    // ------------------------------------------------------------------
    public void SendMjaiBatch(string playerId, List<MjaiEvent> events, string roomId, int from)
    {
        var batch = new MjaiBatchDto
        {
            RoomId = roomId,
            FromSeq = from,
            ToSeq = from + events.Count - 1,
            JsonEvents = events.Select(e => Newtonsoft.Json.JsonConvert.SerializeObject(e)).ToList()
        };

        if (playerIdToClientId.TryGetValue(playerId, out var cid))
        {
            ServerTransportHost.Instance.SendEventToClient(cid, RoutesDefs.Events.Mjai, JToken.FromObject(batch));
            Debug.Log($"Sent {Newtonsoft.Json.JsonConvert.SerializeObject(batch)} to {playerId}");
        }
    }


    // ------------------------------------------------------------------
    // 出站：服务器 → 客户端（系统事件）
    // ------------------------------------------------------------------
    public void SendHeartbeat(long timestamp = 0)
    {
        ServerTransportHost.Instance.BroadcastEvent(RoutesDefs.Events.Heartbeat, timestamp);
    }

    public void BroadcastPlayerStatus(PlayerStatusDto status)
    {
        ServerTransportHost.Instance.BroadcastEvent(RoutesDefs.Events.PlayerStatus, JToken.FromObject(status));
    }

    // ------------------------------------------------------------------
    // 入站：由 Handler 调用的房间请求处理
    // ------------------------------------------------------------------
    public RoomJoinResp RoomJoin(int clientId, RoomJoinReq req)
    {
        if (!clientIdToPlayerId.TryGetValue((ulong)clientId, out var playerId))
            return new RoomJoinResp { RoomId = req?.RoomId ?? string.Empty, Seat = -1 };

        var ok = serverCore.Room.JoinRoom(playerId, req.RoomId);
        var seat = ok ? serverCore.Room.GetSeatInRoom(playerId, req.RoomId) : -1;

        // 广播房间内：有人加入（包括自己），用于刷新 UI
        var members = serverCore.Room.GetRoomMembers(req.RoomId);
        Debug.Log($"🔍 RoomJoin: 房间成员=[{string.Join(",", members)}]");
        var clients = new List<int>();
        foreach (var pid in members)
        {
            if (playerIdToClientId.TryGetValue(pid, out var cid))
            {
                if (cid != (ulong) clientId)
                {

                clients.Add((int)cid);
                Debug.Log($"✅ 找到客户端映射: playerId={pid} -> clientId={cid}");
                } else
                {
                    Debug.Log($"不向{pid}发送");
                }
            }
            else
            {
                Debug.LogWarning($"⚠ 未找到客户端映射: playerId={pid}");
            }
        }
        Debug.Log($"🔍 RoomJoin: 将广播到的客户端列表=[{string.Join(",", clients)}]");

        if (clients.Count > 0)
        {
            var evt = new RoomJoinedEvt { RoomId = req.RoomId, PlayerId = playerId, Seat = seat };
            if (ServerTransportHost.Instance != null)
            {
                ServerTransportHost.Instance.BroadcastListEvent(clients, RoutesDefs.Events.RoomJoined, JToken.FromObject(evt));
            }
            else
            {
                Debug.LogWarning("⚠ ServerTransportHost.Instance 为 null，无法广播 RoomJoined 事件");
            }
        }

        // 发送完整的房间信息给新加入的玩家（包括房间设置、房主、当前所有玩家及其状态）
        SendRoomInfo(playerId, req.RoomId);

        return new RoomJoinResp { RoomId = req.RoomId, Seat = seat };
    }

    public RoomLeaveResp RoomLeave(int clientId, RoomLeaveReq req)
    {
        if (!clientIdToPlayerId.TryGetValue((ulong)clientId, out var playerId))
            return new RoomLeaveResp { Ok = false, Msg = "Player not bound" };

        var rid = string.IsNullOrEmpty(req?.RoomId) ? serverCore.Room.GetRoomIdForPlayer(playerId) : req.RoomId;
        if (string.IsNullOrEmpty(rid)) return new RoomLeaveResp { Ok = true, Msg = "Not in room" };

        var rid2 = serverCore.Room.LeaveRoomWithOwnerTransfer(playerId, out var newOwnerId);
        
        if (!string.IsNullOrEmpty(rid2))
        {
            BroadcastRoomLeft(rid2, playerId, newOwnerId);
        }
        return new RoomLeaveResp { Ok = true, Msg = "OK" };
    }

    public RoomReadyResp RoomReady(int clientId, RoomReadyReq req)
    {
        if (!clientIdToPlayerId.TryGetValue((ulong)clientId, out var playerId))
            return new RoomReadyResp { Ok = false, Msg = "Player not bound" };

        var rid = string.IsNullOrEmpty(req?.RoomId) ? serverCore.Room.GetRoomIdForPlayer(playerId) : req.RoomId;
        if (string.IsNullOrEmpty(rid))
            return new RoomReadyResp { Ok = false, Msg = "Not in room" };

        if (!serverCore.Room.IsMemberOfRoom(playerId, rid))
            return new RoomReadyResp { Ok = false, Msg = "Not in room" };

        bool requestedReady = req?.Ready ?? true;

        var readyApplied = serverCore.Room.SetPlayerReady(playerId, requestedReady);
        if (!readyApplied)
        {
            return new RoomReadyResp
            {
                Ok = false,
                Msg = "Set ready failed",
                Ready = requestedReady
            };
        }

        return new RoomReadyResp
        {
            Ok = true,
            Msg = "OK",
            Ready = requestedReady
        };
    }
    public RegisterResp Register(RegisterReq req)
    {
        var ok = serverCore.Auth.TryRegister(req.PlayerId, req.PasswordMD5);
        return new RegisterResp { Ok = ok, Msg = ok ? "OK" : "Fail" };
    }

    public LoginResp Login(int clientId, LoginReq req)
    {
        var ok = serverCore.Auth.TryLogin(req.PlayerId, req.PasswordMD5);
        if (ok)
        {
            BindPlayer((ulong)clientId, req.PlayerId);
        }
        return new LoginResp { Ok = ok, Msg = ok ? "OK" : "Fail" };
    }

    // ------------------------------------------------------------------
    // 出站：服务器 → 客户端（房间广播辅助）
    // ------------------------------------------------------------------
    public async Task<RoomCreateResp> CreateRoomAsync(RoomCreateReq req, int ownerClientId, CancellationToken ct)
    {
        string rid = null;
        string ownerId = null;
        MahjongSettings settings = null;

        if (clientIdToPlayerId.TryGetValue((ulong)ownerClientId, out var playerId))
        {
            // 解析请求中的设置
            settings = MahjongSettings.FromJson(req?.Settings);
            rid = serverCore.Room.CreateRoom(playerId, settings);
            ownerId = playerId;
        }

        return await Task.FromResult(new RoomCreateResp
        {
            RoomId = rid ?? string.Empty,
            Name = req?.Name ?? "",
            Settings = settings?.ToJson() ?? MahjongSettings.CreateDefault().ToJson(),
            OwnerId = ownerId ?? string.Empty
        });
    }

    /// <summary>
    /// 更新房间设置（仅房主可调用）
    /// </summary>
    public RoomSettingsUpdateResp UpdateRoomSettings(int clientId, RoomSettingsUpdateReq req)
    {
        if (!clientIdToPlayerId.TryGetValue((ulong)clientId, out var playerId))
            return new RoomSettingsUpdateResp { Ok = false, Msg = "Player not bound" };

        if (string.IsNullOrEmpty(req?.RoomId))
            return new RoomSettingsUpdateResp { Ok = false, Msg = "RoomId is required" };

        var settings = MahjongSettings.FromJson(req.Settings);
        var ok = serverCore.Room.UpdateRoomSettings(playerId, req.RoomId, settings);

        if (ok)
        {
            // 广播设置变更给房间内所有玩家
            BroadcastRoomSettingsChanged(req.RoomId, settings);
        }

        return new RoomSettingsUpdateResp
        {
            Ok = ok,
            Msg = ok ? "OK" : "Failed to update settings (not owner or invalid state)"
        };
    }

    /// <summary>
    /// 广播房间设置变更事件
    /// </summary>
    public void BroadcastRoomSettingsChanged(string roomId, MahjongSettings settings)
    {
        if (serverCore?.Room == null) return;

        var members = serverCore.Room.GetRoomMembers(roomId);
        var clients = ResolveClientIds(members);
        if (clients.Count == 0) return;

        var evt = new RoomSettingsChangedEvt
        {
            RoomId = roomId,
            Settings = settings?.ToJson() ?? "{}"
        };

        ServerTransportHost.Instance.BroadcastListEvent(clients, RoutesDefs.Events.RoomSettingsChanged, JToken.FromObject(evt));
        Debug.Log($"[ServerNetworkFacade] Broadcasted RoomSettingsChanged to {clients.Count} clients in room {roomId}");
    }

    /// <summary>
    /// 发送房间完整信息给指定玩家（加入房间时调用）
    /// </summary>
    public void SendRoomInfo(string playerId, string roomId)
    {
        if (!playerIdToClientId.TryGetValue(playerId, out var clientId))
            return;

        var ownerId = serverCore.Room.GetRoomOwnerId(roomId);
        var settings = serverCore.Room.GetRoomSettings(roomId);
        var members = serverCore.Room.GetRoomMembers(roomId);
        var readyPlayers = serverCore.Room.GetReadyPlayers(roomId);

        var players = members.Select(pid => new RoomPlayerInfo
        {
            PlayerId = pid,
            Seat = serverCore.Room.GetSeatInRoom(pid, roomId),
            IsReady = readyPlayers.Contains(pid)
        }).ToList();

        var evt = new RoomInfoEvt
        {
            RoomId = roomId,
            OwnerId = ownerId,
            Settings = settings?.ToJson() ?? "{}",
            Players = players
        };

        ServerTransportHost.Instance.SendEventToClient(clientId, RoutesDefs.Events.RoomInfo, JToken.FromObject(evt));
        Debug.Log($"[ServerNetworkFacade] Sent RoomInfo to player {playerId}");
    }

    /// <summary>
    /// 广播玩家离开房间事件
    /// </summary>
    public void BroadcastRoomLeft(string roomId, string leftPlayerId, string newOwnerId)
    {
        if (serverCore?.Room == null) return;

        var members = serverCore.Room.GetRoomMembers(roomId);
        var clients = ResolveClientIds(members);
        if (clients.Count == 0) return;

        var evt = new RoomLeftEvt
        {
            RoomId = roomId,
            PlayerId = leftPlayerId,
            NewOwnerId = newOwnerId
        };

        ServerTransportHost.Instance.BroadcastListEvent(clients, RoutesDefs.Events.RoomLeft, JToken.FromObject(evt));
        Debug.Log($"[ServerNetworkFacade] Broadcasted RoomLeft for player {leftPlayerId} in room {roomId}, new owner: {newOwnerId ?? "none"}");
    }

    // ------------------------------------------------------------------
    // 入站：来自客户端的请求
    // ------------------------------------------------------------------

    public void SetToggle(ulong clientId, ToggleType type, bool on)
    {
        if (clientIdToPlayerId.TryGetValue(clientId, out var pid))
        {
            serverCore.Auth.SetToggle(pid, type, on);
        }
    }

    public bool GetToggle(ulong clientId, ToggleType type)
    {
        if (clientIdToPlayerId.TryGetValue(clientId, out var pid))
        {
            return serverCore.Auth.GetToggle(pid, type);
        }
        return false;
    }

    // ------------------------------------------------------------------
    // 内部辅助方法
    // ------------------------------------------------------------------
    public void BroadcastRoomReady(string roomId, string playerId, bool ready)
    {
        if (serverCore?.Room == null) return;

        var members = serverCore.Room.GetRoomMembers(roomId);
        var clients = ResolveClientIds(members);
        if (clients.Count == 0) return;

        var evt = new RoomReadyEvt
        {
            RoomId = roomId,
            PlayerId = playerId,
            Ready = ready
        };

        ServerTransportHost.Instance.BroadcastListEvent(clients, RoutesDefs.Events.RoomReady, JToken.FromObject(evt));
    }

    public void BroadcastGameStarted(RoomStartInfo info)
    {
        // if (info == null) return;

        // if (serverCore?.Room == null) return;

        var members = serverCore.Room.GetRoomMembers(info.RoomId);
        var clients = ResolveClientIds(members);
        // if (clients.Count == 0) return;

        var evt = new GameStartedEvt
        {
            RoomId = info.RoomId,
            GameId = info.GameId,
            PlayerInGameIds = info.PlayerInGameIds
        };

        ServerTransportHost.Instance.BroadcastListEvent(clients, RoutesDefs.Events.GameStarted, JToken.FromObject(evt));
    }

    private List<int> ResolveClientIds(IEnumerable<string> playerIds)
    {
        var clients = new List<int>();
        if (playerIds == null) return clients;

        foreach (var pid in playerIds)
        {
            if (playerIdToClientId.TryGetValue(pid, out var cid))
            {
                clients.Add((int)cid);
            }
        }
        return clients;
    }

    // ===== IServerNetworkHandler =====
    public void OnMjaiAction(ulong clientId, MjaiActionReq req)
    {
        if (clientIdToPlayerId.TryGetValue(clientId, out var playerId))
        {
            try
            {
                // 解包MjaiActionReq中的ActionJson
                if (string.IsNullOrEmpty(req.ActionJson))
                {
                    Debug.LogWarning($"[ServerNetworkFacade] MjaiActionReq.ActionJson is empty for player {playerId}");
                    return;
                }

                // 解析Mjai事件
                var mjaiEvent = MjaiEvent.Parse(req.ActionJson);

                // 验证事件序号
                if (req.ExpectedSeq < 0)
                {
                    Debug.LogWarning($"[ServerNetworkFacade] Invalid ExpectedSeq {req.ExpectedSeq} for player {playerId}");
                    return;
                }

                // 将解包后的MjaiEvent发送给ServerGameCore
                // 这里考虑连续的Mjai发送，这就要求一定在主线程按个处理OnMjaiAction，而且在只有一个人能action的情况下
                // 这个函数会直接前进到核心处理，并自增CurSeq。从而第二次主线程处理的时候，是可以直接接收的。所以可以Mjai连发了。
                MainThreadDispatcher.Post(() =>
                serverCore.Room.OnMjaiAction(playerId, mjaiEvent, req.ExpectedSeq, req.RoomId));

                Debug.Log($"[ServerNetworkFacade] Player {playerId} sent {mjaiEvent.Type} action (seq: {req.ExpectedSeq})");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ServerNetworkFacade] Failed to process MjaiAction for player {playerId}: {ex.Message}");
            }
        }
    }

    public MjaiBatchDto SyncMjai(ulong clientId, MjaiSyncReq req)
    {
        if (clientIdToPlayerId.TryGetValue(clientId, out var playerId))
        {
            return serverCore.Room.SyncMjai(playerId, req) ?? new MjaiBatchDto { RoomId = req.RoomId, FromSeq = req.FromSeq, ToSeq = req.FromSeq, JsonEvents = new List<string>() };
        }
        return new MjaiBatchDto { RoomId = req.RoomId, FromSeq = req.FromSeq, ToSeq = req.FromSeq, JsonEvents = new List<string>() };
    }

    public void OnSyncTimerReceived(ulong clientId, float timerLeft)
    {
        if (clientIdToPlayerId.TryGetValue(clientId, out var playerId))
        {
            serverCore.Room.OnSyncTimerReceived(playerId, timerLeft);
        }
    }

    public void OnHeartbeatReceived(ulong clientId, long timestamp)
    {
        if (clientIdToPlayerId.TryGetValue(clientId, out var playerId))
        {
            serverCore.Room.OnHeartbeatReceived(playerId, timestamp);
        }
    }

    public void OnClientDisconnected(ulong clientId)
    {
        if (clientIdToPlayerId.TryGetValue(clientId, out var playerId))
        {
            RemovePlayer(playerId);
            serverCore.Room.PlayerDisconnect(playerId);
            BroadcastPlayerStatus(new PlayerStatusDto { PlayerId = playerId, Online = false });
        }
    }

    // 由 Facade 统一注册服务器 Handler
    public void RegisterHandlers(MessageRouter router, INetworkTransport transport)
    {
        router.Register(new HeartbeatHandler(this));
        router.Register(new CreateRoomHandler(this, transport));
        router.Register(new RegisterHandler(this, transport));
        router.Register(new LoginHandler(this, transport));
        router.Register(new RoomJoinHandler(this, transport));
        router.Register(new RoomLeaveHandler(this, transport));
        router.Register(new RoomReadyHandler(this, transport));
        router.Register(new RoomSettingsUpdateHandler(this, transport));  // 房间设置更新
        router.Register(new MjaiActionHandler(this));
        router.Register(new MjaiSyncHandler(this, transport));
        router.Register(new ToggleSetHandler(this));
        router.Register(new ToggleGetHandler(this, transport));
    }
}
