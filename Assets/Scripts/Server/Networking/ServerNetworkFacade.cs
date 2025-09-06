using System.Collections.Concurrent;
using System.Collections.Generic;
using UnityEngine;
using Networking.Protocol;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using System.Linq;


public class ServerNetworkFacade : MonoBehaviour, IServerNetworkHandler
{
    public static ServerNetworkFacade Instance;

    private ConcurrentDictionary<ulong, string> clientIdToPlayerId = new();
    private ConcurrentDictionary<string, ulong> playerIdToClientId = new();

    private ServerGameCore serverCore;

    // 多房间状态
    private enum RoomStatus { Waiting, InGame }

    private sealed class RoomState
    {
        public readonly object Lock = new();
        public long Seq = 0;
        public long BaseSeq = 0; // Log[0] 对应的序号 = BaseSeq + 1
        public readonly List<string> Log = new(); // index: seq-1
        public readonly ConcurrentDictionary<string, long> AckSeq = new(); // playerId -> last ack
        public RoomStatus Status = RoomStatus.Waiting;
    }
    private readonly ConcurrentDictionary<string, RoomState> rooms = new(); // roomId -> state

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            // 启动超时重发循环
            StartCoroutine(ResendLoop());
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

    // 老接口（兼容占位）：不再使用
    public void SendMjaiEvents(string playerId, List<string> jsonEvents) { }
    public void BroadcastMjaiEvents(List<string> jsonEvents) { }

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
        string rid = null;
        if (clientIdToPlayerId.TryGetValue((ulong)ownerClientId, out var playerId))
        {
            rid = serverCore.CreateRoom(playerId);
        }

        return await Task.FromResult(new RoomCreateResp {
            RoomId = rid ?? string.Empty,
            Name = req?.Name ?? "",
            Settings = req?.Settings ?? "{}",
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
            // 保存 playerId 以便后续按房间清理（等待阶段）
            var pid = playerId;
            RemovePlayer(playerId);
            serverCore.HandlePlayerDisconnect(playerId);
            BroadcastPlayerStatus(new PlayerStatusDto { PlayerId = playerId, Online = false });

            // 房间成员关系改由 ServerGameCore 统一管理；
            // 以下旧逻辑（在 Waiting 阶段从 RoomState.Members 移除）已不再适用，保留注释以供参考。
            // foreach (var kv in rooms)
            // {
            //     var rs = kv.Value;
            //     lock (rs.Lock)
            //     {
            //         if (rs.Status == RoomStatus.Waiting)
            //         {
            //             rs.Members.Remove(pid);
            //             rs.AckSeq.TryRemove(pid, out _);
            //         }
            //     }
            // }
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
        router.Register(new MjaiActionHandler(this, transport));
        router.Register(new MjaiAckHandler(this, transport));
        router.Register(new MjaiSyncHandler(this, transport));
    }

    // ===== 新增：可靠事件流相关 =====
    private RoomState GetOrCreateRoom(string roomId)
    {
        return rooms.GetOrAdd(roomId ?? "default-room", _ => new RoomState());
    }

    private List<int> GetRoomClientList(string roomId)
    {
        var list = new List<int>();
        var members = serverCore?.GetRoomMembers(roomId) ?? new List<string>();
        foreach (var pid in members)
        {
            if (playerIdToClientId.TryGetValue(pid, out var cid))
                list.Add((int)cid);
        }
        return list;
    }

    public MjaiActionResp ProcessMjaiAction(int clientId, MjaiActionReq req)
    {
        // 校验 playerId
        if (!clientIdToPlayerId.TryGetValue((ulong)clientId, out var playerId))
            return new MjaiActionResp { Ok = false, Msg = "Player not bound", NewSeq = 0 };

        // 解析房间：优先校验应用层的真实房间关系
        var roomId = string.IsNullOrEmpty(req.RoomId) ? serverCore.GetRoomIdForPlayer(playerId) : req.RoomId;
        if (string.IsNullOrEmpty(roomId) || !serverCore.IsMemberOfRoom(playerId, roomId))
            return new MjaiActionResp { Ok = false, Msg = "Player not in room", NewSeq = 0 };

        var room = GetOrCreateRoom(roomId);

        long expect;
        lock (room.Lock) expect = room.Seq + 1;
        if (req.ExpectedSeq != expect)
            return new MjaiActionResp { Ok = false, Msg = $"Seq mismatch, expect {expect}", NewSeq = room.Seq };

        // 领域校验与应用（若不合法直接拒绝）
        if (!serverCore.ValidateAndApplyAction(playerId, req.ActionJson, out var generatedEvents))
        {
            return new MjaiActionResp { Ok = false, Msg = "Action invalid", NewSeq = room.Seq };
        }

        // 采纳事件：为每个事件分配 seq，并广播一个批（From=old+1, To=new）
        long fromSeq, toSeq;
        lock (room.Lock)
        {
            fromSeq = room.Seq + 1;
            foreach (var evJson in generatedEvents)
            {
                room.Seq++;
                room.Log.Add(evJson);
            }
            toSeq = room.Seq;
            if (room.Status == RoomStatus.Waiting && toSeq > 0)
                room.Status = RoomStatus.InGame; // 首次产生事件，标记进入对局
        }

        var batch = new MjaiBatchDto
        {
            RoomId = roomId ?? "default-room",
            FromSeq = fromSeq,
            ToSeq = toSeq,
            JsonEvents = generatedEvents.ToList()
        };
        var clients = GetRoomClientList(roomId);
        if (clients.Count > 0)
            ServerTransportHost.Instance.BroadcastListEvent(clients, RoutesDefs.Events.Mjai, JToken.FromObject(batch));

        return new MjaiActionResp { Ok = true, Msg = "OK", NewSeq = toSeq };
    }

    // ===== 房间：Join/Leave =====
    public RoomJoinResp RoomJoin(int clientId, RoomJoinReq req)
    {
        if (!clientIdToPlayerId.TryGetValue((ulong)clientId, out var playerId))
            return new RoomJoinResp { RoomId = req?.RoomId ?? string.Empty, Seat = -1 };

        var ok = serverCore.JoinRoom(playerId, req.RoomId);
        var seat = ok ? serverCore.GetSeatInRoom(playerId, req.RoomId) : -1;

        // 广播房间内：有人加入（包括自己），用于刷新 UI
        var members = serverCore.GetRoomMembers(req.RoomId);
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

        var rid = string.IsNullOrEmpty(req?.RoomId) ? serverCore.GetRoomIdForPlayer(playerId) : req.RoomId;
        if (string.IsNullOrEmpty(rid)) return new RoomLeaveResp { Ok = true, Msg = "Not in room" };

        serverCore.LeaveRoom(playerId);
        return new RoomLeaveResp { Ok = true, Msg = "OK" };
    }

    public void OnMjaiAck(int clientId, MjaiAckReq req)
    {
        var room = GetOrCreateRoom(req.RoomId);
        if (clientIdToPlayerId.TryGetValue((ulong)clientId, out var pid))
        {
            room.AckSeq[pid] = req.LastSeq;
        }
        lock (room.Lock)
        {
            // 清理：当所有在线成员的 AckSeq 均 >= 某值时，清理日志头部
            long minAck = long.MaxValue;
            bool hasOnline = false;
            var members = serverCore?.GetRoomMembers(req.RoomId) ?? new List<string>();
            foreach (var member in members)
            {
                if (!playerIdToClientId.ContainsKey(member)) continue; // 仅在线成员
                hasOnline = true;
                var a = room.AckSeq.TryGetValue(member, out var v) ? v : 0;
                if (a < minAck) minAck = a;
            }
            if (hasOnline && minAck >= room.BaseSeq)
            {
                var removeCountLong = minAck - room.BaseSeq;
                if (removeCountLong > 0)
                {
                    var removeCount = (int)System.Math.Min(removeCountLong, room.Log.Count);
                    if (removeCount > 0)
                    {
                        room.Log.RemoveRange(0, removeCount);
                        room.BaseSeq += removeCount;
                    }
                }
            }
        }
    }

    public MjaiBatchDto SyncFrom(MjaiSyncReq req)
    {
        var room = GetOrCreateRoom(req.RoomId);
        long from = req.FromSeq;
        long to;
        List<string> slice;
        lock (room.Lock)
        {
            to = room.Seq;
            if (from >= to)
            {
                return new MjaiBatchDto { RoomId = req.RoomId, FromSeq = from, ToSeq = from, JsonEvents = new List<string>() };
            }
            // 取 (from, to]，索引起点 = from - BaseSeq
            var start = from - room.BaseSeq;
            if (start < 0) start = 0;
            if (start > int.MaxValue) start = int.MaxValue;
            var startIdx = (int)start;
            var cnt = to - from;
            if (cnt > int.MaxValue) cnt = int.MaxValue;
            var count = (int)cnt;
            slice = room.Log.Skip(startIdx).Take(count).ToList();
        }
        return new MjaiBatchDto { RoomId = req.RoomId, FromSeq = from + 1, ToSeq = to, JsonEvents = slice };
    }

    // 仅向房间成员返回增量；非成员返回空批，避免数据泄露
    public MjaiBatchDto SyncFromForSender(int senderId, MjaiSyncReq req)
    {
        if (!clientIdToPlayerId.TryGetValue((ulong)senderId, out var pid))
        {
            return new MjaiBatchDto { RoomId = req.RoomId, FromSeq = req.FromSeq, ToSeq = req.FromSeq, JsonEvents = new List<string>() };
        }
        // 仅房间成员可拉增量
        if (!serverCore.IsMemberOfRoom(pid, req.RoomId))
        {
            return new MjaiBatchDto { RoomId = req.RoomId, FromSeq = req.FromSeq, ToSeq = req.FromSeq, JsonEvents = new List<string>() };
        }
        return SyncFrom(req);
    }

    private System.Collections.IEnumerator ResendLoop()
    {
        var wait = new WaitForSeconds(2f);
        const int MaxBatchBytes = 32 * 1024; // 单批最大字节数（UTF8 近似）
        while (true)
        {
            yield return wait;
            foreach (var kv in rooms)
            {
                var roomId = kv.Key;
                var rs = kv.Value;
                long cur;
                lock (rs.Lock) cur = rs.Seq;
                if (cur == 0) continue;
                var memberSnapshot = serverCore?.GetRoomMembers(roomId) ?? new List<string>();
                if (memberSnapshot.Count == 0) continue;

                foreach (var pid in memberSnapshot)
                {
                    var ack = rs.AckSeq.TryGetValue(pid, out var a) ? a : 0;
                    if (ack < cur)
                    {
                        // 补发 (ack, cur]，在同一把锁中确定 ToSeq 与切片
                        List<string> slice;
                        long toSeq;
                        lock (rs.Lock)
                        {
                            toSeq = rs.Seq;
                            var start = ack - rs.BaseSeq;
                            if (start < 0) start = 0;
                            if (start > int.MaxValue) start = int.MaxValue;
                            var startIdx = (int)start;
                            var cnt = toSeq - ack;
                            if (cnt > int.MaxValue) cnt = int.MaxValue;
                            var count = (int)cnt;
                            slice = rs.Log.Skip(startIdx).Take(count).ToList();
                        }
                        // 根据字节上限打包
                        var packed = new List<string>();
                        int bytes = 0;
                        foreach (var ev in slice)
                        {
                            int inc = System.Text.Encoding.UTF8.GetByteCount(ev);
                            if (bytes > 0 && bytes + inc > MaxBatchBytes) break;
                            packed.Add(ev);
                            bytes += inc;
                        }
                        if (packed.Count == 0 && slice.Count > 0)
                        {
                            // 至少发一个，避免卡死
                            packed.Add(slice[0]);
                        }
                        var batchCount = packed.Count;
                        var batch = new MjaiBatchDto
                        {
                            RoomId = roomId,
                            FromSeq = ack + 1,
                            ToSeq = ack + batchCount,
                            JsonEvents = packed
                        };
                        // 单播给该玩家当前在线的客户端
                        if (playerIdToClientId.TryGetValue(pid, out var cid))
                        {
                            ServerTransportHost.Instance.SendEventToClient(cid, RoutesDefs.Events.Mjai, JToken.FromObject(batch));
                        }
                    }
                }
            }
        }
    }
}
