using System;
using System.Collections.Generic;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

public class WebSocketTransport : INetworkTransport
{
    private readonly Dictionary<int, WebSocket> _clients = new();
    private ClientWebSocket _client;
    private HttpListener _listener;
    private int _nextId = 1;
    private TransportMessageHandler _messageHandler;
    private Action<int> _disconnectHandler;

    public async void StartServer(int port)
    {
        _listener = new HttpListener();
        _listener.Prefixes.Add($"http://*:{port}/");
        _listener.Start();
        _ = AcceptLoop();
    }

    private async Task AcceptLoop()
    {
        while (_listener != null && _listener.IsListening)
        {
            var ctx = await _listener.GetContextAsync();
            if (ctx.Request.IsWebSocketRequest)
            {
                var wsCtx = await ctx.AcceptWebSocketAsync(null);
                int id = _nextId++;
                _clients[id] = wsCtx.WebSocket;
                _ = ReceiveLoop(id, wsCtx.WebSocket);
            }
            else
            {
                ctx.Response.StatusCode = 400;
                ctx.Response.Close();
            }
        }
    }

    public async void StartClient(string uri)
    {
        _client = new ClientWebSocket();
        await _client.ConnectAsync(new Uri(uri), CancellationToken.None);
        _ = ReceiveLoop(0, _client);
    }

    private async Task ReceiveLoop(int id, WebSocket socket)
    {
        var buffer = new byte[4096];
        while (socket.State == WebSocketState.Open)
        {
            var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, string.Empty, CancellationToken.None);
                if (_clients.ContainsKey(id))
                {
                    _clients.Remove(id);
                }
                _disconnectHandler?.Invoke(id);
            }
            else
            {
                var msg = Encoding.UTF8.GetString(buffer, 0, result.Count);
                _messageHandler?.Invoke(id, msg);
            }
        }
    }

    public async void Send(int clientId, string message)
    {
        var bytes = Encoding.UTF8.GetBytes(message);
        if (_client != null && _client.State == WebSocketState.Open)
        {
            await _client.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
        }
        else if (_clients.TryGetValue(clientId, out var ws))
        {
            await ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
        }
    }

    public async void Broadcast(string message)
    {
        var bytes = Encoding.UTF8.GetBytes(message);
        foreach (var ws in _clients.Values)
        {
            if (ws.State == WebSocketState.Open)
            {
                await ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
            }
        }
    }

    public void RegisterHandler(TransportMessageHandler handler)
    {
        _messageHandler = handler;
    }

    public void RegisterDisconnectHandler(Action<int> handler)
    {
        _disconnectHandler = handler;
    }
}
