using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Networking.Protocol;

public sealed class RegisterHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly INetworkTransport transport;

    public RegisterHandler(ServerNetworkFacade facade, INetworkTransport transport)
    {
        this.facade = facade;
        this.transport = transport;
    }

    public IEnumerable<string> Routes => new[] { RoutesDefs.Lobby.Register };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var req = ((env.Payload as JObject) ?? new JObject()).ToObject<RegisterReq>() ?? new RegisterReq();
        var resp = facade.Register(req);
        ServerLog.Room($"注册 client={senderId} player={req.PlayerId} ok={resp.Ok}");

        MessageRouter.Reply(transport, senderId, env, resp, ok: true);
        return Task.FromResult(true);
    }
}
