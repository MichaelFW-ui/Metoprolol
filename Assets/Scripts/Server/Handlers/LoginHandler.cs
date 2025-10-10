using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Networking.Protocol;
using UnityEngine;

public sealed class LoginHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly INetworkTransport transport;

    public LoginHandler(ServerNetworkFacade facade, INetworkTransport transport)
    {
        this.facade = facade;
        this.transport = transport;
    }

    public IEnumerable<string> Routes => new[] { RoutesDefs.Lobby.Login };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var req = ((env.Payload as JObject) ?? new JObject()).ToObject<LoginReq>() ?? new LoginReq();
        Debug.Log($"[LoginHandler] 收到登录请求: clientId={senderId}, playerId={req.PlayerId}");

        var resp = facade.Login(senderId, req);
        Debug.Log($"[LoginHandler] 登录处理结果: ok={resp.Ok}, msg={resp.Msg}");

        MessageRouter.Reply(transport, senderId, env, resp, ok: true);
        return Task.FromResult(true);
    }
}
