using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Networking.Protocol;
using Newtonsoft.Json.Linq;

public class ClientNetworkFacade : MonoBehaviour, IClientNetworkHandler
{
    public static ClientNetworkFacade Instance;

    private IClientNetworkHandler clientCore;
    private string currentRoomId = "";
    private long lastAppliedSeq = 0;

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

    public void BindClientCore(IClientNetworkHandler core)
    {
        clientCore = core;
    }

    public void SendPlayerActionToServer(string json)
    {
        // 玩家动作改为 Request，上送期望序号（必须等于服务端最新广播 seq + 1）
        var req = new MjaiActionReq
        {
            RoomId = currentRoomId,
            ExpectedSeq = lastAppliedSeq + 1,
            ActionJson = json
        };
        _ = Task.Run(async () =>
        {
            var (ok, resp, err) = await Api.RequestAsync<MjaiActionReq, MjaiActionResp>(
                RoutesDefs.InGame.MjaiAction, req, TimeSpan.FromSeconds(5), CancellationToken.None);
            if (!ok || resp == null || !resp.Ok)
            {
                Debug.LogWarning($"[Action] Rejected: {(err?.Msg ?? resp?.Msg ?? "Unknown")}");
            }
        });
    }

    public void SendHeartbeat(long timestamp = 0)
    {
        ClientTransportHost.Instance.SendEventToServer(RoutesDefs.Events.Heartbeat, timestamp);
    }

    public RouterClient Api => ClientTransportHost.Instance.Api;

    // 由 Facade 统一注册客户端 Handler
    public void RegisterHandlers(MessageRouter router)
    {
        // 对称结构：由 Facade 作为接收终点，再转发给 Core
        router.Register(new ClientMjaiHandler(this));
        router.Register(new ClientHeartbeatHandler(this));
        router.Register(new ClientPlayerStatusHandler(this));
        router.Register(new ClientRoomJoinedHandler(this));
    }

    // 断线回调：交由 Core 切回登录界面
    public void OnTransportDisconnected()
    {
        try { clientCore?.OnTransportDisconnected(); }
        catch (Exception ex) { Debug.LogException(ex); }
    }

    // 新：接收服务器下行的批量事件
    public void OnMjaiEventsBatchReceived(MjaiBatchDto batch)
    {
        MainThreadDispatcher.Post(async () =>
        {
            await ProcessMjaiBatchAsync(batch);
        });
    }

    private async Task ProcessMjaiBatchAsync(MjaiBatchDto batch)
    {
        if (batch == null || string.IsNullOrEmpty(batch.RoomId)) return;
        if (batch.RoomId != currentRoomId) return;

        // 重复或过时：丢弃
        if (batch.ToSeq <= lastAppliedSeq) return;

        // 情况A：批次与本地相邻（理想路径）
        if (batch.FromSeq == lastAppliedSeq + 1)
        {
            var events = new List<string>(batch.JsonEvents ?? new List<string>());
            clientCore?.OnMjaiEventsReceived(events);
            lastAppliedSeq = batch.ToSeq;

            // ACK（可做节流，这里直接发送）
            var ack = new MjaiAckReq { RoomId = currentRoomId, LastSeq = lastAppliedSeq };
            await Api.PublishAsync(RoutesDefs.InGame.MjaiAck, ack);
            return;
        }

        // 情况B：批次部分重叠（FromSeq <= lastAppliedSeq < ToSeq）→ 裁剪前缀，仅应用未应用的尾部
        if (batch.FromSeq <= lastAppliedSeq && batch.ToSeq > lastAppliedSeq)
        {
            var skip = (int)(lastAppliedSeq + 1 - batch.FromSeq);
            if (skip < 0) skip = 0;
            var list = batch.JsonEvents ?? new List<string>();
            if (skip < list.Count)
            {
                var tail = list.GetRange(skip, list.Count - skip);
                clientCore?.OnMjaiEventsReceived(tail);
            }
            lastAppliedSeq = batch.ToSeq;

            var ack = new MjaiAckReq { RoomId = currentRoomId, LastSeq = lastAppliedSeq };
            await Api.PublishAsync(RoutesDefs.InGame.MjaiAck, ack);
            return;
        }

        // 情况C：存在缺口（FromSeq > lastAppliedSeq + 1）→ 先同步
        if (batch.FromSeq > lastAppliedSeq + 1)
        {
            var syncReq = new MjaiSyncReq { RoomId = currentRoomId, FromSeq = lastAppliedSeq };
            var (ok, resp, err) = await Api.RequestAsync<MjaiSyncReq, MjaiBatchDto>(
                RoutesDefs.InGame.MjaiSync, syncReq, TimeSpan.FromSeconds(5), CancellationToken.None);
            if (ok && resp != null)
            {
                await ProcessMjaiBatchAsync(resp);
            }
            // 同步后，等待服务端继续按序推送
        }
    }

    // ===== IClientNetworkHandler（接收）=====
    public void OnMjaiEventsReceived(List<string> mjaiEvents)
    {
        var eventsCopy = new List<string>(mjaiEvents);
        MainThreadDispatcher.Post(() => clientCore?.OnMjaiEventsReceived(eventsCopy));
    }

    public void OnSyncTimerReceived(float timerLeft)
    {
        MainThreadDispatcher.Post(() => clientCore?.OnSyncTimerReceived(timerLeft));
    }

    public void OnHeartbeatReceived(long timestamp)
    {
        MainThreadDispatcher.Post(() => clientCore?.OnHeartbeatReceived(timestamp));
    }

    public void OnPlayerStatusReceived(PlayerStatusDto status)
    {
        MainThreadDispatcher.Post(() => clientCore?.OnPlayerStatusReceived(status));
    }

    // 重连后由 Host 触发的快速拉齐
    public async Task TriggerMjaiSyncAsync()
    {
        if (string.IsNullOrEmpty(currentRoomId)) return;
        var req = new MjaiSyncReq { RoomId = currentRoomId, FromSeq = lastAppliedSeq };
        var (ok, resp, err) = await Api.RequestAsync<MjaiSyncReq, MjaiBatchDto>(
            RoutesDefs.InGame.MjaiSync, req, TimeSpan.FromSeconds(5), CancellationToken.None);
        if (ok && resp != null)
        {
            await ProcessMjaiBatchAsync(resp);
        }
    }

    // ===== Lobby：Join/Leave =====
    public async Task<(bool ok, string err)> JoinRoomAsync(string roomId, CancellationToken ct = default)
    {
        var req = new RoomJoinReq { RoomId = roomId };
        var (ok, resp, err) = await Api.RequestAsync<RoomJoinReq, RoomJoinResp>(RoutesDefs.Lobby.RoomJoin, req, TimeSpan.FromSeconds(5), ct);
        if (!ok || resp == null) return (false, err?.Msg ?? "join failed");

        // 更新本地房间状态
        currentRoomId = resp.RoomId;
        lastAppliedSeq = 0; // 进入新房间，从 0 开始
        // 加入后做一次 Sync 拉齐
        try { await TriggerMjaiSyncAsync(); } catch { }
        return (true, "OK");
    }

    public async Task<(bool ok, string err)> LeaveRoomAsync(string roomId = null, CancellationToken ct = default)
    {
        var rid = string.IsNullOrEmpty(roomId) ? currentRoomId : roomId;
        var req = new RoomLeaveReq { RoomId = rid };
        var (ok, resp, err) = await Api.RequestAsync<RoomLeaveReq, RoomLeaveResp>(RoutesDefs.Lobby.RoomLeave, req, TimeSpan.FromSeconds(5), ct);
        if (!ok || resp == null || !resp.Ok) return (false, err?.Msg ?? resp?.Msg ?? "leave failed");

        // 清空本地状态
        if (rid == currentRoomId)
        {
            currentRoomId = string.Empty;
            lastAppliedSeq = 0;
        }
        return (true, "OK");
    }
}
