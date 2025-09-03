using System;
using System.Collections.Generic;

#region 公共委托与接口

public delegate void TransportMessageHandler(int senderId, string message);

public interface INetworkTransport : IAsyncDisposable
{
    // 服务端 / 客户端启动（同步签名，实际后台Task）
    void StartServer(int port);
    void StartClient(string uri);

    // 发送
    void Send(int clientId, string message);              // 服务器 → 指定客户端
    void SendToServer(string message);                    // 客户端 → 服务器
    void BroadcastList(List<int> clientIds, string message);
    void Broadcast(string message);

    // 回调注册
    void RegisterHandler(TransportMessageHandler handler);
    void RegisterDisconnectHandler(Action<int> handler);
}

#endregion