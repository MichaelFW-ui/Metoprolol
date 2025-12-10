using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Networking.Protocol;
using UnityEngine;

public sealed class RoomJoinHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly INetworkTransport transport;
    public RoomJoinHandler(ServerNetworkFacade facade, INetworkTransport transport)
    { this.facade = facade; this.transport = transport; }

    public IEnumerable<string> Routes => new[] { RoutesDefs.Lobby.RoomJoin };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var req = ((env.Payload as JObject) ?? new JObject()).ToObject<RoomJoinReq>() ?? new RoomJoinReq();
        Debug.Log($"[RoomJoinHandler] 收到加入房间请求: clientId={senderId}, roomId={req.RoomId}");

        var resp = facade.RoomJoin(senderId, req);
        Debug.Log($"[RoomJoinHandler] 加入房间结果: ok={resp.Seat >= 0}, seat={resp.Seat}, roomId={resp.RoomId}");

        MessageRouter.Reply(transport, senderId, env, resp, ok: true);
        return Task.FromResult(true);
    }
}

public sealed class RoomLeaveHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly INetworkTransport transport;
    public RoomLeaveHandler(ServerNetworkFacade facade, INetworkTransport transport)
    { this.facade = facade; this.transport = transport; }

    public IEnumerable<string> Routes => new[] { RoutesDefs.Lobby.RoomLeave };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var req = ((env.Payload as JObject) ?? new JObject()).ToObject<RoomLeaveReq>() ?? new RoomLeaveReq();
        Debug.Log($"[RoomLeaveHandler] 收到离开房间请求: clientId={senderId}, roomId={req.RoomId}");

        var resp = facade.RoomLeave(senderId, req);
        Debug.Log($"[RoomLeaveHandler] 离开房间结果: ok={resp.Ok}, msg={resp.Msg}");

        MessageRouter.Reply(transport, senderId, env, resp, ok: true);
        return Task.FromResult(true);
    }
}

public sealed class RoomReadyHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly INetworkTransport transport;
    public RoomReadyHandler(ServerNetworkFacade facade, INetworkTransport transport)
    { this.facade = facade; this.transport = transport; }

    public IEnumerable<string> Routes => new[] { RoutesDefs.Lobby.RoomReady };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var req = ((env.Payload as JObject) ?? new JObject()).ToObject<RoomReadyReq>() ?? new RoomReadyReq();
        Debug.Log($"[RoomReadyHandler] 收到准备状态请求: clientId={senderId}, roomId={req.RoomId}, ready={req.Ready}");

        var resp = facade.RoomReady(senderId, req);
        Debug.Log($"[RoomReadyHandler] 准备状态结果: ok={resp.Ok}, msg={resp.Msg}, ready={resp.Ready}");

        MessageRouter.Reply(transport, senderId, env, resp, ok: resp?.Ok ?? false);
        return Task.FromResult(true);
    }
}

/// <summary>
/// 房间设置更新处理器（仅房主可调用）
/// </summary>
public sealed class RoomSettingsUpdateHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly INetworkTransport transport;

    public RoomSettingsUpdateHandler(ServerNetworkFacade facade, INetworkTransport transport)
    {
        this.facade = facade;
        this.transport = transport;
    }

    public IEnumerable<string> Routes => new[] { RoutesDefs.Lobby.RoomSettingsUpdate };

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var req = ((env.Payload as JObject) ?? new JObject()).ToObject<RoomSettingsUpdateReq>() ?? new RoomSettingsUpdateReq();
        Debug.Log($"[RoomSettingsUpdateHandler] 收到房间设置更新请求: clientId={senderId}, roomId={req.RoomId}");

        var resp = facade.UpdateRoomSettings(senderId, req);
        Debug.Log($"[RoomSettingsUpdateHandler] 房间设置更新结果: ok={resp.Ok}, msg={resp.Msg}");

        MessageRouter.Reply(transport, senderId, env, resp, ok: resp.Ok);
        return Task.FromResult(true);
    }
}

