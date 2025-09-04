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

            gameObject.AddComponent<MainThreadDispatcher>();

#if UNITY_SERVER
            GameObject facadeGo = new GameObject("ServerNetworkFacade");
            var facade = facadeGo.AddComponent<ServerNetworkFacade>();
            GameObject bridgeGo = new GameObject("ServerNetworkBridge");
            var bridge = bridgeGo.AddComponent<ServerNetworkBridge>();

            GameObject go = new GameObject("ServerCore");
            serverCore = go.AddComponent<ServerGameCore>();
            facade.BindServerCore(serverCore);
            bridge.BindFacade(facade);
#else
            GameObject facadeGo = new GameObject("ClientNetworkFacade");
            var facade = facadeGo.AddComponent<ClientNetworkFacade>();
            GameObject bridgeGo = new GameObject("ClientNetworkBridge");
            var bridge = bridgeGo.AddComponent<ClientNetworkBridge>();

            GameObject go = new GameObject("ClientCore");
            clientCore = go.AddComponent<ClientGameCore>();
            facade.BindClientCore(clientCore);
            bridge.BindFacade(facade);
#endif

#if !UNITY_SERVER
            // 创建客户端消息处理模块
            new GameObject("ClientLogin").AddComponent<ClientLogin>();
            new GameObject("ClientLobby").AddComponent<ClientLobby>();
            new GameObject("ClientInGame").AddComponent<ClientInGame>();

#endif
        }
        else
        {
            Destroy(gameObject); // 保证单例
        }
    }
}
