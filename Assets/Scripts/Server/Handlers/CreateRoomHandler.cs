using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Networking.Protocol;

public sealed class CreateRoomHandler : IMessageHandler
{
    private readonly ServerNetworkFacade facade;
    private readonly WebSocketTransport transport;

    // 只保留一个构造函数，注入 facade 和 transport
    public CreateRoomHandler(ServerNetworkFacade facade, WebSocketTransport transport)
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
            var mode = p.Value<string>("mode") ?? "normal";

            // 2) 调业务（回到 Facade/ServerCore 查询/创建）
            var data = await facade.CreateRoomAsync(
                new RoomCreateReq { Name = roomName, Settings = mode }, ownerClientId: senderId, ct);

            // 3) 统一回复（成功）
            MessageRouter.Reply(
                transport, senderId, env,
                new ResultDto<CreateRoomResp>(true, data, null),
                ok: true);

            return true;
        }
        catch (System.OperationCanceledException)
        {
            MessageRouter.Reply(
                transport, senderId, env,
                new ResultDto<CreateRoomResp>(false, null, new ErrObj("Cancelled", "请求被取消")),
                ok: false);
            return false;
        }
        catch (System.Exception ex)
        {
            // 统一错误回复（避免把内部异常细节透传）
            MessageRouter.Reply(
                transport, senderId, env,
                new ResultDto<CreateRoomResp>(false, null, new ErrObj("InternalError", ex.Message)),
                ok: false);
            return true;
        }
    }
}
