using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using WatsonWebsocket;

public sealed class WebSocketTransport : INetworkTransport, IAsyncDisposable
{
    // —— 服务器侧：id <-> Guid（v4 起不再使用 IpPort）
    private readonly ConcurrentDictionary<int, Guid> _idToClient = new();
    private readonly ConcurrentDictionary<Guid, int> _clientToId = new();

    // 服务器侧：clientId -> 最近活跃时间
    private readonly ConcurrentDictionary<int, DateTime> _lastSeen = new();

    // 客户端侧
    private WatsonWsClient _client;
    private DateTime _clientLastSeen = DateTime.MinValue;

    // 服务器侧
    private WatsonWsServer _server;
    private int _nextId = 14;

    // 仅用于上层业务显示
    private int? _localClientId;

    // 取消与回调
    private CancellationTokenSource _cts;
    private TransportMessageHandler _messageHandler;
    private Action<int> _disconnectHandler;

    // 心跳
    private static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan HeartbeatTimeout  = TimeSpan.FromSeconds(18);
    private Task _serverHeartbeatTask;
    private Task _clientHeartbeatTask;

    public void RegisterHandler(TransportMessageHandler handler) => _messageHandler = handler;
    public void RegisterDisconnectHandler(Action<int> handler) => _disconnectHandler = handler;

    // ========= 启动：服务器 =========
    public void StartServer(int port)
    {
        EnsureCts();
        if (_server != null) throw new InvalidOperationException("Server already started.");

        _server = new WatsonWsServer("localhost", port, false);

        _server.ClientConnected += (s, e) =>
        {
            int id = Interlocked.Increment(ref _nextId);
            var guid = e.Client.Guid;

            _idToClient[id] = guid;
            _clientToId[guid] = id;
            _lastSeen[id] = DateTime.UtcNow;

            // 分配业务ID
            var hello = Encoding.UTF8.GetBytes($"SYS:ASSIGN_ID:{id}");
            _server.SendAsync(guid, hello);

            Debug.Log($"[WebSocketTransport] ClientConnected {e.Client} -> id={id}");
        };

        _server.ClientDisconnected += (s, e) =>
        {
            var guid = e.Client.Guid;
            if (_clientToId.TryRemove(guid, out var id))
            {
                _idToClient.TryRemove(id, out _);
                _lastSeen.TryRemove(id, out _);
                _disconnectHandler?.Invoke(id);
                Debug.LogWarning($"[WebSocketTransport] ClientDisconnected id={id} ({e.Client})");
            }
            else
            {
                _disconnectHandler?.Invoke(-1);
                Debug.LogWarning($"[WebSocketTransport] ClientDisconnected unknown ({e.Client})");
            }
        };

        _server.MessageReceived += async (s, e) =>
        {
            var guid = e.Client.Guid;
            var msg = Encoding.UTF8.GetString(e.Data);
            int senderId = _clientToId.TryGetValue(guid, out var idTmp) ? idTmp : -1;

            if (msg == "SYS:PING")
            {
                await _server.SendAsync(guid, Encoding.UTF8.GetBytes("SYS:PONG"));
                TouchAlive(senderId);
                return;
            }
            if (msg == "SYS:PONG")
            {
                TouchAlive(senderId);
                return;
            }

            TouchAlive(senderId);
            _messageHandler?.Invoke(senderId, msg);
        };

        _server.Start();
        _serverHeartbeatTask = ServerHeartbeatLoopAsync(_cts.Token);
        Debug.Log($"[WebSocketTransport] Watson server listening ws://localhost:{port}/");
    }

    // ========= 启动：客户端 =========
    public void StartClient(string uri)
    {
        EnsureCts();
        if (_client != null) throw new InvalidOperationException("Client already started.");

        var u = new Uri(uri);
        var host = string.IsNullOrEmpty(u.Host) ? "localhost" : u.Host;
        var port = u.IsDefaultPort ? 80 : u.Port;
        var useSsl = string.Equals(u.Scheme, "wss", StringComparison.OrdinalIgnoreCase);

        _client = new WatsonWsClient(host, port, useSsl);

        _client.ServerConnected += (s, e) =>
        {
            _clientLastSeen = DateTime.UtcNow;
            Debug.Log("[WebSocketTransport] Client connected to server");
        };

        _client.ServerDisconnected += (s, e) =>
        {
            _disconnectHandler?.Invoke(0);
            Debug.LogWarning("[WebSocketTransport] Client disconnected from server");
        };

        _client.MessageReceived += async (s, e) =>
        {
            var msg = Encoding.UTF8.GetString(e.Data);

            if (msg.StartsWith("SYS:ASSIGN_ID:", StringComparison.Ordinal))
            {
                if (int.TryParse(msg.Substring("SYS:ASSIGN_ID:".Length), out var assigned))
                {
                    _localClientId = assigned;
                    TouchAlive(0);
                }
                return;
            }

            if (msg == "SYS:PING")
            {
                await _client.SendAsync(Encoding.UTF8.GetBytes("SYS:PONG"));
                TouchAlive(0);
                return;
            }
            if (msg == "SYS:PONG")
            {
                TouchAlive(0);
                return;
            }

            TouchAlive(0);
            _messageHandler?.Invoke(0, msg);
        };

        _client.Start();
        _clientHeartbeatTask = ClientHeartbeatLoopAsync(_cts.Token);
    }

    // ========= 发送 =========
    public void Send(int clientId, string message)
    {
        if (_client != null && _client.Connected) return; // 客户端模式下忽略
        if (_server == null) return;

        if (_idToClient.TryGetValue(clientId, out var guid))
        {
            var bytes = Encoding.UTF8.GetBytes(message);
            FireAndForget(_server.SendAsync(guid, bytes), OnFaulted);
        }
    }

    public void SendToServer(string message)
    {
        if (!(_client != null && _client.Connected)) return;
        FireAndForget(_client.SendAsync(Encoding.UTF8.GetBytes(message)), OnFaulted);
    }

    public void BroadcastList(List<int> clientIds, string message)
    {
        if (_server == null) return;
        var bytes = Encoding.UTF8.GetBytes(message);
        foreach (var id in clientIds)
        {
            if (_idToClient.TryGetValue(id, out var guid))
                FireAndForget(_server.SendAsync(guid, bytes), OnFaulted);
        }
    }

    public void Broadcast(string message)
    {
        if (_server == null) return;
        var bytes = Encoding.UTF8.GetBytes(message);
        foreach (var kv in _idToClient)
            FireAndForget(_server.SendAsync(kv.Value, bytes), OnFaulted);
    }

    // ========= 心跳 =========
    private void TouchAlive(int id)
    {
        var now = DateTime.UtcNow;
        if (id == 0) _clientLastSeen = now;
        else if (id > 0) _lastSeen[id] = now;
    }

    private async Task ServerHeartbeatLoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested && _server != null)
            {
                var now = DateTime.UtcNow;

                foreach (var kv in _idToClient)
                {
                    int id = kv.Key;
                    var guid = kv.Value;
                    var seen = _lastSeen.TryGetValue(id, out var t) ? t : DateTime.MinValue;

                    if (now - seen > HeartbeatTimeout)
                    {
                        // 服务器主动断开该客户端
                        _server.DisconnectClient(guid);
                        _idToClient.TryRemove(id, out _);
                        _clientToId.TryRemove(guid, out _);
                        _lastSeen.TryRemove(id, out _);
                        _disconnectHandler?.Invoke(id);
                        continue;
                    }

                    if (now - seen >= HeartbeatInterval)
                        FireAndForget(_server.SendAsync(guid, Encoding.UTF8.GetBytes("SYS:PING")), OnFaulted);
                }

                await Task.Delay(500, ct);
            }
        }
        catch (OperationCanceledException) { }
    }

    private async Task ClientHeartbeatLoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                if (_client != null && _client.Connected)
                {
                    var now = DateTime.UtcNow;
                    if (now - _clientLastSeen > HeartbeatTimeout)
                    {
                        try { await _client.StopAsync(); } catch { }
                        _disconnectHandler?.Invoke(0);
                        break;
                    }

                    if (now - _clientLastSeen >= HeartbeatInterval)
                        FireAndForget(_client.SendAsync(Encoding.UTF8.GetBytes("SYS:PING")), OnFaulted);
                }

                await Task.Delay(500, ct);
            }
        }
        catch (OperationCanceledException) { }
    }

    // ========= 清理 =========
    public async ValueTask DisposeAsync()
    {
        _cts?.Cancel();

        if (_client != null)
        {
            try { await _client.StopAsync(); } catch { }
            _client.Dispose();
            _client = null;
        }

        if (_server != null)
        {
            try { _server.Stop(); } catch { }
            _server.Dispose();
            _server = null;
        }

        _idToClient.Clear();
        _clientToId.Clear();
        _lastSeen.Clear();

        if (_serverHeartbeatTask != null) { try { await _serverHeartbeatTask; } catch { } _serverHeartbeatTask = null; }
        if (_clientHeartbeatTask != null) { try { await _clientHeartbeatTask; } catch { } _clientHeartbeatTask = null; }

        _cts?.Dispose();
        _cts = null;
    }

    // ========= 小工具 =========
    private void EnsureCts() => _cts ??= new CancellationTokenSource();

    private static void FireAndForget(Task task, Action<Exception> onFaulted)
        => task.ContinueWith(t => { if (t.Exception != null) onFaulted?.Invoke(t.Exception.Flatten()); }, TaskContinuationOptions.OnlyOnFaulted);

    private static void OnFaulted(Exception ex)
    {
#if UNITY_2021_1_OR_NEWER || UNITY_EDITOR
        UnityEngine.Debug.LogError("[WebSocketTransport] " + ex);
#else
        Console.Error.WriteLine("[WebSocketTransport] " + ex);
#endif
    }
}
