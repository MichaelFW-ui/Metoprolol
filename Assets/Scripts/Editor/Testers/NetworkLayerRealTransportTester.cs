#if UNITY_EDITOR
#if !UNITY_SERVER
using UnityEditor;
using UnityEngine;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Networking.Protocol;

public static class NetworkLayerRealTransportTester
{
    private const int TestPort = 17877;
    private const string TestUri = "ws://127.0.0.1:17877/";

    private static bool isRunning;

    [MenuItem("Tools/Mahjong/网络层真实传输测试")]
    public static void RunNetworkLayerRealTransportTest()
    {
        if (isRunning)
        {
            Debug.LogWarning("网络层真实传输测试正在运行");
            return;
        }

        isRunning = true;
        _ = RunAsync();
    }

    private static async Task RunAsync()
    {
        Debug.Log("===== 🕸️ 网络层真实传输测试开始 =====");
        var createdObjects = new List<GameObject>();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));

        try
        {
            ResetSingleton(ref ClientNetworkFacade.Instance);
            ResetSingleton(ref ClientTransportHost.Instance);
            ResetSingleton(ref ServerNetworkFacade.Instance);
            ResetSingleton(ref ServerTransportHost.Instance);

            ResetStaticInstance<ClientNetworkFacade>();
            ResetStaticInstance<ClientTransportHost>();
            ResetStaticInstance<ServerNetworkFacade>();
            ResetStaticInstance<ServerTransportHost>();

            // ---- Server Setup ----
            var serverFacadeGO = new GameObject("RealServerFacade");
            createdObjects.Add(serverFacadeGO);
            var serverFacade = serverFacadeGO.AddComponent<ServerNetworkFacade>();
            ServerNetworkFacade.Instance = serverFacade;

            var serverHostGO = new GameObject("RealServerTransportHost");
            createdObjects.Add(serverHostGO);
            var serverHost = serverHostGO.AddComponent<ServerTransportHost>();
            ServerTransportHost.Instance = serverHost;
            serverHost.SetManualStartMode(true);
            serverHost.UseTransportForTesting(new WebSocketTransport());

            var mockServerCore = new MockServerGameCore();
            var passwordMd5 = ComputeMd5("pwd");
            mockServerCore.Auth.TryRegister("owner", passwordMd5);
            mockServerCore.Auth.TryRegister("Alice", passwordMd5);
            serverFacade.BindServerCore(mockServerCore);
            serverHost.BindFacade(serverFacade);
            serverHost.StartServerManually(TestPort);
            Debug.Log($"🔌 服务器监听: {TestUri}");

            var serverRoomId = mockServerCore.Room.CreateRoom("owner", MahjongSettings.CreateDefault());
            Debug.Log($"📦 已创建房间: {serverRoomId}");

            // ---- Client Setup ----
            var clientFacadeGO = new GameObject("RealClientFacade");
            createdObjects.Add(clientFacadeGO);
            var clientFacade = clientFacadeGO.AddComponent<ClientNetworkFacade>();
            ClientNetworkFacade.Instance = clientFacade;

            var clientHostGO = new GameObject("RealClientTransportHost");
            createdObjects.Add(clientHostGO);
            var clientHost = clientHostGO.AddComponent<ClientTransportHost>();
            ClientTransportHost.Instance = clientHost;
            clientHost.SetManualStartMode(true);
            clientHost.UseTransportForTesting(new WebSocketTransport());

            var mockClientCore = new MockClientNetworkHandler();
            clientFacade.BindClientCore(mockClientCore);
            clientHost.BindFacade(clientFacade);
            clientHost.StartClientManually(TestUri);
            Debug.Log($"🔌 客户端连接: {TestUri}");

            if (!await WaitClientAssignedAsync(clientHost, TimeSpan.FromSeconds(6), cts.Token))
            {
                Debug.LogError("❌ 客户端未在超时时间内获得服务器分配的 ClientId");
                return;
            }

            var api = clientHost.Api;
            if (api == null)
            {
                Debug.LogError("❌ RouterClient 未初始化");
                return;
            }

            Debug.Log("🔐 发送登录请求...");
            var loginReq = new LoginReq { PlayerId = "Alice", PasswordMD5 = passwordMd5 };
            var loginTask = api.RequestAsync<LoginReq, LoginResp>(RoutesDefs.Lobby.Login, loginReq, TimeSpan.FromSeconds(6), cts.Token);
            var loginOk = await WaitWithDispatcherAsync(loginTask, TimeSpan.FromSeconds(8), "登录请求超时", cts.Token);
            if (!loginOk.ok || loginOk.data == null)
            {
                Debug.LogError($"❌ 登录失败: {loginOk.err?.Msg ?? "unknown"}");
                return;
            }
            Debug.Log("✅ 登录成功");

            await DrainDispatcherAsync(TimeSpan.FromMilliseconds(500), cts.Token);

            Debug.Log("🚪 发送房间加入请求...");
            var joinReq = new RoomJoinReq { RoomId = serverRoomId };
            var joinTask = api.RequestAsync<RoomJoinReq, RoomJoinResp>(RoutesDefs.Lobby.RoomJoin, joinReq, TimeSpan.FromSeconds(10), cts.Token);
            var joinOk = await WaitWithDispatcherAsync(joinTask, TimeSpan.FromSeconds(12), "RoomJoin 请求超时", cts.Token);
            if (!joinOk.ok || joinOk.data == null)
            {
                Debug.LogError($"❌ RoomJoin 失败: {joinOk.err?.Msg ?? "unknown"}");
                return;
            }
            Debug.Log($"✅ RoomJoin 成功: seat={joinOk.data.Seat}");

            await DrainDispatcherAsync(TimeSpan.FromSeconds(1), cts.Token);

            if (mockClientCore.Lobby.LastJoined is { } joined)
            {
                Debug.Log($"🎉 收到 RoomJoined 事件: player={joined.playerId} seat={joined.seat}");
            }
            else
            {
                Debug.LogWarning("⚠ 未捕获 RoomJoined 事件");
            }

            Debug.Log("===== ✅ 网络层真实传输测试完成 =====");
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ 网络层真实传输测试异常: {ex.Message}\n{ex.StackTrace}");
        }
        finally
        {
            foreach (var go in createdObjects)
            {
                if (go != null)
                {
                    var host = go.GetComponent<ClientTransportHost>();
                    host?.ShutdownTransport();
                    var serverHost = go.GetComponent<ServerTransportHost>();
                    serverHost?.ShutdownTransport();
                    UnityEngine.Object.DestroyImmediate(go);
                }
            }

            ResetSingleton(ref ClientNetworkFacade.Instance);
            ResetSingleton(ref ClientTransportHost.Instance);
            ResetSingleton(ref ServerNetworkFacade.Instance);
            ResetSingleton(ref ServerTransportHost.Instance);

            ResetStaticInstance<ClientNetworkFacade>();
            ResetStaticInstance<ClientTransportHost>();
            ResetStaticInstance<ServerNetworkFacade>();
            ResetStaticInstance<ServerTransportHost>();

            isRunning = false;
        }
    }

    private static async Task<bool> WaitClientAssignedAsync(ClientTransportHost clientHost, TimeSpan timeout, CancellationToken ct)
    {
        var field = typeof(ClientTransportHost).GetField("transport", BindingFlags.NonPublic | BindingFlags.Instance);
        var start = DateTime.UtcNow;
        while (DateTime.UtcNow - start < timeout)
        {
            ct.ThrowIfCancellationRequested();
            ProcessMainThreadDispatcherQueue();
            if (field?.GetValue(clientHost) is WebSocketTransport ws)
            {
                if (GetAssignedClientId(ws) > 0)
                {
                    return true;
                }
            }
            await Task.Delay(50, ct);
        }
        return false;
    }

    private static Task<T> WaitWithDispatcherAsync<T>(Task<T> task, TimeSpan timeout, string error, CancellationToken ct)
    {
        return WaitWithDispatcherCoreAsync(task, timeout, error, ct);
    }

    private static async Task<T> WaitWithDispatcherCoreAsync<T>(Task<T> task, TimeSpan timeout, string error, CancellationToken ct)
    {
        var start = DateTime.UtcNow;
        while (!task.IsCompleted)
        {
            ct.ThrowIfCancellationRequested();
            if (DateTime.UtcNow - start > timeout)
            {
                throw new TimeoutException(error);
            }
            ProcessMainThreadDispatcherQueue();
            await Task.Delay(20, ct);
        }
        ProcessMainThreadDispatcherQueue();
        return await task;
    }

    private static async Task DrainDispatcherAsync(TimeSpan duration, CancellationToken ct)
    {
        var start = DateTime.UtcNow;
        while (DateTime.UtcNow - start < duration)
        {
            ProcessMainThreadDispatcherQueue();
            if (!HasPendingMainThreadDispatcherTasks())
            {
                break;
            }
            await Task.Delay(20, ct);
        }
    }

    private static string ComputeMd5(string input)
    {
        using var md5 = MD5.Create();
        var bytes = Encoding.UTF8.GetBytes(input ?? string.Empty);
        var hash = md5.ComputeHash(bytes);
        var sb = new StringBuilder(hash.Length * 2);
        foreach (var b in hash)
        {
            sb.Append(b.ToString("x2"));
        }
        return sb.ToString();
    }

    private static int GetAssignedClientId(WebSocketTransport transport)
    {
        var field = typeof(WebSocketTransport).GetField("_localClientId", BindingFlags.NonPublic | BindingFlags.Instance);
        var value = field?.GetValue(transport);
        if (value is int id)
        {
            return id;
        }
        if (value is int?)
        {
            var nullableValue = (int?)value;
            if (nullableValue.HasValue)
            {
                return nullableValue.Value;
            }
        }
        return -1;
    }

    private static void ResetSingleton<T>(ref T instance) where T : UnityEngine.Object
    {
        if (instance == null) return;
        if (instance is MonoBehaviour behaviour && behaviour != null)
        {
            behaviour.GetComponent<ClientTransportHost>()?.ShutdownTransport();
            behaviour.GetComponent<ServerTransportHost>()?.ShutdownTransport();
            UnityEngine.Object.DestroyImmediate(behaviour.gameObject);
        }
        instance = null;
    }

    private static void ResetStaticInstance<T>() where T : MonoBehaviour
    {
        var type = typeof(T);
        var field = type.GetField("Instance", BindingFlags.Public | BindingFlags.Static);
        field?.SetValue(null, null);
    }

    private static void ProcessMainThreadDispatcherQueue()
    {
        var dispatcherType = typeof(MainThreadDispatcher);
        var queueField = dispatcherType.GetField("_queue", BindingFlags.NonPublic | BindingFlags.Static);
        if (queueField?.GetValue(null) is System.Collections.Concurrent.ConcurrentQueue<Action> queue)
        {
            while (queue.TryDequeue(out var action))
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    Debug.LogError($"MainThreadDispatcher任务异常: {ex.Message}");
                }
            }
        }
    }

    private static bool HasPendingMainThreadDispatcherTasks()
    {
        var dispatcherType = typeof(MainThreadDispatcher);
        var queueField = dispatcherType.GetField("_queue", BindingFlags.NonPublic | BindingFlags.Static);
        if (queueField?.GetValue(null) is System.Collections.Concurrent.ConcurrentQueue<Action> queue)
        {
            return !queue.IsEmpty;
        }
        return false;
    }
}
#endif
#endif