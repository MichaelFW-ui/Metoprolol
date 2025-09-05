using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Networking.Protocol;

public sealed class MjaiEventsHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    public MjaiEventsHandler(ServerNetworkFacade facade) => this.facade = facade;

    public IEnumerable<string> Routes => new[] { RoutesDefs.Events.Mjai };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        facade.OnMjaiEvents((ulong)senderId, env.Payload?.ToString());
        return Task.FromResult(true);
    }
}

public sealed class HeartbeatHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    public HeartbeatHandler(ServerNetworkFacade facade) => this.facade = facade;

    public IEnumerable<string> Routes => new[] { RoutesDefs.Events.Heartbeat };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        if (long.TryParse(env.Payload?.ToString(), out var ts))
        {
            facade?.OnHeartbeatReceived((ulong)senderId, ts);
        }
        return Task.FromResult(true);
    }
}
