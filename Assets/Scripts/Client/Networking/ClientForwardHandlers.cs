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
        // 新协议：服务器下行批量，包含 FromSeq/ToSeq/JsonEvents
        var batch = (env.Payload as JObject)?.ToObject<MjaiBatchDto>();
        if (batch != null)
            facade?.OnMjaiEventsBatchReceived(batch);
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
            var dto = (env.Payload as JObject)?.ToObject<RoomJoinedEvt>();
            if (dto != null)
            {
                UnityEngine.Debug.Log($"[RoomJoined] room={dto.RoomId} player={dto.PlayerId} seat={dto.Seat}");
            }
        }
        catch { }
        return Task.FromResult(true);
    }
}
