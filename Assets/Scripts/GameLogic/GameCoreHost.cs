using UnityEngine;
public class GameCoreHost : MonoBehaviour
{
    public static GameCoreHost Instance;
    public static bool IsServer =>
#if UNITY_SERVER
    true;
#else
    false;
#endif


#if UNITY_SERVER
    public ServerGameCore serverCore;
#else
    public ClientGameCore clientCore;
#endif

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

#if UNITY_SERVER
            GameObject facadeGo = new GameObject("NetworkFacade");
            var facade = facadeGo.AddComponent<NetworkFacade>();

            GameObject go = new GameObject("ServerCore");
            serverCore = go.AddComponent<ServerGameCore>();
            facade.BindServerCore(serverCore);
            NetworkBridge.Instance.BindServerHandler(facade);
#else
            GameObject facadeGo = new GameObject("NetworkFacade");
            facadeGo.AddComponent<NetworkFacade>();

            GameObject go = new GameObject("ClientCore");
            clientCore = go.AddComponent<ClientGameCore>();
            NetworkBridge.Instance.BindClientCore(clientCore);
#endif

#if !UNITY_SERVER
            // 创建客户端消息处理模块
            new GameObject("ClientLogin").AddComponent<ClientLogin>();
            new GameObject("ClientLobby").AddComponent<ClientLobby>();
            new GameObject("ClientInGame").AddComponent<ClientInGame>();

            // clientCore = new ClientGameCore();
            // NetworkBridge.Instance.BindClientCore(clientCore);
#endif
        }
        else
        {
            Destroy(gameObject); // 保证单例
        }
    }
}
