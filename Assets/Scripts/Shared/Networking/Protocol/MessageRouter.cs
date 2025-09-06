using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.ComponentModel;

namespace Networking.Protocol
{
    public interface IMessageHandler
    {
        IEnumerable<string> Routes { get; }
        Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct);
    }

    public sealed class MessageRouter
    {
        private readonly Dictionary<string, List<IMessageHandler>> _handlers = new();
        private readonly object _handlersLock = new();
        private readonly ConcurrentDictionary<string, TaskCompletionSource<Envelope>> _pending = new();

        public void Register(IMessageHandler handler)
        {
            lock (_handlersLock)
            {
                foreach (var r in handler.Routes)
                {
                    if (!_handlers.TryGetValue(r, out var list))
                        _handlers[r] = list = new List<IMessageHandler>();
                    list.Add(handler);
                }
            }
        }

        public void ClearHandlers()
        {
            lock (_handlersLock)
            {
                _handlers.Clear();
            }
        }

        public Task<Envelope> SendRequestAsync(
            WebSocketTransport transport, string route, object payload,
            TimeSpan timeout, CancellationToken ct,
            bool toServer = true, int clientId = 0)
        {
            var req = new Envelope
            {
                Ver = 1,
                Type = MsgType.Request,
                Route = route,
                RequestId = Guid.NewGuid().ToString("N"),
                Ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Payload = payload is JToken jt ? jt : JToken.FromObject(payload)
            };

            var tcs = new TaskCompletionSource<Envelope>(TaskCreationOptions.RunContinuationsAsynchronously);
            _pending[req.RequestId] = tcs;

            var json = JsonConvert.SerializeObject(req);
            if (toServer) transport.SendToServer(json); else transport.Send(clientId, json);

            _ = Task.Run(async () =>
            {
                try { await Task.Delay(timeout, ct); } catch { }
                if (!tcs.Task.IsCompleted)
                {
                    _pending.TryRemove(req.RequestId, out _);
                    tcs.TrySetResult(new Envelope
                    {
                        Type = MsgType.Response,
                        Route = route,
                        RequestId = req.RequestId,
                        Ok = false,
                        Err = new ErrObj { Code = "Timeout", Msg = "Request timeout" }
                    });
                }
            }, ct);

            return tcs.Task;
        }

        public async Task OnRawMessageAsync(int senderId, string json, CancellationToken ct)
        {
            Envelope env;
            try
            {
                env = JsonConvert.DeserializeObject<Envelope>(json);
            }
            catch
            {
                // Drop non-conforming packets
                return;
            }
            List<IMessageHandler> hs;

            switch (env.Type)
            {
                case MsgType.Response:
                    TaskCompletionSource<Envelope> tcs = null;
                    if (!string.IsNullOrEmpty(env.RequestId))
                        _pending.TryRemove(env.RequestId, out tcs);

                    // NOTE: Response 应该一发一收，直接完成 pending 即可；
                    // 之前这里还会把 Response 也分发给注册的 handlers，可能造成语义混淆与重复处理。
                    // 根据当前设计，注释掉 Response 的 handler 分发逻辑，保留代码以便必要时快速恢复。
                    //
                    // lock (_handlersLock)
                    //     _handlers.TryGetValue(env.Route ?? string.Empty, out hs);
                    // if (hs != null)
                    // {
                    //     foreach (var h in hs.ToArray())
                    //     {
                    //         var handled = await h.HandleAsync(senderId, env, ct);
                    //         if (handled) break;
                    //     }
                    // }

                    tcs?.TrySetResult(env);
                    break;

                case MsgType.Request:
                case MsgType.Event:
                    lock (_handlersLock)
                        _handlers.TryGetValue(env.Route ?? string.Empty, out hs);

                    if (hs != null)
                    {
                        foreach (var h in hs.ToArray())
                        {
                            var handled = await h.HandleAsync(senderId, env, ct);
                            if (handled) break;
                        }
                    }
                    break;
            }

        }

        public static void Reply(WebSocketTransport transport, int targetId, Envelope req, object payloadOrErr, bool ok)
        {
            var resp = new Envelope
            {
                Ver = req.Ver,
                Type = MsgType.Response,
                Route = req.Route,
                RequestId = req.RequestId,
                Ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Ok = ok,
                Payload = ok ? (payloadOrErr is JToken jt ? jt : JToken.FromObject(payloadOrErr)) : null,
                Err = ok ? null : (payloadOrErr as ErrObj ?? new ErrObj { Code = "Error", Msg = payloadOrErr?.ToString() ?? string.Empty })
            };
            var json = JsonConvert.SerializeObject(resp);
            if (targetId == 0) transport.SendToServer(json); else transport.Send(targetId, json);
        }

        // ---- Helpers for Events (no request/response pairing) ----
        /// <summary>
        /// 内部工具：发送事件到服务器。
        /// 请通过 TransportHost/RouterClient 间接调用，避免业务层直接依赖底层路由细节。
        /// </summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void SendEventToServer(WebSocketTransport transport, string route, object payload)
        {
            var env = new Envelope
            {
                Ver = 1,
                Type = MsgType.Event,
                Route = route,
                Ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Payload = payload is JToken jt ? jt : JToken.FromObject(payload)
            };
            var json = JsonConvert.SerializeObject(env);
            transport.SendToServer(json);
        }

        /// <summary>
        /// 内部工具：服务器单播事件到指定客户端。
        /// 请通过 ServerTransportHost 间接调用。
        /// </summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void SendEventToClient(WebSocketTransport transport, int clientId, string route, object payload)
        {
            var env = new Envelope
            {
                Ver = 1,
                Type = MsgType.Event,
                Route = route,
                Ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Payload = payload is JToken jt ? jt : JToken.FromObject(payload)
            };
            var json = JsonConvert.SerializeObject(env);
            transport.Send(clientId, json);
        }

        /// <summary>
        /// 内部工具：服务器广播事件到所有客户端。
        /// 请通过 ServerTransportHost 间接调用。
        /// </summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void BroadcastEvent(WebSocketTransport transport, string route, object payload)
        {
            var env = new Envelope
            {
                Ver = 1,
                Type = MsgType.Event,
                Route = route,
                Ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Payload = payload is JToken jt ? jt : JToken.FromObject(payload)
            };
            var json = JsonConvert.SerializeObject(env);
            transport.Broadcast(json);
        }
    }
}
