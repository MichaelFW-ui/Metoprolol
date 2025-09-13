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

    private ServerGameCore serverCore;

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

    public void BindServerCore(ServerGameCore core) => serverCore = core;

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
        }
    }


    public void SendHeartbeat(long timestamp = 0)
    {
        ServerTransportHost.Instance.BroadcastEvent(RoutesDefs.Events.Heartbeat, timestamp);
    }

    public void BroadcastPlayerStatus(PlayerStatusDto status)
    {
        ServerTransportHost.Instance.BroadcastEvent(RoutesDefs.Events.PlayerStatus, JToken.FromObject(status));
    }

    // 只能从Handler访问。
    // ===== 房间：Join/Leave =====
    public RoomJoinResp RoomJoin(int clientId, RoomJoinReq req)
    {
        if (!clientIdToPlayerId.TryGetValue((ulong)clientId, out var playerId))
            return new RoomJoinResp { RoomId = req?.RoomId ?? string.Empty, Seat = -1 };

        var ok = serverCore.Room.JoinRoom(playerId, req.RoomId);
        var seat = ok ? serverCore.Room.GetSeatInRoom(playerId, req.RoomId) : -1;

        // 广播房间内：有人加入（包括自己），用于刷新 UI
        var members = serverCore.Room.GetRoomMembers(req.RoomId);
        var clients = new List<int>();
        foreach (var pid in members)
        {
            if (playerIdToClientId.TryGetValue(pid, out var cid)) clients.Add((int)cid);
        }
        if (clients.Count > 0)
        {
            var evt = new RoomJoinedEvt { RoomId = req.RoomId, PlayerId = playerId, Seat = seat };
            ServerTransportHost.Instance.BroadcastListEvent(clients, RoutesDefs.Events.RoomJoined, JToken.FromObject(evt));
        }

        return new RoomJoinResp { RoomId = req.RoomId, Seat = seat };
    }

    public RoomLeaveResp RoomLeave(int clientId, RoomLeaveReq req)
    {
        if (!clientIdToPlayerId.TryGetValue((ulong)clientId, out var playerId))
            return new RoomLeaveResp { Ok = false, Msg = "Player not bound" };

        var rid = string.IsNullOrEmpty(req?.RoomId) ? serverCore.Room.GetRoomIdForPlayer(playerId) : req.RoomId;
        if (string.IsNullOrEmpty(rid)) return new RoomLeaveResp { Ok = true, Msg = "Not in room" };

        serverCore.Room.LeaveRoom(playerId);
        return new RoomLeaveResp { Ok = true, Msg = "OK" };
    }
    public RegisterResp Register(RegisterReq req)
    {
        var ok = serverCore.Auth.TryRegister(req.Username, req.PasswordMD5);
        return new RegisterResp { Ok = ok, Msg = ok ? "OK" : "Fail" };
    }

    public LoginResp Login(int clientId, LoginReq req)
    {
        var ok = serverCore.Auth.TryLogin(req.Username, req.PasswordMD5);
        if (ok)
        {
            BindPlayer((ulong)clientId, req.Username);
        }
        return new LoginResp { Ok = ok, Msg = ok ? "OK" : "Fail" };
    }

    public async Task<RoomCreateResp> CreateRoomAsync(RoomCreateReq req, int ownerClientId, CancellationToken ct)
    {
        string rid = null;
        if (clientIdToPlayerId.TryGetValue((ulong)ownerClientId, out var playerId))
        {
            rid = serverCore.Room.CreateRoom(playerId);
        }
        return await Task.FromResult(new RoomCreateResp
        {
            RoomId = rid ?? string.Empty,
            Name = req?.Name ?? "",
            Settings = req?.Settings ?? "{}",
            OwnerId = ownerClientId
        });
    }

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
                if (req.ExpectedSeq <= 0)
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
            serverCore.Room.HandlePlayerDisconnect(playerId);
            BroadcastPlayerStatus(new PlayerStatusDto { PlayerId = playerId, Online = false });
        }
    }

    // 由 Facade 统一注册服务器 Handler
    public void RegisterHandlers(MessageRouter router, WebSocketTransport transport)
    {
        router.Register(new HeartbeatHandler(this));
        router.Register(new CreateRoomHandler(this, transport));
        router.Register(new RegisterHandler(this, transport));
        router.Register(new LoginHandler(this, transport));
        router.Register(new RoomJoinHandler(this, transport));
        router.Register(new RoomLeaveHandler(this, transport));
        router.Register(new MjaiActionHandler(this));
        router.Register(new MjaiSyncHandler(this, transport));
        router.Register(new ToggleSetHandler(this));
        router.Register(new ToggleGetHandler(this, transport));
    }
}
