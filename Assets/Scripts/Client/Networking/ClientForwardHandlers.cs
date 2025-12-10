#if !UNITY_SERVER
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Networking.Protocol;

public sealed class ClientMjaiHandler : IMessageHandler
{
    private readonly ClientNetworkFacade facade;
    public ClientMjaiHandler(ClientNetworkFacade facade) => this.facade = facade;

    public IEnumerable<string> Routes => new[] { RoutesDefs.Events.Mjai };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var dto = (env.Payload as JObject)?.ToObject<MjaiBatchDto>();
        if (dto != null)
            facade?.OnMjaiBatchReceived(dto);
        return Task.FromResult(true);
    }
}

public sealed class ClientHeartbeatHandler : IMessageHandler
{
    private readonly ClientNetworkFacade facade;
    public ClientHeartbeatHandler(ClientNetworkFacade facade) => this.facade = facade;

    public IEnumerable<string> Routes => new[] { RoutesDefs.Events.Heartbeat };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        if (long.TryParse(env.Payload?.ToString(), out var ts))
            facade?.OnHeartbeatReceived(ts);
        return Task.FromResult(true);
    }
}

public sealed class ClientPlayerStatusHandler : IMessageHandler
{
    private readonly ClientNetworkFacade facade;
    public ClientPlayerStatusHandler(ClientNetworkFacade facade) => this.facade = facade;

    // public IEnumerable<string> Routes => new[] { Routes.Events.PlayerStatus };
    public IEnumerable<string> Routes => new[] { RoutesDefs.Events.PlayerStatus };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var dto = (env.Payload as JObject)?.ToObject<PlayerStatusDto>();
        if (dto != null)
            facade?.OnPlayerStatusReceived(dto);
        return Task.FromResult(true);
    }
}

public sealed class ClientRoomJoinedHandler : IMessageHandler
{
    private readonly ClientNetworkFacade facade;
    public ClientRoomJoinedHandler(ClientNetworkFacade facade) => this.facade = facade;

    public IEnumerable<string> Routes => new[] { RoutesDefs.Events.RoomJoined };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        // 目前仅日志，可在此处更新 UI 或本地缓存
        try
        {
            UnityEngine.Debug.Log($"📥 ClientRoomJoinedHandler: 收到消息 senderId={senderId}, env.Type={env.Type}, env.Route={env.Route}");
            var dto = (env.Payload as JObject)?.ToObject<RoomJoinedEvt>();
            if (dto != null)
            {
                UnityEngine.Debug.Log($"[RoomJoined] room={dto.RoomId} player={dto.PlayerId} seat={dto.Seat}");
                facade?.OnRoomJoined(dto);
            }
            else
            {
                UnityEngine.Debug.LogWarning($"⚠ RoomJoinedEvt 解析失败，payload={env.Payload}");
            }
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogError($"❌ ClientRoomJoinedHandler 异常: {ex.Message}");
        }
        return Task.FromResult(true);
    }
}

public sealed class ClientRoomReadyHandler : IMessageHandler
{
    private readonly ClientNetworkFacade facade;
    public ClientRoomReadyHandler(ClientNetworkFacade facade) => this.facade = facade;

    public IEnumerable<string> Routes => new[] { RoutesDefs.Events.RoomReady };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        try
        {
            var dto = (env.Payload as JObject)?.ToObject<RoomReadyEvt>();
            if (dto != null)
            {
                facade?.OnRoomReady(dto);
            }
        }
        catch { }
        return Task.FromResult(true);
    }
}

public sealed class ClientGameStartedHandler : IMessageHandler
{
    private readonly ClientNetworkFacade facade;
    public ClientGameStartedHandler(ClientNetworkFacade facade) => this.facade = facade;

    public IEnumerable<string> Routes => new[] { RoutesDefs.Events.GameStarted };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
            var dto = (env.Payload as JObject)?.ToObject<GameStartedEvt>();
            facade?.OnGameStarted(dto);
        return Task.FromResult(true);
    }
}

/// <summary>
/// 房间设置变更事件处理器
/// </summary>
public sealed class ClientRoomSettingsChangedHandler : IMessageHandler
{
    private readonly ClientNetworkFacade facade;
    public ClientRoomSettingsChangedHandler(ClientNetworkFacade facade) => this.facade = facade;

    public IEnumerable<string> Routes => new[] { RoutesDefs.Events.RoomSettingsChanged };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        try
        {
            var dto = (env.Payload as JObject)?.ToObject<RoomSettingsChangedEvt>();
            if (dto != null)
            {
                UnityEngine.Debug.Log($"[RoomSettingsChanged] room={dto.RoomId}");
                facade?.OnRoomSettingsChanged(dto);
            }
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogError($"ClientRoomSettingsChangedHandler 异常: {ex.Message}");
        }
        return Task.FromResult(true);
    }
}

/// <summary>
/// 房间完整信息事件处理器（加入房间时接收）
/// </summary>
public sealed class ClientRoomInfoHandler : IMessageHandler
{
    private readonly ClientNetworkFacade facade;
    public ClientRoomInfoHandler(ClientNetworkFacade facade) => this.facade = facade;

    public IEnumerable<string> Routes => new[] { RoutesDefs.Events.RoomInfo };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        try
        {
            var dto = (env.Payload as JObject)?.ToObject<RoomInfoEvt>();
            if (dto != null)
            {
                UnityEngine.Debug.Log($"[RoomInfo] room={dto.RoomId} owner={dto.OwnerId} players={dto.Players?.Count ?? 0}");
                facade?.OnRoomInfo(dto);
            }
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogError($"ClientRoomInfoHandler 异常: {ex.Message}");
        }
        return Task.FromResult(true);
    }
}

/// <summary>
/// 玩家离开房间事件处理器
/// </summary>
public sealed class ClientRoomLeftHandler : IMessageHandler
{
    private readonly ClientNetworkFacade facade;
    public ClientRoomLeftHandler(ClientNetworkFacade facade) => this.facade = facade;

    public IEnumerable<string> Routes => new[] { RoutesDefs.Events.RoomLeft };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        try
        {
            var dto = (env.Payload as JObject)?.ToObject<RoomLeftEvt>();
            if (dto != null)
            {
                UnityEngine.Debug.Log($"[RoomLeft] room={dto.RoomId} player={dto.PlayerId} newOwner={dto.NewOwnerId ?? "null"}");
                facade?.OnRoomLeft(dto);
            }
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogError($"ClientRoomLeftHandler 异常: {ex.Message}");
        }
        return Task.FromResult(true);
    }
}

#endif
