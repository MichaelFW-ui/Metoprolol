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
        ServerLog.Mjai($"Toggle设置 client={senderId} type={dto.Type} on={dto.On}");
        return Task.FromResult(true);
    }
}

public sealed class ToggleGetHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly INetworkTransport transport;
    public ToggleGetHandler(ServerNetworkFacade facade, INetworkTransport transport)
    {
        this.facade = facade;
        this.transport = transport;
    }
    public IEnumerable<string> Routes => new[] { RoutesDefs.InGame.ToggleGet };
    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var dto = ((env.Payload as JObject) ?? new JObject()).ToObject<ToggleDto>() ?? new ToggleDto();
        var resp = new ToggleDto { Type = dto.Type, On = facade.GetToggle((ulong)senderId, dto.Type) };
        ServerLog.Mjai($"Toggle查询 client={senderId} type={resp.Type} on={resp.On}");

        MessageRouter.Reply(transport, senderId, env, resp, ok: true);
        return Task.FromResult(true);
    }
}

