using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Networking.Protocol;

public sealed class LoginHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly WebSocketTransport transport;

    public LoginHandler(ServerNetworkFacade facade, WebSocketTransport transport)
    {
        this.facade = facade;
        this.transport = transport;
    }

    public IEnumerable<string> Routes => new[] { RoutesDefs.Lobby.Login };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var req = ((env.Payload as JObject) ?? new JObject()).ToObject<LoginReq>() ?? new LoginReq();
        var resp = facade.Login(senderId, req);
        MessageRouter.Reply(transport, senderId, env, resp, ok: true);
        return Task.FromResult(true);
    }
}
