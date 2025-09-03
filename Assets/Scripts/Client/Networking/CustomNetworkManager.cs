// ✅ 文件：CustomNetworkManager.cs
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

public class CustomNetworkManager : MonoBehaviour
{
    public static CustomNetworkManager Instance;
[SerializeField] private GameObject bridgePrefab;
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    private void Start()
{
    DontDestroyOnLoad(gameObject); // 保持这个管理器
    if (NetworkManager.Singleton.IsServer || NetworkManager.Singleton.IsHost)
    {
        if (FindFirstObjectByType<NetworkBridge>() == null)
        {
            GameObject obj = Instantiate(bridgePrefab);
            obj.GetComponent<NetworkObject>().Spawn(); // ✅ 关键：注册网络对象
        }
    }
}

    public void StartClient(string ip, ushort port)
    {
        var transport = (UnityTransport)NetworkManager.Singleton.NetworkConfig.NetworkTransport;
        transport.SetConnectionData(ip, port);
        NetworkManager.Singleton.StartClient();
    }

    public void StartServer(ushort port = 7777)
    {
        var transport = (UnityTransport)NetworkManager.Singleton.NetworkConfig.NetworkTransport;
        transport.SetConnectionData("0.0.0.0", port);
        NetworkManager.Singleton.StartServer();
    }
}