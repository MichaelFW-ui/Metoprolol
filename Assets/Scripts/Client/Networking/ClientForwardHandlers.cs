using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Networking.Protocol;

public sealed class ClientLobbyHandler : IMessageHandler
{
    private readonly ClientNetworkFacade facade;
    public ClientLobbyHandler(ClientNetworkFacade facade) => this.facade = facade;

    public IEnumerable<string> Routes => new[]
    {
        "lobby/room/created",
        "lobby/room/joined",
        "lobby/player/status",
        "lobby/profile/info",
        "lobby/profile/games"
    };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        facade?.OnLobbyMessage((env.Payload as JObject)?.ToString());
        return Task.FromResult(true);
    }
}

public sealed class ClientMjaiHandler : IMessageHandler
{
    private readonly ClientNetworkFacade facade;
    public ClientMjaiHandler(ClientNetworkFacade facade) => this.facade = facade;

    public IEnumerable<string> Routes => new[] { "mjai/events" };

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

    public IEnumerable<string> Routes => new[] { "sys/heartbeat" };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        if (long.TryParse(env.Payload?.ToString(), out var ts))
            facade?.OnHeartbeatReceived(ts);
        return Task.FromResult(true);
    }
}

