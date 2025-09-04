using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Networking.Protocol;

public sealed class LobbyForwardHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    public LobbyForwardHandler(ServerNetworkFacade facade) => this.facade = facade;

    public IEnumerable<string> Routes => new[]
    {
        "lobby/auth/register",
        "lobby/auth/login",
        "lobby/room/create",
        "lobby/room/join",
        "lobby/room/ready",
        "match/start",
        "lobby/recent/list",
        "lobby/online/players",
        "lobby/online/friends",
        "lobby/friend/invites"
    };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        facade?.OnLobbyMessage((ulong)senderId, env.Payload?.ToString());
        return Task.FromResult(true);
    }
}

public sealed class MjaiEventsHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    public MjaiEventsHandler(ServerNetworkFacade facade) => this.facade = facade;

    public IEnumerable<string> Routes => new[] { "mjai/events" };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        facade?.OnMjaiEvents((ulong)senderId, env.Payload?.ToString());
        return Task.FromResult(true);
    }
}

public sealed class HeartbeatHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    public HeartbeatHandler(ServerNetworkFacade facade) => this.facade = facade;

    public IEnumerable<string> Routes => new[] { "sys/heartbeat" };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        if (long.TryParse(env.Payload?.ToString(), out var ts))
        {
            facade?.OnHeartbeatReceived((ulong)senderId, ts);
        }
        return Task.FromResult(true);
    }
}

