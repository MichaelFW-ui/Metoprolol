using System;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>
/// 简易内存传输，将客户端与服务器的 Transport 直接互连。
/// </summary>
public sealed class MockNetworkTransport : INetworkTransport
{
    private TransportMessageHandler messageHandler;
    private Action<int> disconnectHandler;
    private MockNetworkTransport peer;
    private int assignedClientId = 1;

    private MockNetworkTransport() { }

    public static (MockNetworkTransport server, MockNetworkTransport client) CreatePair()
    {
        var server = new MockNetworkTransport();
        var client = new MockNetworkTransport();
        server.peer = client;
        client.peer = server;
        server.assignedClientId = 1;
        client.assignedClientId = 1;
        return (server, client);
    }

    public void RegisterHandler(TransportMessageHandler handler) => messageHandler = handler;

    public void RegisterDisconnectHandler(Action<int> handler) => disconnectHandler = handler;

    public void StartServer(int port)
    {
        // no-op for mock
    }

    public void StartClient(string uri)
    {
        // no handshake needed; assume连接已建立
    }

    public void Send(int clientId, string message)
    {
        UnityEngine.Debug.Log($"📤 MockTransport Send: clientId={clientId}, message.Length={message.Length}, message={message}");
        peer?.messageHandler?.Invoke(0, message);
    }

    public void SendToServer(string message)
    {
        UnityEngine.Debug.Log($"📤 MockTransport SendToServer: assignedClientId={peer?.assignedClientId ?? 1}, message.Length={message.Length}");
        peer?.messageHandler?.Invoke(peer?.assignedClientId ?? 1, message);
    }

    public void BroadcastList(List<int> clientIds, string message)
    {
        UnityEngine.Debug.Log($"📤 MockTransport BroadcastList: clientIds=[{string.Join(",", clientIds)}]");
        foreach (var id in clientIds)
            Send(id, message);
    }

    public void Broadcast(string message)
    {
        Send(assignedClientId, message);
    }

    public ValueTask DisposeAsync() => default;

    public void TriggerDisconnect(int clientId)
    {
        disconnectHandler?.Invoke(clientId);
        peer?.disconnectHandler?.Invoke(clientId);
    }
}
