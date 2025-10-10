using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Networking.Protocol;
using UnityEngine;

public sealed class MjaiSyncHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly INetworkTransport transport;
    public MjaiSyncHandler(ServerNetworkFacade facade, INetworkTransport transport)
    { this.facade = facade; this.transport = transport; }

    public IEnumerable<string> Routes => new[] { RoutesDefs.InGame.MjaiSync };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var req = ((env.Payload as JObject) ?? new JObject()).ToObject<MjaiSyncReq>() ?? new MjaiSyncReq();
        Debug.Log($"[MjaiSyncHandler] 收到Mjai同步请求: clientId={senderId}, roomId={req.RoomId}, fromSeq={req.FromSeq}");

        var resp = facade.SyncMjai((ulong)senderId, req);
        Debug.Log($"[MjaiSyncHandler] Mjai同步结果: roomId={resp.RoomId}, fromSeq={resp.FromSeq}, toSeq={resp.ToSeq}, eventsCount={resp.JsonEvents?.Count ?? 0}");

        // MjaiSync应当是用Request的方法。
        MessageRouter.Reply(transport, senderId, env, resp, ok: true);
        return Task.FromResult(true);
    }
}
