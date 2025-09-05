using System.Collections.Concurrent;
using System.Collections.Generic;
using UnityEngine;
using Networking.Protocol;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;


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

    public void BindServerCore(ServerGameCore core)
    {
        serverCore = core;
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

    public void SendMjaiEvents(string playerId, List<string> jsonEvents)
    {
        if (playerIdToClientId.TryGetValue(playerId, out var clientId))
        {
            ServerTransportHost.Instance.SendEventToClient(clientId, RoutesDefs.Events.Mjai, JArray.FromObject(jsonEvents));
        }
    }

    public void BroadcastMjaiEvents(List<string> jsonEvents)
    {
        ServerTransportHost.Instance.BroadcastEvent(RoutesDefs.Events.Mjai, JArray.FromObject(jsonEvents));
    }

    public void SendHeartbeat(long timestamp = 0)
    {
        ServerTransportHost.Instance.BroadcastEvent(RoutesDefs.Events.Heartbeat, timestamp);
    }

    public void BroadcastPlayerStatus(PlayerStatusDto status)
    {
        ServerTransportHost.Instance.BroadcastEvent(RoutesDefs.Events.PlayerStatus, JToken.FromObject(status));
    }

    public RegisterResp Register(RegisterReq req)
    {
        var ok = serverCore.TryRegister(req.Username, req.PasswordMD5);
        return new RegisterResp { Ok = ok, Msg = ok ? "OK" : "Fail" };
    }

    public LoginResp Login(int clientId, LoginReq req)
    {
        var ok = serverCore.TryLogin(req.Username, req.PasswordMD5);
        if (ok)
        {
            BindPlayer((ulong)clientId, req.Username);
        }
        return new LoginResp { Ok = ok, Msg = ok ? "OK" : "Fail" };
    }

     public async Task<RoomCreateResp> CreateRoomAsync(RoomCreateReq req, int ownerClientId, CancellationToken ct)
    {
        // 1) 最小校验（复杂规则可放到 ServerGameCore/Domain）
        // var name = string.IsNullOrWhiteSpace(req.Name) ? "Room" : req.Name.Trim();
        // var mode = string.IsNullOrWhiteSpace(req.Mode) ? "normal" : req.Mode.Trim();

        // 2) 生成房间ID（或调用 Core 内部生成）
        // var roomId = System.Guid.NewGuid().ToString("N");

        // 3) 调用核心逻辑（根据你的 ServerGameCore 实际 API 调整）
        // 下面两种二选一：

        // 3a) 如果 ServerGameCore 有异步创建：
        // await serverCore.CreateRoomAsync(roomId, name, mode, ownerClientId, ct);

        // 3b) 如果只有同步创建：
        if (clientIdToPlayerId.TryGetValue((ulong)ownerClientId, out var playerId))
        {
            serverCore.CreateRoom(playerId);
        }

        // 4) 返回 DTO（Handler 会写入 Envelope）
        // 临时实现 - 待 ServerGameCore.CreateRoom 实现后替换
        return await Task.FromResult(new RoomCreateResp {
            RoomId = "temp-room-id",
            Name = "临时房间",
            Settings = "{}",
            OwnerId = ownerClientId
        });
    }

    // ===== IServerNetworkHandler =====
    public void OnMjaiEvents(ulong clientId, string mjai)
    {
        if (clientIdToPlayerId.TryGetValue(clientId, out var playerId))
        {
            serverCore.OnMjaiEvents(playerId, mjai);
        }
    }

    public void OnSyncTimerReceived(ulong clientId, float timerLeft)
    {
        if (clientIdToPlayerId.TryGetValue(clientId, out var playerId))
        {
            serverCore.OnSyncTimerReceived(playerId, timerLeft);
        }
    }

    public void OnHeartbeatReceived(ulong clientId, long timestamp)
    {
        if (clientIdToPlayerId.TryGetValue(clientId, out var playerId))
        {
            serverCore.OnHeartbeatReceived(playerId, timestamp);
        }
    }

    public void OnClientDisconnected(ulong clientId)
    {
        if (clientIdToPlayerId.TryGetValue(clientId, out var playerId))
        {
            RemovePlayer(playerId);
            serverCore.HandlePlayerDisconnect(playerId);
            BroadcastPlayerStatus(new PlayerStatusDto { PlayerId = playerId, Online = false });
        }
    }

    // 由 Facade 统一注册服务器 Handler
    public void RegisterHandlers(MessageRouter router, WebSocketTransport transport)
    {
        router.Register(new MjaiEventsHandler(this));
        router.Register(new HeartbeatHandler(this));
        router.Register(new CreateRoomHandler(this, transport));
        router.Register(new RegisterHandler(this, transport));
        router.Register(new LoginHandler(this, transport));
    }
}
