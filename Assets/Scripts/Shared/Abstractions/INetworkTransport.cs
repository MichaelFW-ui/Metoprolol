using System;

public delegate void TransportMessageHandler(int clientId, string message);

public interface INetworkTransport
{
    void StartServer(int port);
    void StartClient(string uri);
    void Send(int clientId, string message);
    void Broadcast(string message);
    void RegisterHandler(TransportMessageHandler handler);
    void RegisterDisconnectHandler(Action<int> handler);
}
