#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Networking.Protocol;
using Newtonsoft.Json.Linq;

public class ClientNetworkFacade : MonoBehaviour
{
    public static ClientNetworkFacade Instance;

    private IClientNetworkHandler clientCore;
    private string currentRoomId = "";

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

    public void BindClientCore(IClientNetworkHandler core)
    {
        clientCore = core;
    }

    // ------------------------------------------------------------------
    // 出站：客户端 → 服务器（事件）
    // ------------------------------------------------------------------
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
        router.Register(new ClientRoomReadyHandler(this));
        router.Register(new ClientGameStartedHandler(this));
        router.Register(new ClientRoomSettingsChangedHandler(this));  // 房间设置变更
        router.Register(new ClientRoomInfoHandler(this));             // 房间完整信息
        router.Register(new ClientRoomLeftHandler(this));             // 玩家离开房间
    }

    // 断线回调：交由 Core 切回登录界面
    public void OnTransportDisconnected()
    {
        try { clientCore?.OnTransportDisconnected(); }
        catch (Exception ex) { Debug.LogException(ex); }
    }

    // ------------------------------------------------------------------
    // 入站：服务器 → 客户端（IClientNetworkHandler）
    // ------------------------------------------------------------------
    public void OnMjaiBatchReceived(MjaiBatchDto batch)
    {
        var copy = new MjaiBatchDto
        {
            RoomId = batch.RoomId,
            FromSeq = batch.FromSeq,
            ToSeq = batch.ToSeq,
            JsonEvents = new List<string>(batch.JsonEvents ?? new List<string>())
        };
        MainThreadDispatcher.Post(() => clientCore?.GetMatch()?.OnMjaiBatchReceived(copy));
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

    public void OnRoomJoined(RoomJoinedEvt evt)
    {
        if (evt == null) return;
        string roomId = evt.RoomId ?? string.Empty;
        string playerId = evt.PlayerId ?? string.Empty;
        int seat = evt.Seat;
        MainThreadDispatcher.Post(() => clientCore?.GetLobby()?.OnRoomJoined(roomId, playerId, seat));
    }

    public void OnRoomReady(RoomReadyEvt evt)
    {
        if (evt == null) return;
        string roomId = evt.RoomId ?? string.Empty;
        string playerId = evt.PlayerId ?? string.Empty;
        bool ready = evt.Ready;
        MainThreadDispatcher.Post(() => clientCore?.GetLobby()?.OnRoomReady(roomId, playerId, ready));
    }

    public void OnGameStarted(GameStartedEvt evt)
    {
        if (evt == null) return;
        string roomId = evt.RoomId ?? string.Empty;
        string gameId = evt.GameId ?? string.Empty;
        var mapping = evt.PlayerInGameIds != null
            ? new Dictionary<string, int>(evt.PlayerInGameIds)
            : new Dictionary<string, int>();
        MainThreadDispatcher.Post(() => clientCore?.GetLobby()?.OnGameStarted(roomId, gameId));
        MainThreadDispatcher.Post(() => clientCore?.GetMatch()?.OnGameStarted(roomId, gameId, mapping));
        MainThreadDispatcher.Post(() => clientCore?.OnGameStarted(roomId, gameId, mapping));
    }

    public void OnRoomSettingsChanged(RoomSettingsChangedEvt evt)
    {
        if (evt == null) return;
        string roomId = evt.RoomId ?? string.Empty;
        var settings = MahjongSettings.FromJson(evt.Settings);
        MainThreadDispatcher.Post(() => clientCore?.GetLobby()?.OnRoomSettingsChanged(roomId, settings));
    }

    public void OnRoomInfo(RoomInfoEvt evt)
    {
        if (evt == null) return;
        MainThreadDispatcher.Post(() => clientCore?.GetLobby()?.OnRoomInfo(evt));
    }

    public void OnRoomLeft(RoomLeftEvt evt)
    {
        if (evt == null) return;
        string roomId = evt.RoomId ?? string.Empty;
        string playerId = evt.PlayerId ?? string.Empty;
        string newOwnerId = evt.NewOwnerId;
        MainThreadDispatcher.Post(() => clientCore?.GetLobby()?.OnRoomLeft(roomId, playerId, newOwnerId));
    }

    // ------------------------------------------------------------------
    // 出站：Lobby 请求
    // ------------------------------------------------------------------
    public async Task<(bool ok, string roomId, string err)> CreateRoomAsync(string roomName = null, MahjongSettings settings = null, CancellationToken ct = default)
    {
        var settingsJson = settings?.ToJson() ?? MahjongSettings.CreateDefault().ToJson();
        var req = new RoomCreateReq { Name = roomName ?? string.Empty, Settings = settingsJson };
        var (ok, resp, err) = await Api.RequestAsync<RoomCreateReq, RoomCreateResp>(RoutesDefs.Lobby.RoomCreate, req, TimeSpan.FromSeconds(5), ct);
        if (!ok || resp == null)
        {
            var msg = err?.Msg ?? "创建房间失败";
            return (false, string.Empty, msg);
        }

        var roomId = resp.RoomId ?? string.Empty;
        currentRoomId = roomId;
        return (true, roomId, string.Empty);
    }

    /// <summary>
    /// 更新房间设置（仅房主可调用）
    /// </summary>
    public async Task<(bool ok, string err)> UpdateRoomSettingsAsync(MahjongSettings settings, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(currentRoomId))
            return (false, "未在房间中");

        var req = new RoomSettingsUpdateReq
        {
            RoomId = currentRoomId,
            Settings = settings?.ToJson() ?? "{}"
        };

        var (ok, resp, err) = await Api.RequestAsync<RoomSettingsUpdateReq, RoomSettingsUpdateResp>(
            RoutesDefs.Lobby.RoomSettingsUpdate, req, TimeSpan.FromSeconds(5), ct);

        if (!ok || resp == null || !resp.Ok)
        {
            var msg = err?.Msg ?? resp?.Msg ?? "更新设置失败";
            return (false, msg);
        }

        return (true, "OK");
    }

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

    public async Task<(bool ok, string err)> SetReadyAsync(bool ready, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(currentRoomId))
            return (false, "未在房间中");

        var req = new RoomReadyReq { RoomId = currentRoomId, Ready = ready };
        var (ok, resp, err) = await Api.RequestAsync<RoomReadyReq, RoomReadyResp>(RoutesDefs.Lobby.RoomReady, req, TimeSpan.FromSeconds(5), ct);
        if (!ok || resp == null || !resp.Ok)
        {
            var msg = err?.Msg ?? resp?.Msg ?? "准备失败";
            return (false, msg);
        }

        return (true, "OK");
    }

    // ------------------------------------------------------------------
    // 出站：In-Game Toggle 请求
    // ------------------------------------------------------------------
    public void SetToggle(ToggleType type, bool on)
    {
        var dto = new ToggleDto { Type = type, On = on };
        ClientTransportHost.Instance.SendEventToServer(RoutesDefs.InGame.ToggleSet, JToken.FromObject(dto));
    }

    public async Task<bool> GetToggleAsync(ToggleType type, CancellationToken ct = default)
    {
        var req = new ToggleDto { Type = type };
        var (ok, resp, _) = await Api.RequestAsync<ToggleDto, ToggleDto>(RoutesDefs.InGame.ToggleGet, req, TimeSpan.FromSeconds(5), ct);
        return ok && resp != null && resp.On;
    }

    // ------------------------------------------------------------------
    // 出站：认证请求
    // ------------------------------------------------------------------
    public async Task<(bool ok, string err)> RegisterAsync(string username, string passwordPlain, CancellationToken ct = default)
    {
        var req = new RegisterReq { PlayerId = username, PasswordMD5 = HashUtil.Md5(passwordPlain) };
        var (ok, data, err) = await Api.RequestAsync<RegisterReq, RegisterResp>(
            RoutesDefs.Lobby.Register, req, TimeSpan.FromSeconds(8), ct);

        if (!ok || data == null) return (false, err?.Msg ?? "网络错误");
        return (data.Ok, data.Msg);
    }

    public async Task<(bool ok, string err)> LoginAsync(string username, string passwordPlain, CancellationToken ct = default)
    {
        var req = new LoginReq { PlayerId = username, PasswordMD5 = HashUtil.Md5(passwordPlain) };
        var (ok, data, err) = await Api.RequestAsync<LoginReq, LoginResp>(
            RoutesDefs.Lobby.Login, req, TimeSpan.FromSeconds(8), ct);

        if (!ok || data == null) return (false, err?.Msg ?? "网络错误");
        return (data.Ok, data.Msg);
    }
}
#endif
