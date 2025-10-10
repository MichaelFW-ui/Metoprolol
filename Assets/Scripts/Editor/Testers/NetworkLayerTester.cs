#if UNITY_EDITOR
#if !UNITY_SERVER
using UnityEditor;
using UnityEngine;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Linq;
using Networking.Protocol;

public static class NetworkLayerTester
{
    [MenuItem("Tools/Mahjong/网络层联通测试")]
    public static void RunNetworkLayerTest()
    {
        Debug.Log("===== 🕸️ 网络层联通测试开始 =====");

        var createdObjects = new List<GameObject>();
        Debug.Log("🔧 开始重置单例实例...");

        try
        {
            ResetSingleton(ref ClientNetworkFacade.Instance);
            ResetSingleton(ref ClientTransportHost.Instance);
            ResetSingleton(ref ServerNetworkFacade.Instance);
            ResetSingleton(ref ServerTransportHost.Instance);

            // 手动重置静态Instance字段
            ResetStaticInstance<ClientNetworkFacade>();
            ResetStaticInstance<ClientTransportHost>();
            ResetStaticInstance<ServerNetworkFacade>();
            ResetStaticInstance<ServerTransportHost>();

            var (serverTransport, clientTransport) = MockNetworkTransport.CreatePair();
            Debug.Log("🔧 Mock传输层创建完成");

            // ---- Server Setup ----
            var serverFacadeGO = new GameObject("MockServerFacade");
            createdObjects.Add(serverFacadeGO);
            var serverFacade = serverFacadeGO.AddComponent<ServerNetworkFacade>();
            ServerNetworkFacade.Instance = serverFacade;

            var serverHostGO = new GameObject("MockServerTransportHost");
            createdObjects.Add(serverHostGO);
            var serverHost = serverHostGO.AddComponent<ServerTransportHost>();
            ServerTransportHost.Instance = serverHost; // 手动设置静态实例
            serverHost.SetManualStartMode(true);
            serverHost.UseTransportForTesting(serverTransport);

            var mockServerCore = new MockServerGameCore();
            // 计算MD5密码以保持一致
            var passwordMD5 = string.Join("", System.Security.Cryptography.MD5.Create()
                .ComputeHash(System.Text.Encoding.UTF8.GetBytes("pwd"))
                .Select(b => b.ToString("x2")));
            mockServerCore.Auth.TryRegister("owner", passwordMD5);
            mockServerCore.Auth.TryRegister("Alice", passwordMD5);
            serverFacade.BindServerCore(mockServerCore);
            serverHost.BindFacade(serverFacade);
            serverHost.StartServerManually(7777);

            var serverRoomId = mockServerCore.Room.CreateRoom("owner");
            Debug.Log($"🔧 服务器设置完成，房间ID: {serverRoomId} (Alice将在登录后自动绑定)");

            // ---- Client Setup ----
            var clientFacadeGO = new GameObject("MockClientFacade");
            createdObjects.Add(clientFacadeGO);
            var clientFacade = clientFacadeGO.AddComponent<ClientNetworkFacade>();
            ClientNetworkFacade.Instance = clientFacade;

            var clientHostGO = new GameObject("MockClientTransportHost");
            createdObjects.Add(clientHostGO);
            var clientHost = clientHostGO.AddComponent<ClientTransportHost>();
            ClientTransportHost.Instance = clientHost; // 手动设置静态实例
            clientHost.SetManualStartMode(true);
            clientHost.UseTransportForTesting(clientTransport);

            var mockClientCore = new MockClientNetworkHandler();
            clientFacade.BindClientCore(mockClientCore);
            clientHost.BindFacade(clientFacade);
            clientHost.StartClientManually("mock://localhost");
            Debug.Log("🔧 客户端设置完成");

            // ---- 模拟登录过程 ----
            Debug.Log("🔐 开始模拟登录...");
            var api = clientHost.Api;
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));

            // 使用之前计算的MD5密码
            var loginReq = new LoginReq { PlayerId = "Alice", PasswordMD5 = passwordMD5 };
            var loginTask = api.RequestAsync<LoginReq, LoginResp>(
                RoutesDefs.Lobby.Login, loginReq, TimeSpan.FromSeconds(5), cts.Token);

            var loginTimeoutCount = 0;
            while (!loginTask.IsCompleted && !cts.Token.IsCancellationRequested)
            {
                System.Threading.Thread.Sleep(10);
                loginTimeoutCount++;
                if (loginTimeoutCount % 100 == 0)
                {
                    Debug.Log($"⏳ 等待登录响应... {loginTimeoutCount * 10}ms");
                }
            }

            if (cts.Token.IsCancellationRequested)
            {
                Debug.LogError("❌ 登录请求超时");
                return;
            }

            var (loginOk, loginResp, loginErr) = loginTask.Result;
            if (!loginOk || loginResp == null)
            {
                Debug.LogError($"❌ 登录失败: {loginErr?.Msg ?? "unknown"}");
                return;
            }

            Debug.Log($"✅ 登录成功: {loginResp.Ok}");

            // 等待MainThreadDispatcher处理登录后的回调任务
            Debug.Log("⏳ 等待MainThreadDispatcher处理登录回调...");
            var loginDispatcherWaitCount = 0;
            while (HasPendingMainThreadDispatcherTasks() && loginDispatcherWaitCount < 50) // 最多等待0.5秒
            {
                ProcessMainThreadDispatcherQueue();
                System.Threading.Thread.Sleep(10);
                loginDispatcherWaitCount++;
            }

            // ---- Simulate RoomJoin Request ----
            var joinReq = new RoomJoinReq { RoomId = serverRoomId };

            Debug.Log($"🚀 开始发送 RoomJoin 请求，房间ID: {serverRoomId}");

            // 使用异步等待而不是同步阻塞
            var requestTask = api.RequestAsync<RoomJoinReq, RoomJoinResp>(
                RoutesDefs.Lobby.RoomJoin, joinReq, TimeSpan.FromSeconds(10), cts.Token);

            // 等待任务完成，但不使用GetAwaiter().GetResult()
            var timeoutCount = 0;
            while (!requestTask.IsCompleted && !cts.Token.IsCancellationRequested)
            {
                System.Threading.Thread.Sleep(10);
                timeoutCount++;
                if (timeoutCount % 100 == 0) // 每秒输出一次
                {
                    Debug.Log($"⏳ 等待响应中... {timeoutCount * 10}ms");
                }
            }

            if (cts.Token.IsCancellationRequested)
            {
                Debug.LogError("❌ RoomJoin 请求超时");
                return;
            }

            var (ok, resp, err) = requestTask.Result;

            if (!ok || resp == null)
            {
                Debug.LogError($"❌ RoomJoin 请求失败: {err?.Msg ?? "unknown"}");
                return;
            }

            Debug.Log($"[Client] RoomJoin 成功，RoomId={resp.RoomId} Seat={resp.Seat}");

            // 等待MainThreadDispatcher处理所有待处理的任务
            Debug.Log("⏳ 等待MainThreadDispatcher处理回调任务...");
            var dispatcherWaitCount = 0;
            while (HasPendingMainThreadDispatcherTasks() && dispatcherWaitCount < 100) // 最多等待1秒
            {
                ProcessMainThreadDispatcherQueue();
                System.Threading.Thread.Sleep(10);
                dispatcherWaitCount++;
            }

            if (mockClientCore.Lobby.LastJoined is { } joined)
            {
                Debug.Log($"[Client] OnRoomJoined 捕获: player={joined.playerId} seat={joined.seat}");
            }
            else
            {
                Debug.LogWarning("⚠ 未收到 RoomJoined 事件");
            }

            Debug.Log("===== ✅ 网络层联通测试完成 =====");
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ 网络层测试异常: {ex.Message}\n{ex.StackTrace}");
        }
        finally
        {
            foreach (var go in createdObjects)
            {
                if (go != null)
                    UnityEngine.Object.DestroyImmediate(go);
            }

            ResetSingleton(ref ClientNetworkFacade.Instance);
            ResetSingleton(ref ClientTransportHost.Instance);
            ResetSingleton(ref ServerNetworkFacade.Instance);
            ResetSingleton(ref ServerTransportHost.Instance);

            // 手动重置静态Instance字段
            ResetStaticInstance<ClientNetworkFacade>();
            ResetStaticInstance<ClientTransportHost>();
            ResetStaticInstance<ServerNetworkFacade>();
            ResetStaticInstance<ServerTransportHost>();
        }
    }

    private static void ResetSingleton<T>(ref T instance) where T : UnityEngine.Object
    {
        if (instance == null) return;
        if (instance is MonoBehaviour behaviour)
        {
            if (behaviour != null)
                UnityEngine.Object.DestroyImmediate(behaviour.gameObject);
        }
        instance = null;
    }

    private static void ResetStaticInstance<T>() where T : MonoBehaviour
    {
        var type = typeof(T);
        var field = type.GetField("Instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
        if (field != null)
        {
            field.SetValue(null, null);
        }
    }

    private static void ProcessMainThreadDispatcherQueue()
    {
        // 通过反射获取MainThreadDispatcher的私有队列并处理其中的任务
        var dispatcherType = typeof(MainThreadDispatcher);
        var queueField = dispatcherType.GetField("_queue",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

        if (queueField?.GetValue(null) is System.Collections.Concurrent.ConcurrentQueue<System.Action> queue)
        {
            var processedCount = 0;
            while (queue.TryDequeue(out var action))
            {
                try
                {
                    action();
                    processedCount++;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"MainThreadDispatcher任务执行异常: {ex.Message}");
                }
            }

            if (processedCount > 0)
            {
                Debug.Log($"🔄 手动处理了 {processedCount} 个MainThreadDispatcher任务");
            }
        }
    }

    private static bool HasPendingMainThreadDispatcherTasks()
    {
        var dispatcherType = typeof(MainThreadDispatcher);
        var queueField = dispatcherType.GetField("_queue",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

        if (queueField?.GetValue(null) is System.Collections.Concurrent.ConcurrentQueue<System.Action> queue)
        {
            return !queue.IsEmpty;
        }

        return false;
    }
}
#endif
#endif