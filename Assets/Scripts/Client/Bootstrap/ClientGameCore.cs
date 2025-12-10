#if !UNITY_SERVER
using System.Collections;
using Unity.Collections;
using System.Collections.Generic;
using UnityEngine;
using Networking.Protocol;
using UnityEngine.SceneManagement;
using System;
using Unity.Mathematics;
using System.Threading.Tasks;

public enum ClientGameState
{
    InLogin,
    InLobby,
    InGame
}
public class ClientGameCore : MonoBehaviour, IClientNetworkHandler
{
    private const float HeartbeatInterval = 5f; // 心跳发送间隔(秒)
    private const float HeartbeatTimeout = 15f; // 心跳超时时间(秒)
    private float _lastHeartbeatTime;
    private Coroutine heartbeatCoroutine;

    private ClientTimerManager clientTimerManager;

    private ClientGameStatus status;
    private ClientGameState _state = ClientGameState.InLogin;
    public IAuthService Auth { get; private set; }
    public ILobbyService Lobby { get; private set; }
    public IMatchService Match { get; private set; }

    private IMatchService matchService;
    private ILobbyService lobbyService;

    void Awake()
    {
        status = new ClientGameStatus();
        Auth = new AuthCore(status);
        lobbyService = new LobbyCore(status);
        matchService = new MatchCore(status);
        Lobby = lobbyService;
        Match = matchService;

        var loginView = FindFirstObjectByType<LoginUIScreen>(FindObjectsInactive.Include);
        if (loginView != null)
        {
            loginView.SetAuthService(Auth);
        }
        else
        {
            // Debug.LogError("LoginUIScreen not found in scene!");
        }

        var lobbyView = FindFirstObjectByType<LobbyUIScreen>(FindObjectsInactive.Include);
        if (lobbyView != null)
        {
            lobbyService.BindView(lobbyView);
        }

        var inGameScreen = FindFirstObjectByType<InGameUIScreen>(FindObjectsInactive.Include);
        if (inGameScreen != null)
        {
            matchService.BindView(inGameScreen);
        }

        // Subscribe to login success to switch game state
        GameEvents.LoginSucceeded += OnLoginSucceeded;
        // TODO: HEARTBEAT
        // heartbeatCoroutine = StartCoroutine(HeartbeatRoutine());
        // lastHeartbeatTime = Time.time;
    }

    void Start()
    {

        // inGameHandler = FindFirstObjectByType<ClientInGame>();

    }
    public IAuthService GetAuth() => Auth;
    public ILobbyService GetLobby() => Lobby;
    public IMatchService GetMatch() => Match;

    public void OnMjaiBatchReceived(MjaiBatchDto batch)
    {
        if (batch == null)
            return;

        string expectedRoom = Lobby?.CurrentRoomId;
        string incomingRoom = batch.RoomId ?? string.Empty;

        if (!string.IsNullOrEmpty(expectedRoom) && !string.Equals(expectedRoom, incomingRoom, StringComparison.Ordinal))
        {
            Debug.LogWarning($"[ClientGameCore] 忽略来自其他房间的 Mjai 批次，当前房间={expectedRoom}，包内房间={incomingRoom}");
            return;
        }

        Match.OnMjaiBatchReceived(batch);
    }

    public void OnSyncTimerReceived(float timerLeft)
    {
        // inGameHandler?.HandleSyncTimer(timerLeft);
    }

    public void OnHeartbeatReceived(long timestamp)
    {
        Debug.Log($"[Heartbeat] 时间戳: {timestamp}");
        _lastHeartbeatTime = Time.time;
    }

    public void OnPlayerStatusReceived(PlayerStatusDto status)
    {
        Debug.Log($"Player {status.PlayerId} online={status.Online}");
    }

    public void OnGameStarted(string roomId, string gameId, IReadOnlyDictionary<string, int> playerInGameIds)
    {
        _state = ClientGameState.InGame;
        GameEvents.RaiseGameStateChanged(_state);
    }

    private IEnumerator HeartbeatRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(HeartbeatInterval);

            // 发送心跳到服务端
            ClientNetworkFacade.Instance.SendHeartbeat();

            // 检测服务端响应超时
            if (Time.time - _lastHeartbeatTime > HeartbeatTimeout)
            {
                Debug.LogError("[Heartbeat] 服务端心跳超时，连接可能已断开");
                // TODO: 执行重连或退出逻辑
            }
        }
    }

    private void OnDestroy()
    {
        GameEvents.LoginSucceeded -= OnLoginSucceeded;
        if (heartbeatCoroutine != null)
        {
            StopCoroutine(heartbeatCoroutine);
        }

        lobbyService?.BindView(null);
        matchService?.BindView(null);
    }

    public void Update()
    {
        // clientTimerManager.Update();
    }

    private void OnLoginSucceeded()
    {
        // Update internal state and broadcast to UI
        _state = ClientGameState.InLobby;
        GameEvents.RaiseGameStateChanged(_state);
    }

    // 被 Facade 在断线时调用：切回主界面等待重新登录
    public async Task OnTransportDisconnected()
    {
        try
        {
            if (heartbeatCoroutine != null)
            {
                StopCoroutine(heartbeatCoroutine);
                heartbeatCoroutine = null;
            }
        }
        catch { }
        await ClientTransportHost.Instance.ReconnectAsync();

        Debug.Log("[Network] Disconnected. Returning to login screen.");
        // 注意：请将 "Login" 替换为你的登录场景名称或索引
        // SceneManager.LoadScene("Login");
    }
}
#endif
