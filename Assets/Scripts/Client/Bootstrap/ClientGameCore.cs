using System.Collections;
using Unity.Collections;
using System.Collections.Generic;
using UnityEngine;

enum ClientGameState
{
    InLogin,
    InLobby,
    InGame
}
public class ClientGameCore : MonoBehaviour, IClientNetworkHandler
{
    private const float HeartbeatInterval = 5f; // 心跳发送间隔(秒)
    private const float HeartbeatTimeout = 15f; // 心跳超时时间(秒)
    private float lastHeartbeatTime;
    private Coroutine heartbeatCoroutine;

    ClientGameState clientState;
    private PlayerState player;

    private UIManager uIManager;
    private ClientTimerManager clientTimerManager;

    private ClientLogin loginHandler;
    private ClientLobby lobbyHandler;
    private ClientInGame inGameHandler;

    OnlinePlayer me;    // 单纯记录登录信息
    OnlinePlayer[] friendsOnline; // 其他玩家信息

    PlayerRecord meRecord; // Record是玩家信息和所有历史记录。

    PlayerProfile meProfile; // Profile是从历史记录中计算出来的一位率、铳率等数据。
    public ClientGameCore()
    {
        // TODO: HEARTBEAT
        // heartbeatCoroutine = StartCoroutine(HeartbeatRoutine());
        // lastHeartbeatTime = Time.time;
    }

    void Start()
    {

        loginHandler = FindFirstObjectByType<ClientLogin>();
        lobbyHandler = FindFirstObjectByType<ClientLobby>();
        inGameHandler = FindFirstObjectByType<ClientInGame>();

    }
    public void OnMjaiEventsReceived(List<string> mjaiEvents)
    {
        inGameHandler?.HandleMjaiEvents(mjaiEvents);
    }

    public void OnLobbyMessage(string json)
    {
        Debug.Log($"[Lobby] {json}");
        var message = LobbyMessage.Parse(json);


        if (clientState == ClientGameState.InLogin && loginHandler != null && loginHandler.CanHandle(message))
        {
            loginHandler.Handle(message);
        }
        else if (clientState == ClientGameState.InLobby && lobbyHandler != null && lobbyHandler.CanHandle(message))
        {
            lobbyHandler.Handle(message);
        }
        else
        {
            Debug.LogWarning($"Unhandled lobby message type: {message.Type}");

        }
    }

    public void OnSyncTimerReceived(float timerLeft)
    {
        inGameHandler?.HandleSyncTimer(timerLeft);
    }

    public void OnHeartbeatReceived(long timestamp)
    {
        Debug.Log($"[Heartbeat] 时间戳: {timestamp}");
        lastHeartbeatTime = Time.time;
    }

    private IEnumerator HeartbeatRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(HeartbeatInterval);

            // 发送心跳到服务端
            ClientNetworkFacade.Instance.SendHeartbeat();

            // 检测服务端响应超时
            if (Time.time - lastHeartbeatTime > HeartbeatTimeout)
            {
                Debug.LogError("[Heartbeat] 服务端心跳超时，连接可能已断开");
                // TODO: 执行重连或退出逻辑
            }
        }
    }

    private void OnDestroy()
    {
        if (heartbeatCoroutine != null)
        {
            StopCoroutine(heartbeatCoroutine);
        }
    }

    public void Update()
    {
        // clientTimerManager.Update();
    }
}