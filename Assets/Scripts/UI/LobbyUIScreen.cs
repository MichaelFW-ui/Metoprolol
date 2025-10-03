using UnityEngine;
using System;
using System.Collections.Generic;
#if !UNITY_SERVER
public class LobbyUIScreen : MonoBehaviour, ILobbyView
{
    public static LobbyUIScreen Instance;

    public event Action OnReadyButtonClicked;
    public event Action OnStartButtonClicked;
    public event Action OnLeaveButtonClicked;
    public event Action<string> OnJoinRoomRequested;

    void Awake()
    {
        Instance = this;
    }

    void OnEnable()
    {
        GameCoreHost.Instance?.clientCore?.Lobby?.BindView(this);
    }

    void OnDisable()
    {

        GameCoreHost.Instance?.clientCore?.Lobby?.BindView(null);
    }

    public event Action ReadyButtonClicked
    {
        add { OnReadyButtonClicked += value; }
        remove { OnReadyButtonClicked -= value; }
    }

    public event Action LeaveButtonClicked
    {
        add { OnLeaveButtonClicked += value; }
        remove { OnLeaveButtonClicked -= value; }
    }

    public event Action CreateRoomClicked
    {
        add { OnStartButtonClicked += value; }
        remove { OnStartButtonClicked -= value; }
    }

    public event Action<string> JoinRoomRequested
    {
        add { OnJoinRoomRequested += value; }
        remove { OnJoinRoomRequested -= value; }
    }

    public void RenderPlayers(IReadOnlyList<LobbyPlayerInfo> players)
    {
        // TODO: 将 players 渲染到 UI; 当前仅输出日志辅助调试。
        if (players == null) return;
        foreach (var p in players)
        {
            UnityEngine.Debug.Log($"[LobbyUI] 玩家 {p.PlayerId} seat={p.Seat} ready={p.IsReady}");
        }
    }

    public void SetReadyState(bool isReady)
    {
        // 根据项目 UI 需求更新按钮/提示，这里暂留空实现。
    }

    public void ShowMessage(string message)
    {
        if (!string.IsNullOrEmpty(message))
            UnityEngine.Debug.Log($"[LobbyUI] {message}");
    }

    // 供按钮绑定
    public void RaiseReadyButton() => OnReadyButtonClicked?.Invoke();
    public void RaiseStartButton() => OnStartButtonClicked?.Invoke();
    public void RaiseLeaveButton() => OnLeaveButtonClicked?.Invoke();
    public void RaiseJoinButton(string roomId) => OnJoinRoomRequested?.Invoke(roomId);
}
#endif