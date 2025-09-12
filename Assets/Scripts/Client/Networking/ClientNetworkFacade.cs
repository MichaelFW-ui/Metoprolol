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

    public void SendMjaiAction(MjaiActionReq req)
    {
        ClientTransportHost.Instance.SendEventToServer(RoutesDefs.InGame.MjaiAction, JToken.FromObject(req));
    }

    public void SendHeartbeat(long timestamp = 0)
    {
        ClientTransportHost.Instance.SendEventToServer(RoutesDefs.Events.Heartbeat, timestamp);
    }

    public RouterClient Api => ClientTransportHost.Instance.Api;

    // 由 Facade 统一注册客户端 Handler
    public void RegisterHandlers(MessageRouter router)
    {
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

    // ===== IClientNetworkHandler（接收）=====
    public void OnMjaiBatchReceived(MjaiBatchDto batch)
    {
        var copy = new MjaiBatchDto
        {
            RoomId = batch.RoomId,
            FromSeq = batch.FromSeq,
            ToSeq = batch.ToSeq,
            JsonEvents = new List<string>(batch.JsonEvents ?? new List<string>())
        };
        MainThreadDispatcher.Post(() => clientCore?.OnMjaiBatchReceived(copy));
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


    // ===== Lobby：Join/Leave =====
    public async Task<(bool ok, string err)> JoinRoomAsync(string roomId, CancellationToken ct = default)
    {
        var req = new RoomJoinReq { RoomId = roomId };
        var (ok, resp, err) = await Api.RequestAsync<RoomJoinReq, RoomJoinResp>(RoutesDefs.Lobby.RoomJoin, req, TimeSpan.FromSeconds(5), ct);
        if (!ok || resp == null) return (false, err?.Msg ?? "join failed");

        currentRoomId = resp.RoomId;
        return (true, "OK");
    }

    public async Task<(bool ok, string err)> LeaveRoomAsync(string roomId = null, CancellationToken ct = default)
    {
        var rid = string.IsNullOrEmpty(roomId) ? currentRoomId : roomId;
        var req = new RoomLeaveReq { RoomId = rid };
        var (ok, resp, err) = await Api.RequestAsync<RoomLeaveReq, RoomLeaveResp>(RoutesDefs.Lobby.RoomLeave, req, TimeSpan.FromSeconds(5), ct);
        if (!ok || resp == null || !resp.Ok) return (false, err?.Msg ?? resp?.Msg ?? "leave failed");

        if (rid == currentRoomId)
        {
            currentRoomId = string.Empty;
        }
        return (true, "OK");
    }

    public void SetHu(bool on)
    {
        ClientTransportHost.Instance.SendEventToServer(RoutesDefs.InGame.HuSet, JToken.FromObject(new ToggleDto { On = on }));
    }

    public async Task<bool> GetHuAsync(CancellationToken ct = default)
    {
        var (ok, resp, _) = await Api.RequestAsync<EmptyReq, ToggleDto>(RoutesDefs.InGame.HuGet, new EmptyReq(), TimeSpan.FromSeconds(5), ct);
        return ok && resp != null && resp.On;
    }

    public void SetLi(bool on)
    {
        ClientTransportHost.Instance.SendEventToServer(RoutesDefs.InGame.LiSet, JToken.FromObject(new ToggleDto { On = on }));
    }

    public async Task<bool> GetLiAsync(CancellationToken ct = default)
    {
        var (ok, resp, _) = await Api.RequestAsync<EmptyReq, ToggleDto>(RoutesDefs.InGame.LiGet, new EmptyReq(), TimeSpan.FromSeconds(5), ct);
        return ok && resp != null && resp.On;
    }

    public void SetMing(bool on)
    {
        ClientTransportHost.Instance.SendEventToServer(RoutesDefs.InGame.MingSet, JToken.FromObject(new ToggleDto { On = on }));
    }

    public async Task<bool> GetMingAsync(CancellationToken ct = default)
    {
        var (ok, resp, _) = await Api.RequestAsync<EmptyReq, ToggleDto>(RoutesDefs.InGame.MingGet, new EmptyReq(), TimeSpan.FromSeconds(5), ct);
        return ok && resp != null && resp.On;
    }

    public void SetQie(bool on)
    {
        ClientTransportHost.Instance.SendEventToServer(RoutesDefs.InGame.QieSet, JToken.FromObject(new ToggleDto { On = on }));
    }

    public async Task<bool> GetQieAsync(CancellationToken ct = default)
    {
        var (ok, resp, _) = await Api.RequestAsync<EmptyReq, ToggleDto>(RoutesDefs.InGame.QieGet, new EmptyReq(), TimeSpan.FromSeconds(5), ct);
        return ok && resp != null && resp.On;
    }

    // ===== 认证相关方法 =====
    public async Task<(bool ok, string err)> RegisterAsync(string username, string passwordPlain, CancellationToken ct = default)
    {
        var req = new RegisterReq { Username = username, PasswordMD5 = HashUtil.Md5(passwordPlain) };
        var (ok, data, err) = await Api.RequestAsync<RegisterReq, RegisterResp>(
            RoutesDefs.Lobby.Register, req, TimeSpan.FromSeconds(8), ct);

        if (!ok || data == null) return (false, err?.Msg ?? "网络错误");
        return (data.Ok, data.Msg);
    }

    public async Task<(bool ok, string err)> LoginAsync(string username, string passwordPlain, CancellationToken ct = default)
    {
        var req = new LoginReq { Username = username, PasswordMD5 = HashUtil.Md5(passwordPlain) };
        var (ok, data, err) = await Api.RequestAsync<LoginReq, LoginResp>(
            RoutesDefs.Lobby.Login, req, TimeSpan.FromSeconds(8), ct);

        if (!ok || data == null) return (false, err?.Msg ?? "网络错误");
        return (data.Ok, data.Msg);
    }
}
