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
            GameObject go = new GameObject("ServerCore");
            serverCore = go.AddComponent<ServerGameCore>();
            NetworkBridge.Instance.BindServerCore(serverCore);
            // serverCore = new ServerGameCore();
            // NetworkBridge.Instance.BindServerCore(serverCore);
#else
            GameObject go = new GameObject("ClientCore");
            clientCore = go.AddComponent<ClientGameCore>();
            NetworkBridge.Instance.BindClientCore(clientCore);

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
