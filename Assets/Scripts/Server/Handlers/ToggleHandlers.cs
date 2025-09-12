using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Networking.Protocol;

public sealed class LiSetHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    public LiSetHandler(ServerNetworkFacade facade) => this.facade = facade;
    public IEnumerable<string> Routes => new[] { RoutesDefs.InGame.LiSet };
    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var dto = ((env.Payload as JObject) ?? new JObject()).ToObject<ToggleDto>() ?? new ToggleDto();
        facade.SetLi((ulong)senderId, dto.On);
        return Task.FromResult(true);
    }
}

public sealed class LiGetHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly WebSocketTransport transport;
    public LiGetHandler(ServerNetworkFacade facade, WebSocketTransport transport) { this.facade = facade; this.transport = transport; }
    public IEnumerable<string> Routes => new[] { RoutesDefs.InGame.LiGet };
    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var resp = new ToggleDto { On = facade.GetLi((ulong)senderId) };
        MessageRouter.Reply(transport, senderId, env, resp, ok: true);
        return Task.FromResult(true);
    }
}

public sealed class HuSetHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    public HuSetHandler(ServerNetworkFacade facade) => this.facade = facade;
    public IEnumerable<string> Routes => new[] { RoutesDefs.InGame.HuSet };
    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var dto = ((env.Payload as JObject) ?? new JObject()).ToObject<ToggleDto>() ?? new ToggleDto();
        facade.SetHu((ulong)senderId, dto.On);
        return Task.FromResult(true);
    }
}

public sealed class HuGetHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly WebSocketTransport transport;
    public HuGetHandler(ServerNetworkFacade facade, WebSocketTransport transport) { this.facade = facade; this.transport = transport; }
    public IEnumerable<string> Routes => new[] { RoutesDefs.InGame.HuGet };
    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var resp = new ToggleDto { On = facade.GetHu((ulong)senderId) };
        MessageRouter.Reply(transport, senderId, env, resp, ok: true);
        return Task.FromResult(true);
    }
}

public sealed class MingSetHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    public MingSetHandler(ServerNetworkFacade facade) => this.facade = facade;
    public IEnumerable<string> Routes => new[] { RoutesDefs.InGame.MingSet };
    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var dto = ((env.Payload as JObject) ?? new JObject()).ToObject<ToggleDto>() ?? new ToggleDto();
        facade.SetMing((ulong)senderId, dto.On);
        return Task.FromResult(true);
    }
}

public sealed class MingGetHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly WebSocketTransport transport;
    public MingGetHandler(ServerNetworkFacade facade, WebSocketTransport transport) { this.facade = facade; this.transport = transport; }
    public IEnumerable<string> Routes => new[] { RoutesDefs.InGame.MingGet };
    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var resp = new ToggleDto { On = facade.GetMing((ulong)senderId) };
        MessageRouter.Reply(transport, senderId, env, resp, ok: true);
        return Task.FromResult(true);
    }
}

public sealed class QieSetHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    public QieSetHandler(ServerNetworkFacade facade) => this.facade = facade;
    public IEnumerable<string> Routes => new[] { RoutesDefs.InGame.QieSet };
    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var dto = ((env.Payload as JObject) ?? new JObject()).ToObject<ToggleDto>() ?? new ToggleDto();
        facade.SetQie((ulong)senderId, dto.On);
        return Task.FromResult(true);
    }
}

public sealed class QieGetHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly WebSocketTransport transport;
    public QieGetHandler(ServerNetworkFacade facade, WebSocketTransport transport) { this.facade = facade; this.transport = transport; }
    public IEnumerable<string> Routes => new[] { RoutesDefs.InGame.QieGet };
    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var resp = new ToggleDto { On = facade.GetQie((ulong)senderId) };
        MessageRouter.Reply(transport, senderId, env, resp, ok: true);
        return Task.FromResult(true);
    }
}
