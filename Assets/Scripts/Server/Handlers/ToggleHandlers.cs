using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Networking.Protocol;

public sealed class ToggleSetHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    public ToggleSetHandler(ServerNetworkFacade facade) => this.facade = facade;
    public IEnumerable<string> Routes => new[] { RoutesDefs.InGame.ToggleSet };
    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var dto = ((env.Payload as JObject) ?? new JObject()).ToObject<ToggleDto>() ?? new ToggleDto();
        facade.SetToggle((ulong)senderId, dto.Type, dto.On);
        return Task.FromResult(true);
    }
}

public sealed class ToggleGetHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly WebSocketTransport transport;
    public ToggleGetHandler(ServerNetworkFacade facade, WebSocketTransport transport)
    {
        this.facade = facade;
        this.transport = transport;
    }
    public IEnumerable<string> Routes => new[] { RoutesDefs.InGame.ToggleGet };
    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var dto = ((env.Payload as JObject) ?? new JObject()).ToObject<ToggleDto>() ?? new ToggleDto();
        var resp = new ToggleDto { Type = dto.Type, On = facade.GetToggle((ulong)senderId, dto.Type) };
        MessageRouter.Reply(transport, senderId, env, resp, ok: true);
        return Task.FromResult(true);
    }
}

