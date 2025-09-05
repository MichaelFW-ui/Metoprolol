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
        if (env.Payload is JArray arr)
        {
            var list = arr.ToObject<List<string>>();
            facade?.OnMjaiEventsReceived(list);
        }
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
