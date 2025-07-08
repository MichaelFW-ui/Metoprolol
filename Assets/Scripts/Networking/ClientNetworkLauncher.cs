using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

public class ClientNetworkLauncher : MonoBehaviour
{
    public string ServerIP = "xxx.xxx.xxx.xxx"; // 你自己的公网 IP
    public ushort Port = 7777; // 确保这个端口在服务器上开放

    void Start()
    {
        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        transport.SetConnectionData(ServerIP, Port);
        NetworkManager.Singleton.StartClient();  // 启动客户端
    }
}
