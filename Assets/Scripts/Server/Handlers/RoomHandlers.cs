using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Networking.Protocol;

public sealed class RoomJoinHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly INetworkTransport transport;
    public RoomJoinHandler(ServerNetworkFacade facade, INetworkTransport transport)
    { this.facade = facade; this.transport = transport; }

    public IEnumerable<string> Routes => new[] { RoutesDefs.Lobby.RoomJoin };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var req = ((env.Payload as JObject) ?? new JObject()).ToObject<RoomJoinReq>() ?? new RoomJoinReq();
        var resp = facade.RoomJoin(senderId, req);
        MessageRouter.Reply(transport, senderId, env, resp, ok: true);
        return Task.FromResult(true);
    }
}

public sealed class RoomLeaveHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly INetworkTransport transport;
    public RoomLeaveHandler(ServerNetworkFacade facade, INetworkTransport transport)
    { this.facade = facade; this.transport = transport; }

    public IEnumerable<string> Routes => new[] { RoutesDefs.Lobby.RoomLeave };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var req = ((env.Payload as JObject) ?? new JObject()).ToObject<RoomLeaveReq>() ?? new RoomLeaveReq();
        var resp = facade.RoomLeave(senderId, req);
        MessageRouter.Reply(transport, senderId, env, resp, ok: true);
        return Task.FromResult(true);
    }
}

public sealed class RoomReadyHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly INetworkTransport transport;
    public RoomReadyHandler(ServerNetworkFacade facade, INetworkTransport transport)
    { this.facade = facade; this.transport = transport; }

    public IEnumerable<string> Routes => new[] { RoutesDefs.Lobby.RoomReady };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var req = ((env.Payload as JObject) ?? new JObject()).ToObject<RoomReadyReq>() ?? new RoomReadyReq();
        var resp = facade.RoomReady(senderId, req);
        MessageRouter.Reply(transport, senderId, env, resp, ok: resp?.Ok ?? false);
        return Task.FromResult(true);
    }
}

/// <summary>
/// 房间设置更新处理器（仅房主可调用）
/// </summary>
public sealed class RoomSettingsUpdateHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly INetworkTransport transport;

    public RoomSettingsUpdateHandler(ServerNetworkFacade facade, INetworkTransport transport)
    {
        this.facade = facade;
        this.transport = transport;
    }

    public IEnumerable<string> Routes => new[] { RoutesDefs.Lobby.RoomSettingsUpdate };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var req = ((env.Payload as JObject) ?? new JObject()).ToObject<RoomSettingsUpdateReq>() ?? new RoomSettingsUpdateReq();
        var resp = facade.UpdateRoomSettings(senderId, req);
        MessageRouter.Reply(transport, senderId, env, resp, ok: resp.Ok);
        return Task.FromResult(true);
    }
}
