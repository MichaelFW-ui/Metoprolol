using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

public sealed class WebSocketTransport : INetworkTransport, IAsyncDisposable
{
    // 服务器侧：clientId -> socket
    private readonly ConcurrentDictionary<int, WebSocket> _clients = new();

    // 服务器侧：clientId -> 最近活跃时间（任意业务消息 / PONG / PING 都算活跃）
    private readonly ConcurrentDictionary<int, DateTime> _lastSeen = new();

    // 客户端侧socket（连接到服务器）
    private ClientWebSocket _client;

    // 客户端与服务器最近活跃时间（客户端本地）
    private DateTime _clientLastSeen = DateTime.MinValue;

    // 服务器 HttpListener
    private HttpListener _listener;
    private Task _acceptLoopTask;
    private int _nextId = 14;                 // 服务器给新连接分配的ID（1,2,3,...）

    // 客户端保存服务器分配的本地ID（仅用于上层业务，网络收发不依赖它）
    private int? _localClientId;

    // 取消与回调
    private CancellationTokenSource _cts;
    private TransportMessageHandler _messageHandler;
    private Action<int> _disconnectHandler;

    // 心跳配置与任务
    private static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(5);   // 无活跃多久后尝试发PING
    private static readonly TimeSpan HeartbeatTimeout  = TimeSpan.FromSeconds(18);  // 判定掉线阈值（建议 >= 3×Interval）
    private Task _serverHeartbeatTask;
    private Task _clientHeartbeatTask;

    // ============ 对外：注册回调 ============
    public void RegisterHandler(TransportMessageHandler handler) => _messageHandler = handler;
    public void RegisterDisconnectHandler(Action<int> handler) => _disconnectHandler = handler;

    // ============ 对外：启动 ============
    public void StartServer(int port)
    {
        EnsureCts();
        FireAndForget(StartServerAsync(port, "localhost"), OnFaulted);
    }

    public void StartClient(string uri)
    {
        EnsureCts();
        FireAndForget(StartClientAsync(uri, _cts.Token), OnFaulted);
    }

    // ============ 对外：发送 ============
    // 服务器：发给某个 clientId；客户端模式下忽略 clientId（不做任何事）
    public void Send(int clientId, string message)
    {
        var ct = _cts?.Token ?? CancellationToken.None;

        // 客户端模式：这里 Send 是给指定客户端的，不适用（避免误用）
        if (_client is { State: WebSocketState.Open })
            return;

        if (_clients.TryGetValue(clientId, out var ws) && ws.State == WebSocketState.Open)
        {
            var bytes = Encoding.UTF8.GetBytes(message);
            FireAndForget(ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, ct), OnFaulted);
        }
    }

    // 客户端：发给服务器
    public void SendToServer(string message)
    {
        if (!(_client is { State: WebSocketState.Open })) return;
        var ct = _cts?.Token ?? CancellationToken.None;
        var bytes = Encoding.UTF8.GetBytes(message);
        FireAndForget(_client.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, ct), OnFaulted);
    }

    // 服务器：发给一组客户端
    public void BroadcastList(List<int> clientIds, string message)
    {
        var ct = _cts?.Token ?? CancellationToken.None;
        var bytes = Encoding.UTF8.GetBytes(message);
        foreach (var id in clientIds)
        {
            if (_clients.TryGetValue(id, out var ws) && ws.State == WebSocketState.Open)
            {
                FireAndForget(ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, ct), OnFaulted);
            }
        }
    }

    // 服务器：广播给所有客户端
    public void Broadcast(string message)
    {
        var ct = _cts?.Token ?? CancellationToken.None;
        var bytes = Encoding.UTF8.GetBytes(message);
        foreach (var kv in _clients)
        {
            var ws = kv.Value;
            if (ws.State == WebSocketState.Open)
            {
                FireAndForget(ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, ct), OnFaulted);
            }
        }
    }

    // ============ 内部：服务端实现 ============
    private async Task StartServerAsync(int port, string host)
    {
        if (_listener != null) throw new InvalidOperationException("Server already started.");
        _listener = new HttpListener();
        _listener.Prefixes.Add($"http://{host}:{port}/"); // 如需对外：改成 "+"，注意系统权限
        _listener.Start();
        _acceptLoopTask = AcceptLoopAsync(_cts.Token);

        // 启动服务器心跳循环
        _serverHeartbeatTask = ServerHeartbeatLoopAsync(_cts.Token);

        await Task.CompletedTask;
    }

    private async Task AcceptLoopAsync(CancellationToken ct)
    {
        while (_listener != null && _listener.IsListening && !ct.IsCancellationRequested)
        {
            HttpListenerContext ctx = null;
            try
            {
                ctx = await _listener.GetContextAsync();
            }
            catch (HttpListenerException) { break; }
            catch (ObjectDisposedException) { break; }
            catch (Exception) when (ct.IsCancellationRequested) { break; }

            if (ctx == null) continue;

            if (!ctx.Request.IsWebSocketRequest)
            {
                ctx.Response.StatusCode = 400;
                try { ctx.Response.Close(); } catch { }
                continue;
            }

            try
            {
                // 注意：有的框架有 keepAliveInterval 重载，这里使用最通用的重载避免编译差异
                var wsCtx = await ctx.AcceptWebSocketAsync(null);
                int id = Interlocked.Increment(ref _nextId); // 1,2,3...
                var socket = wsCtx.WebSocket;
                _clients[id] = socket;

                // 初始化活跃时间
                _lastSeen[id] = DateTime.UtcNow;

                // 握手：分配ID
                var hello = Encoding.UTF8.GetBytes($"SYS:ASSIGN_ID:{id}");
                await socket.SendAsync(new ArraySegment<byte>(hello), WebSocketMessageType.Text, true, ct);

                // 后台收消息
                FireAndForget(ReceiveLoopAsync(id, socket, ct), OnFaulted);
            }
            catch (Exception ex)
            {
                ctx.Response.StatusCode = 500;
                try
                {
                    var payload = Encoding.UTF8.GetBytes(ex.Message);
                    await ctx.Response.OutputStream.WriteAsync(payload, 0, payload.Length);
                }
                catch { }
                try { ctx.Response.Close(); } catch { }
            }
        }
    }

    // ============ 内部：客户端实现 ============
    private async Task StartClientAsync(string uri, CancellationToken ct)
    {
        if (_client != null) throw new InvalidOperationException("Client already started.");
        _client = new ClientWebSocket();

        // 底层 KeepAlive（WS Ping），作为兜底
        _client.Options.KeepAliveInterval = TimeSpan.FromSeconds(20);

        await _client.ConnectAsync(new Uri(uri), ct);

        _clientLastSeen = DateTime.UtcNow;

        // 客户端收消息（id=0 只表示“这条 ReceiveLoop 是客户端侧”）
        FireAndForget(ReceiveLoopAsync(0, _client, ct), OnFaulted);

        // 启动客户端心跳循环
        _clientHeartbeatTask = ClientHeartbeatLoopAsync(ct);
    }

    // ============ 公共：接收循环（客户端/服务器共用） ============
    private async Task ReceiveLoopAsync(int id, WebSocket socket, CancellationToken ct)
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
                        await CloseAndNotifyAsync(id, socket);
                        return;
                    }

                    if (result.Count > 0) ms.Write(buffer, 0, result.Count);
                } while (!result.EndOfMessage);

                var msg = Encoding.UTF8.GetString(ms.GetBuffer(), 0, (int)ms.Length);

                // 系统握手：客户端拿到服务器分配的ID
                if (msg.StartsWith("SYS:ASSIGN_ID:", StringComparison.Ordinal))
                {
                    if (int.TryParse(msg.Substring("SYS:ASSIGN_ID:".Length), out var assigned))
                        _localClientId = assigned;
                    // 收到系统消息也算活跃
                    TouchAlive(id);
                    continue;
                }

                // === 心跳控制帧处理 ===
                if (msg == "SYS:PING")
                {
                    // 收到对端PING，立即回PONG
                    var pong = Encoding.UTF8.GetBytes("SYS:PONG");
                    await socket.SendAsync(new ArraySegment<byte>(pong), WebSocketMessageType.Text, true, ct);
                    TouchAlive(id);
                    continue;
                }
                if (msg == "SYS:PONG")
                {
                    // 收到PONG，刷新活跃
                    TouchAlive(id);
                    continue;
                }

                // 业务消息：刷新活跃时间
                TouchAlive(id);

                // 上层回调：服务器收到的 senderId = 对方客户端ID；客户端收到的 senderId = 0（来自服务器）
                _messageHandler?.Invoke(id, msg);
            }
        }
        catch (OperationCanceledException) { /* shutting down */ }
        catch (WebSocketException) { await CloseAndNotifyAsync(id, socket); }
        catch (Exception) { await CloseAndNotifyAsync(id, socket); }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private void TouchAlive(int id)
    {
        var now = DateTime.UtcNow;
        if (id == 0)
        {
            // 客户端侧：与服务器的活跃
            _clientLastSeen = now;
        }
        else
        {
            // 服务器侧：记录对应客户端活跃
            _lastSeen[id] = now;
        }
    }

    // ============ 心跳循环 ============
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

                    if (ws.State != WebSocketState.Open) continue;

                    var seen = _lastSeen.TryGetValue(id, out var t) ? t : DateTime.MinValue;

                    // 超时裁决
                    if (now - seen > HeartbeatTimeout)
                    {
                        FireAndForget(CloseAndNotifyAsync(id, ws), OnFaulted);
                        continue;
                    }

                    // 节流：仅在一段时间无活跃时才发PING
                    if (now - seen >= HeartbeatInterval)
                    {
                        var ping = Encoding.UTF8.GetBytes("SYS:PING");
                        FireAndForget(ws.SendAsync(new ArraySegment<byte>(ping),
                                                   WebSocketMessageType.Text, true, ct), OnFaulted);
                    }
                }

                await Task.Delay(TimeSpan.FromMilliseconds(500), ct);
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

                    // 超时裁决
                    if (now - _clientLastSeen > HeartbeatTimeout)
                    {
                        try
                        {
                            await _client.CloseAsync(WebSocketCloseStatus.NormalClosure, "heartbeat timeout", CancellationToken.None);
                        }
                        catch { /* ignore */ }

                        _disconnectHandler?.Invoke(0);
                        break;
                    }

                    // 节流：无活跃超 Interval 才发 PING
                    if (now - _clientLastSeen >= HeartbeatInterval)
                    {
                        var ping = Encoding.UTF8.GetBytes("SYS:PING");
                        FireAndForget(_client.SendAsync(new ArraySegment<byte>(ping),
                                                        WebSocketMessageType.Text, true, ct), OnFaulted);
                    }
                }

                await Task.Delay(TimeSpan.FromMilliseconds(500), ct);
            }
        }
        catch (OperationCanceledException) { }
    }

    private async Task CloseAndNotifyAsync(int id, WebSocket socket)
    {
        try
        {
            if (socket.State == WebSocketState.Open)
                await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, string.Empty, CancellationToken.None);
        }
        catch { /* ignore */ }

        if (id != 0)
        {
            _clients.TryRemove(id, out _);
            _lastSeen.TryRemove(id, out _);
        }
        _disconnectHandler?.Invoke(id);
    }

    // ============ 清理 ============
    public async ValueTask DisposeAsync()
    {
        _cts?.Cancel();

        // 关客户端
        if (_client != null)
        {
            try { await _client.CloseAsync(WebSocketCloseStatus.NormalClosure, "dispose", CancellationToken.None); } catch { }
            _client.Dispose();
            _client = null;
        }

        // 关服务器
        if (_listener != null)
        {
            try { _listener.Stop(); } catch { }
            try { _listener.Close(); } catch { }
            _listener = null;
            if (_acceptLoopTask != null)
            {
                try { await _acceptLoopTask; } catch { }
                _acceptLoopTask = null;
            }
        }

        foreach (var kv in _clients)
        {
            try { await kv.Value.CloseAsync(WebSocketCloseStatus.NormalClosure, "dispose", CancellationToken.None); } catch { }
        }
        _clients.Clear();
        _lastSeen.Clear();

        // 等待心跳循环退出
        if (_serverHeartbeatTask != null)
        {
            try { await _serverHeartbeatTask; } catch { }
            _serverHeartbeatTask = null;
        }
        if (_clientHeartbeatTask != null)
        {
            try { await _clientHeartbeatTask; } catch { }
            _clientHeartbeatTask = null;
        }

        _cts?.Dispose();
        _cts = null;
    }

    // ============ 小工具 ============
    private void EnsureCts() => _cts ??= new CancellationTokenSource();

    private static void FireAndForget(Task task, Action<Exception> onFaulted)
    {
        task.ContinueWith(t =>
        {
            if (t.Exception != null) onFaulted?.Invoke(t.Exception.Flatten());
        }, TaskContinuationOptions.OnlyOnFaulted);
    }

    private static void OnFaulted(Exception ex)
    {
        // TODO: 替换成你的日志系统
        Console.Error.WriteLine("[WebSocketTransport] " + ex);
    }
}
