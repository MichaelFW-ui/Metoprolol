using System;
using UnityEngine;

public class TransportSmokeTest : MonoBehaviour
{
    private WebSocketTransport _t;

    void Start()
    {
        _t = new WebSocketTransport();
        _t.RegisterHandler((senderId, json) =>
        {
            Debug.Log($"[Smoke] recv from {senderId}: {json}");
            // 服务器回声
            if (senderId > 0 )
                _t.Send(senderId, "{\"echo\":\"ok\"}");
        });
        _t.RegisterDisconnectHandler(id => Debug.LogWarning($"[Smoke] disconnect id={id}"));

        // 在同一台机器上做两端测试：
        // A. 先开一个“服务器实例”（见第2步），只保留服务器这行；
        // B. 在另一个“客户端实例”，只保留客户端这行。
        // 为了能一套脚本同时跑，把下面两行留着，用注释控制。
        // _t.StartServer(7777);
        // _t.StartClient("127.0.0.1:7777");
    }

    void OnGUI()
    {
        if (GUILayout.Button("Client -> Server: hello"))
            _t.SendToServer("{\"msg\":\"hello\"}");
    }
}
