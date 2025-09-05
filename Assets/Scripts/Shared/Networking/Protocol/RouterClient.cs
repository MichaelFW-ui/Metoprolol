using System;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace Networking.Protocol
{
    public sealed class RouterClient
    {
        private readonly WebSocketTransport transport;
        private readonly MessageRouter router;

        public RouterClient(WebSocketTransport t, MessageRouter r)
        {
            transport = t; router = r;
        }

        public async Task<(bool ok, TResp data, ErrObj err)>
            RequestAsync<TReq, TResp>(string route, TReq req, TimeSpan timeout, CancellationToken ct)
        {
            var env = await router.SendRequestAsync(transport, route, req, timeout, ct, toServer: true);
            if (env.Ok == true)
            {
                if (env.Payload is JObject jo)
                    return (true, jo.ToObject<TResp>(), null);
                var json = Newtonsoft.Json.JsonConvert.SerializeObject(env.Payload);
                return (true, Newtonsoft.Json.JsonConvert.DeserializeObject<TResp>(json), null);
            }
            return (false, default, env.Err);
        }

        // Fire-and-forget event publish to server
        public Task PublishAsync<TPayload>(string route, TPayload payload, CancellationToken ct = default)
        {
            MessageRouter.SendEventToServer(transport, route, payload);
            return Task.CompletedTask;
        }
    }
}
