using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Networking.Protocol;

public sealed class RoomJoinHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly WebSocketTransport transport;
    public RoomJoinHandler(ServerNetworkFacade facade, WebSocketTransport transport)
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
    private readonly WebSocketTransport transport;
    public RoomLeaveHandler(ServerNetworkFacade facade, WebSocketTransport transport)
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
    private readonly WebSocketTransport transport;
    public RoomReadyHandler(ServerNetworkFacade facade, WebSocketTransport transport)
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

