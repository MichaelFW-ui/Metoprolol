using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Networking.Protocol;
using UnityEngine;

public sealed class CreateRoomHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly INetworkTransport transport;

    // 只保留一个构造函数，注入 facade 和 transport
    public CreateRoomHandler(ServerNetworkFacade facade, INetworkTransport transport)
    {
        this.facade = facade;
        this.transport = transport;
    }

    public IEnumerable<string> Routes => new[] { RoutesDefs.Lobby.RoomCreate };

    public async Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        try
        {
            // 1) 解析请求
            var p = (env.Payload as JObject) ?? new JObject();
            var roomName = p.Value<string>("name") ?? "Room";
            var settings = p.Value<string>("settings") ?? "{}";

            Debug.Log($"[CreateRoomHandler] 收到创建房间请求: clientId={senderId}, roomName={roomName}, settings={settings}");

            // 2) 调业务（回到 Facade/ServerCore 查询/创建）
            var data = await facade.CreateRoomAsync(
                new RoomCreateReq { Name = roomName, Settings = settings }, ownerClientId: senderId, ct);

            Debug.Log($"[CreateRoomHandler] 房间创建结果: roomId={data.RoomId}, name={data.Name}");

            // 3) 统一回复（成功）
            MessageRouter.Reply(
                transport, senderId, env,
                data,
                ok: true);

            return true;
        }
        catch (System.OperationCanceledException)
        {
            Debug.LogWarning($"[CreateRoomHandler] 创建房间请求被取消: clientId={senderId}");
            MessageRouter.Reply(
                transport, senderId, env,
                new ErrObj { Code = "Cancelled", Msg = "请求被取消" },
                ok: false);
            return false;
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[CreateRoomHandler] 创建房间失败: clientId={senderId}, error={ex.Message}");
            // 统一错误回复（避免把内部异常细节透传）
            MessageRouter.Reply(
                transport, senderId, env,
                new ErrObj { Code = "InternalError", Msg = ex.Message },
                ok: false);
            return true;
        }
    }
}
