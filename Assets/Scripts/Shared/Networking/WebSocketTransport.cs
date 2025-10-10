using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets; // 仅用于 Client 侧（如需）；Fleck 服务端不依赖它
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Fleck;

public sealed class WebSocketTransport : INetworkTransport, IAsyncDisposable
{
    // —— 服务端（Fleck）：clientId <-> IWebSocketConnection
    private readonly ConcurrentDictionary<int, IWebSocketConnection> _clients = new();
    private readonly ConcurrentDictionary<IWebSocketConnection, int> _connToId = new();

    // 活跃时间
    private readonly ConcurrentDictionary<int, DateTime> _lastSeen = new();

    // 客户端（如果你要让本进程也作为客户端连别的服务器，可保留；仅服务端场景可删）
    private ClientWebSocket _client;
    private DateTime _clientLastSeen = DateTime.MinValue;

    // Fleck 服务器
    private WebSocketServer _server;
    private int _nextId = 14;

    // 业务用：客户端收到的服务器分配ID
    private int? _localClientId;

    // 回调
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

    // ========= 启动服务器（Fleck） =========
    public void StartServer(int port)
    {
        EnsureCts();
        if (_server != null) throw new InvalidOperationException("Server already started.");

        // Fleck 支持 ws://0.0.0.0:port 或 ws://127.0.0.1:port
        _server = new WebSocketServer($"ws://127.0.0.1:{port}");
        // 如需对外访问可用 ws://0.0.0.0:{port}，注意防火墙端口
        _server.ListenerSocket.NoDelay = true;
        // _server.ListenerSocket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);


        _server.Start(socket =>
        {
            socket.OnOpen = () =>
            {
                int id = Interlocked.Increment(ref _nextId);
                _clients[id] = socket;
                _connToId[socket] = id;
                _lastSeen[id] = DateTime.UtcNow;

                // 分配业务ID
                socket.Send($"SYS:ASSIGN_ID:{id}");
                Debug.Log($"[WebSocketTransport] ClientConnected -> id={id}");
            };

            socket.OnClose = () =>
            {
                if (_connToId.TryGetValue(socket, out var id))
                {
                    _clients.TryRemove(id, out _);
                    _connToId.TryRemove(socket, out _);
                    _lastSeen.TryRemove(id, out _);
                    _disconnectHandler?.Invoke(id);
                    Debug.LogWarning($"[WebSocketTransport] ClientDisconnected id={id}");
                }
            };

            socket.OnError = (ex) =>
            {
                Debug.LogError($"[WebSocketTransport] Server socket error: {ex}");
            };

            socket.OnMessage = (msg) =>
            {
                if (!_connToId.TryGetValue(socket, out var senderId)) senderId = -1;

                if (msg == "SYS:PING")
                {
                    socket.Send("SYS:PONG");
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
        });

        _serverHeartbeatTask = ServerHeartbeatLoopAsync(_cts.Token);
        Debug.Log($"[WebSocketTransport] Fleck server listening ws://127.0.0.1:{port}/");
    }

    // ========= 启动客户端（如需；你现有客户端已可用） =========
    public void StartClient(string uri)
    {
        EnsureCts();
        if (_client != null) throw new InvalidOperationException("Client already started.");
        _client = new ClientWebSocket();
        _client.Options.Proxy = null;
        _client.Options.KeepAliveInterval = TimeSpan.FromSeconds(20);

        FireAndForget(StartClientAsync(uri, _cts.Token), OnFaulted);
    }

    private async Task StartClientAsync(string uri, CancellationToken ct)
    {
        await _client.ConnectAsync(new Uri(uri), ct);
        _clientLastSeen = DateTime.UtcNow;
        FireAndForget(ReceiveLoopAsync(0, _client, ct), OnFaulted);
        _clientHeartbeatTask = ClientHeartbeatLoopAsync(ct);
    }

    // ========= 发送 =========
    public void Send(int clientId, string message)
    {
        // 客户端模式下此 API 无意义
        if (_client is { State: WebSocketState.Open }) return;

        if (_clients.TryGetValue(clientId, out var ws) && ws.IsAvailable)
        {
            ws.Send(message);
        }
    }

    public void SendToServer(string message)
    {
        if (!(_client is { State: WebSocketState.Open })) return;
        var bytes = Encoding.UTF8.GetBytes(message);
        FireAndForget(_client.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, _cts.Token), OnFaulted);
    }

    public void BroadcastList(List<int> clientIds, string message)
    {
        Debug.Assert(clientIds.Count > 0);
        foreach (var id in clientIds)
        {
            if (_clients.TryGetValue(id, out var ws) && ws.IsAvailable)
                ws.Send(message);
        }
    }

    public void Broadcast(string message)
    {
        foreach (var kv in _clients)
        {
            var ws = kv.Value;
            if (ws.IsAvailable) ws.Send(message);
        }
    }

    // ========= 客户端接收循环（沿用你原来的） =========
    private async Task ReceiveLoopAsync(int id, ClientWebSocket socket, CancellationToken ct)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(8192);
        try
        {
            while (socket.State == WebSocketState.Open && !ct.IsCancellationRequested)
            {
                using var ms = new MemoryStream();
                WebSocketReceiveResult result;
                do
                {
                    result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        try { await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, string.Empty, CancellationToken.None); } catch { }
                        _disconnectHandler?.Invoke(0);
                        return;
                    }
                    if (result.Count > 0) ms.Write(buffer, 0, result.Count);
                } while (!result.EndOfMessage);

                var msg = Encoding.UTF8.GetString(ms.GetBuffer(), 0, (int)ms.Length);

                if (msg.StartsWith("SYS:ASSIGN_ID:", StringComparison.Ordinal))
                {
                    if (int.TryParse(msg.Substring("SYS:ASSIGN_ID:".Length), out var assigned))
                        _localClientId = assigned;
                    TouchAlive(0);
                    continue;
                }
                if (msg == "SYS:PING") { await socket.SendAsync(Encoding.UTF8.GetBytes("SYS:PONG"), WebSocketMessageType.Text, true, ct); TouchAlive(0); continue; }
                if (msg == "SYS:PONG") { TouchAlive(0); continue; }

                TouchAlive(0);
                _messageHandler?.Invoke(0, msg);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception) { _disconnectHandler?.Invoke(0); }
        finally { ArrayPool<byte>.Shared.Return(buffer); }
    }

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
            while (!ct.IsCancellationRequested)
            {
                var now = DateTime.UtcNow;

                foreach (var kv in _clients)
                {
                    int id = kv.Key;
                    var ws = kv.Value;
                    if (!ws.IsAvailable) continue;

                    var seen = _lastSeen.TryGetValue(id, out var t) ? t : DateTime.MinValue;

                    if (now - seen > HeartbeatTimeout)
                    {
                        try { ws.Close(); } catch { }
                        _clients.TryRemove(id, out _);
                        _connToId.TryRemove(ws, out _);
                        _lastSeen.TryRemove(id, out _);
                        _disconnectHandler?.Invoke(id);
                        continue;
                    }

                    if (now - seen >= HeartbeatInterval)
                    {
                        if (ws.IsAvailable) ws.Send("SYS:PING");
                    }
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
                if (_client is { State: WebSocketState.Open })
                {
                    var now = DateTime.UtcNow;
                    if (now - _clientLastSeen > HeartbeatTimeout)
                    {
                        try { await _client.CloseAsync(WebSocketCloseStatus.NormalClosure, "timeout", CancellationToken.None); } catch { }
                        _disconnectHandler?.Invoke(0);
                        break;
                    }
                    if (now - _clientLastSeen >= HeartbeatInterval)
                    {
                        var ping = Encoding.UTF8.GetBytes("SYS:PING");
                        FireAndForget(_client.SendAsync(new ArraySegment<byte>(ping), WebSocketMessageType.Text, true, ct), OnFaulted);
                    }
                }
                await Task.Delay(500, ct);
            }
        }
        catch (OperationCanceledException) { }
    }

    public async ValueTask DisposeAsync()
    {
        _cts?.Cancel();

        // 客户端
        if (_client != null)
        {
            try { await _client.CloseAsync(WebSocketCloseStatus.NormalClosure, "dispose", CancellationToken.None); } catch { }
            _client.Dispose();
            _client = null;
        }

        // 服务器
        if (_server != null)
        {
            try { _server.Dispose(); } catch { }
            _server = null;
        }

        _clients.Clear();
        _connToId.Clear();
        _lastSeen.Clear();

        if (_serverHeartbeatTask != null) { try { await _serverHeartbeatTask; } catch { } _serverHeartbeatTask = null; }
        if (_clientHeartbeatTask != null) { try { await _clientHeartbeatTask; } catch { } _clientHeartbeatTask = null; }

        _cts?.Dispose();
        _cts = null;
    }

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
