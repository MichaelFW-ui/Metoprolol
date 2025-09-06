using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Networking.Protocol;

public sealed class MjaiActionHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly WebSocketTransport transport;
    public MjaiActionHandler(ServerNetworkFacade facade, WebSocketTransport transport)
    { this.facade = facade; this.transport = transport; }

    public IEnumerable<string> Routes => new[] { RoutesDefs.InGame.MjaiAction };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var req = ((env.Payload as JObject) ?? new JObject()).ToObject<MjaiActionReq>() ?? new MjaiActionReq();
        var resp = facade.ProcessMjaiAction(senderId, req);
        MessageRouter.Reply(transport, senderId, env, resp, ok: true);
        return Task.FromResult(true);
    }
}

public sealed class MjaiAckHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly WebSocketTransport transport;
    public MjaiAckHandler(ServerNetworkFacade facade, WebSocketTransport transport)
    { this.facade = facade; this.transport = transport; }

    public IEnumerable<string> Routes => new[] { RoutesDefs.InGame.MjaiAck };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var req = ((env.Payload as JObject) ?? new JObject()).ToObject<MjaiAckReq>() ?? new MjaiAckReq();
        facade.OnMjaiAck(senderId, req);
        return Task.FromResult(true);
    }
}

public sealed class MjaiSyncHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly WebSocketTransport transport;
    public MjaiSyncHandler(ServerNetworkFacade facade, WebSocketTransport transport)
    { this.facade = facade; this.transport = transport; }

    public IEnumerable<string> Routes => new[] { RoutesDefs.InGame.MjaiSync };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var req = ((env.Payload as JObject) ?? new JObject()).ToObject<MjaiSyncReq>() ?? new MjaiSyncReq();
        // 安全：仅向房间成员提供增量，非成员返回空批
        var resp = facade.SyncFromForSender(senderId, req);
        MessageRouter.Reply(transport, senderId, env, resp, ok: true);
        return Task.FromResult(true);
    }
}
