using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Networking.Protocol;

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

            // 2) 调业务（回到 Facade/ServerCore 查询/创建）
            var data = await facade.CreateRoomAsync(
                new RoomCreateReq { Name = roomName, Settings = settings }, ownerClientId: senderId, ct);

            ServerLog.Room($"创建请求 client={senderId} room={data.RoomId} name={data.Name}");

            // 3) 统一回复（成功）
            MessageRouter.Reply(
                transport, senderId, env,
                data,
                ok: true);

            return true;
        }
        catch (System.OperationCanceledException)
        {
            ServerLog.Warn("房间", $"创建请求取消 client={senderId}");
            MessageRouter.Reply(
                transport, senderId, env,
                new ErrObj { Code = "Cancelled", Msg = "请求被取消" },
                ok: false);
            return false;
        }
        catch (System.Exception ex)
        {
            ServerLog.Error("房间", $"创建请求失败 client={senderId} {ServerLog.ExceptionSummary(ex)}");
            // 统一错误回复（避免把内部异常细节透传）
            MessageRouter.Reply(
                transport, senderId, env,
                new ErrObj { Code = "InternalError", Msg = ex.Message },
                ok: false);
            return true;
        }
    }
}
