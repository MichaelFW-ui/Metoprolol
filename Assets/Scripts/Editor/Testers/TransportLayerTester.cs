#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Networking.Protocol;
using Debug = UnityEngine.Debug;

/// <summary>
/// 独立验证 WebSocketTransport（Watson 版）的连通性：
/// 1) 启动一对传输实例（Server/Client）。
/// 2) 验证事件 C→S 与 S→C 流程。
/// 3) 验证请求/响应 C→S→C 流程。
/// 说明：已移除 HttpListener 与 ClientWebSocket 的反射检查与 URLACL 权限检测。
/// </summary>
public static class TransportLayerTester
{
    private const string ClientToServerRoute = "/tester/transport/event";
    private const string ServerToClientRoute = "/tester/transport/event-back";
    private const string RequestRoute        = "/tester/transport/request";
    private const int    TestPort            = 17777;

    private static bool isRunning;

    [MenuItem("Tools/Mahjong/传输层联通测试")]
    public static void RunTransportLayerTest()
    {
        if (isRunning)
        {
            Debug.LogWarning("传输层联通测试已在运行中");
            return;
        }

        isRunning = true;
        _ = RunAsync();
    }

    private static async Task RunAsync()
    {
        Debug.Log("===== 🚚 WebSocketTransport 测试开始 =====");
        var server      = new WebSocketTransport();
        var client      = new WebSocketTransport();
        var cts         = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var serverState = new ServerState();
        var clientState = new ClientState();

        try
        {
            // 注册回调
            server.RegisterHandler((senderId, json) => serverState.HandleAsync(server, senderId, json));
            client.RegisterHandler((_, json)          => clientState.HandleAsync(json));

            var port = TestPort;

            // 启动服务器（Watson 版无需 URLACL 权限检测）
            server.StartServer(port);
            Debug.Log($"🔌 服务器监听地址: ws://127.0.0.1:{port}/ （WatsonWebsocket 无 path 限制）");

            // 启动客户端（path 无意义，保留根形式即可）
            client.StartClient($"ws://localhost:{port}");
            Debug.Log($"🔌 客户端开始连接 ws://localhost:{port}");

            // 等待客户端拿到服务器分配的 ClientId（同时也意味着连接与握手成功）
            if (!await WaitUntilAsync(() => GetAssignedClientId(client) > 0, TimeSpan.FromSeconds(5), cts.Token))
            {
                Debug.LogError("❌ 客户端未收到服务器分配的 ClientId（连接/握手失败）");
                return;
            }

            // 事件：Client → Server
            SendFromClient(client, CreateEvent(ClientToServerRoute, "ping-from-client"));
            var serverEvent = await WaitForTaskAsync(serverState.EventTask, TimeSpan.FromSeconds(3), "❌ 服务器未收到客户端事件", cts.Token);
            if (serverEvent != "ping-from-client")
            {
                Debug.LogError($"❌ 服务器事件载荷不匹配: {serverEvent}");
                return;
            }

            if (serverState.LastClientId <= 0)
            {
                Debug.LogError("❌ 服务器未记录有效的客户端ID");
                return;
            }

            // 事件：Server → Client
            SendFromServer(server, serverState.LastClientId, CreateEvent(ServerToClientRoute, "pong-from-server"));
            var clientEvent = await WaitForTaskAsync(clientState.EventTask, TimeSpan.FromSeconds(3), "❌ 客户端未收到服务器事件", cts.Token);
            if (clientEvent != "pong-from-server")
            {
                Debug.LogError($"❌ 客户端事件载荷不匹配: {clientEvent}");
                return;
            }

            // 请求：Client → Server → Client
            var requestEnv = CreateRequest(RequestRoute, "request-from-client");
            clientState.TrackPendingRequest(requestEnv.RequestId);
            SendFromClient(client, requestEnv);

            var serverRequest = await WaitForTaskAsync(serverState.RequestTask, TimeSpan.FromSeconds(3), "❌ 服务器未收到客户端请求", cts.Token);
            if (serverRequest != "request-from-client")
            {
                Debug.LogError($"❌ 服务器请求载荷不匹配: {serverRequest}");
                return;
            }

            var clientResp = await WaitForTaskAsync(clientState.ResponseTask, TimeSpan.FromSeconds(3), "❌ 客户端未收到请求响应", cts.Token);
            if (clientResp != "resp-1")
            {
                Debug.LogError($"❌ 客户端响应载荷不匹配: {clientResp}");
                return;
            }

            Debug.Log("===== ✅ WebSocketTransport 测试通过 =====");
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ 传输层测试异常: {ex.Message}");
        }
        finally
        {
            try { await client.DisposeAsync(); } catch (Exception disposeEx) { Debug.LogWarning($"客户端释放异常: {disposeEx.Message}"); }
            try { await server.DisposeAsync(); } catch (Exception disposeEx) { Debug.LogWarning($"服务器释放异常: {disposeEx.Message}"); }
            cts.Cancel();
            cts.Dispose();
            isRunning = false;
        }
    }

    // —— 发送工具
    private static void SendFromClient(WebSocketTransport client, Envelope env)
        => client.SendToServer(JsonConvert.SerializeObject(env));

    private static void SendFromServer(WebSocketTransport server, int clientId, Envelope env)
        => server.Send(clientId, JsonConvert.SerializeObject(env));

    // —— 构造消息
    private static Envelope CreateEvent(string route, string payload) => new Envelope
    {
        Ver = 1,
        Type = MsgType.Event,
        Route = route,
        Ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
        Payload = payload
    };

    private static Envelope CreateRequest(string route, string payload) => new Envelope
    {
        Ver = 1,
        Type = MsgType.Request,
        Route = route,
        RequestId = Guid.NewGuid().ToString("N"),
        Ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
        Payload = payload
    };

    private static Envelope CreateResponse(Envelope req, string payload, bool ok = true) => new Envelope
    {
        Ver = req.Ver,
        Type = MsgType.Response,
        Route = req.Route,
        RequestId = req.RequestId,
        Ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
        Ok = ok,
        Payload = payload,
        Err = ok ? null : new ErrObj { Code = "Error", Msg = payload }
    };

    // —— 等待工具
    private static async Task<bool> WaitUntilAsync(Func<bool> predicate, TimeSpan timeout, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed < timeout)
        {
            if (predicate()) return true;
            if (ct.IsCancellationRequested) return false;
            await Task.Delay(50);
        }
        return predicate();
    }

    private static async Task<string> WaitForTaskAsync(Task<string> task, TimeSpan timeout, string error, CancellationToken ct)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var delayTask = Task.Delay(timeout, linked.Token);
        var completed = await Task.WhenAny(task, delayTask);
        if (completed == task)
        {
            linked.Cancel();
            return await task;
        }
        throw new TimeoutException(error);
    }

    // —— JSON payload 提取
    private static string ExtractPayload(object payload)
    {
        return payload switch
        {
            null      => string.Empty,
            JValue jv => jv.ToString(),
            JToken jt => jt.ToString(Formatting.None),
            _         => payload.ToString() ?? string.Empty
        };
    }

    // —— 通过反射读取 _localClientId（保持你的老接口）
    private static int GetAssignedClientId(WebSocketTransport transport)
    {
        var field = typeof(WebSocketTransport).GetField("_localClientId", BindingFlags.NonPublic | BindingFlags.Instance);
        var value = field?.GetValue(transport);
        if (value is int id) return id;
        var nullable = value as int?;
        if (nullable.HasValue) return nullable.Value;
        return -1;
    }

    // —— 内部状态机
    private sealed class ServerState
    {
        private readonly TaskCompletionSource<string> eventTcs   = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<string> requestTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int LastClientId { get; private set; }
        public Task<string> EventTask   => eventTcs.Task;
        public Task<string> RequestTask => requestTcs.Task;

        public Task HandleAsync(WebSocketTransport transport, int senderId, string json)
        {
            try
            {
                var env = JsonConvert.DeserializeObject<Envelope>(json);
                if (env == null) return Task.CompletedTask;

                var payload   = ExtractPayload(env.Payload);
                LastClientId  = senderId;

                if (env.Type == MsgType.Event && env.Route == ClientToServerRoute)
                {
                    eventTcs.TrySetResult(payload);
                }
                else if (env.Type == MsgType.Request && env.Route == RequestRoute)
                {
                    requestTcs.TrySetResult(payload);
                    var response = CreateResponse(env, "resp-1");
                    transport.Send(senderId, JsonConvert.SerializeObject(response));
                }
            }
            catch (Exception ex)
            {
                eventTcs.TrySetException(ex);
                requestTcs.TrySetException(ex);
            }

            return Task.CompletedTask;
        }
    }

    private sealed class ClientState
    {
        private readonly TaskCompletionSource<string> eventTcs    = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<string> responseTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private string pendingRequestId = string.Empty;

        public Task<string> EventTask    => eventTcs.Task;
        public Task<string> ResponseTask => responseTcs.Task;

        public void TrackPendingRequest(string requestId) => pendingRequestId = requestId;

        public Task HandleAsync(string json)
        {
            try
            {
                var env = JsonConvert.DeserializeObject<Envelope>(json);
                if (env == null) return Task.CompletedTask;

                var payload = ExtractPayload(env.Payload);
                if (env.Type == MsgType.Event && env.Route == ServerToClientRoute)
                {
                    eventTcs.TrySetResult(payload);
                }
                else if (env.Type == MsgType.Response && env.Route == RequestRoute)
                {
                    if (!string.IsNullOrEmpty(pendingRequestId) &&
                        !string.Equals(env.RequestId, pendingRequestId, StringComparison.Ordinal))
                    {
                        responseTcs.TrySetResult($"unexpected-request:{env.RequestId}");
                    }
                    else
                    {
                        responseTcs.TrySetResult(payload);
                        pendingRequestId = string.Empty;
                    }
                }
            }
            catch (Exception ex)
            {
                eventTcs.TrySetException(ex);
                responseTcs.TrySetException(ex);
            }

            return Task.CompletedTask;
        }
    }
}
#endif
