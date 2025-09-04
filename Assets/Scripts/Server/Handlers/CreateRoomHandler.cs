using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Networking.Protocol;

public sealed class CreateRoomHandler : IMessageHandler
{
    public IEnumerable<string> Routes => new[] { "lobby/room/create" };

    private readonly WebSocketTransport transport;

    public CreateRoomHandler(WebSocketTransport transport)
    {
        this.transport = transport;
    }

    public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
    {
        var p = (env.Payload as JObject) ?? new JObject();
        var roomName = p.Value<string>("name") ?? "Room";
        var mode = p.Value<string>("mode") ?? "normal";
        var roomId = System.Guid.NewGuid().ToString("N");

        var result = new { roomId, name = roomName, mode, ownerId = senderId };
        MessageRouter.Reply(transport, senderId, env, result, ok: true);
        return Task.FromResult(true);
    }
}

