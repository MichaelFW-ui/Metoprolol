using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Networking.Protocol;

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
        var resp = facade.SyncMjai((ulong)senderId, req);
        ServerLog.Mjai(
            $"同步 room={resp.RoomId} client={senderId} from={resp.FromSeq} to={resp.ToSeq} count={resp.JsonEvents?.Count ?? 0}");

        // MjaiSync应当是用Request的方法。
        MessageRouter.Reply(transport, senderId, env, resp, ok: true);
        return Task.FromResult(true);
    }
}
