using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Networking.Protocol;
using UnityEngine;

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
        Debug.Log($"[RegisterHandler] 收到注册请求: clientId={senderId}, playerId={req.PlayerId}");

        var resp = facade.Register(req);
        Debug.Log($"[RegisterHandler] 注册处理结果: ok={resp.Ok}, msg={resp.Msg}");

        MessageRouter.Reply(transport, senderId, env, resp, ok: true);
        return Task.FromResult(true);
    }
}
