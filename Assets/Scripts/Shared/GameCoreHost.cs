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
            GameObject bridgeGo = new GameObject("ServerTransportHost");
            var bridge = bridgeGo.AddComponent<ServerTransportHost>();

            GameObject go = new GameObject("ServerCore");
            serverCore = go.AddComponent<ServerGameCore>();
            facade.BindServerCore(serverCore);
            bridge.BindFacade(facade);
#else
            GameObject facadeGo = new GameObject("ClientNetworkFacade");
            facadeGo.AddComponent<ClientNetworkFacade>();
            GameObject bridgeGo = new GameObject("ClientTransportHost");
            var bridge = bridgeGo.AddComponent<ClientTransportHost>();

            GameObject go = new GameObject("ClientCore");
            clientCore = go.AddComponent<ClientGameCore>();
            ClientNetworkFacade.Instance.BindClientCore(clientCore);
            bridge.BindFacade(ClientNetworkFacade.Instance);
#endif

#if !UNITY_SERVER
            // 创建客户端消息处理模块
            // new GameObject("ClientInGame").AddComponent<ClientInGame>();

#endif
        }
        else
        {
            Destroy(gameObject); // 保证单例
        }
    }


    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
static void ForceRunInBackground()
{
    Application.runInBackground = true;
    Debug.Log($"Application.runInBackground forcibly set to {Application.runInBackground}");
}

}
