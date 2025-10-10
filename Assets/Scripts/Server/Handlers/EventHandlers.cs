using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Networking.Protocol;
using UnityEngine;

public sealed class MjaiActionHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    public MjaiActionHandler(ServerNetworkFacade facade) => this.facade = facade;

    public IEnumerable<string> Routes => new[] { RoutesDefs.InGame.MjaiAction };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var req = ((env.Payload as JObject) ?? new JObject()).ToObject<MjaiActionReq>() ?? new MjaiActionReq();
        Debug.Log($"[MjaiActionHandler] 收到Mjai动作: clientId={senderId}, roomId={req.RoomId}, expectedSeq={req.ExpectedSeq}, actionJson={req.ActionJson?.Substring(0, System.Math.Min(50, req.ActionJson?.Length ?? 0))}...");

        facade.OnMjaiAction((ulong)senderId, req);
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
            Debug.Log($"[HeartbeatHandler] 收到心跳: clientId={senderId}, timestamp={ts}");
            facade?.OnHeartbeatReceived((ulong)senderId, ts);
        }
        return Task.FromResult(true);
    }
}
