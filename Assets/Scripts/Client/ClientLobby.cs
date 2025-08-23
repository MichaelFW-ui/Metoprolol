
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
public class ClientLobby : MonoBehaviour
{
    private UIManager uiManager;  // UI 控制器
                                  // private ServerLobby serverLobby;  // 服务器 Lobby 处理
    private LobbyUIManager lobbyUIManager;  // Lobby UI 管理器
    private InGameUIManager inGameUIManager;  // 游戏 UI 管理器
    private MonoBehaviour currentUIManager;  // 当前活动的 UI 管理器

    void Start()
    {
        // 获取服务器 Lobby 组件（如果是网络环境中运行，可以通过网络连接来初始化）
        // serverLobby = FindObjectOfType<ServerLobby>(); // 通过查找来获取，实际使用中可以通过其他方式注入
        uiManager = FindAnyObjectByType<UIManager>(); // 获取 UI 控制器


        lobbyUIManager = FindFirstObjectByType<LobbyUIManager>();
        inGameUIManager = FindFirstObjectByType<InGameUIManager>();

        if (lobbyUIManager != null)
        {
            lobbyUIManager.OnReadyButtonClicked += OnReadyButtonClicked;
            lobbyUIManager.OnStartButtonClicked += OnStartButtonClicked;
        }
        // uiManager.OnReadyButtonClicked += OnReadyButtonClicked;
        // uiManager.OnStartButtonClicked += OnStartButtonClicked;
    }

    // 玩家点击“准备”按钮后
    private void OnReadyButtonClicked()
    {
        // serverLobby.PlayerReady();  // 通知服务器玩家已经准备好
    }

    // 玩家点击“开始”按钮后
    private void OnStartButtonClicked()
    {
        // serverLobby.StartGame();  // 通知服务器开始游戏
    }

    // 当服务器状态改变时，更新 UI
    public void UpdateLobbyUI(string message)
    {
        // uiManager.UpdateLobbyStatus(message);
    }

    /// <summary>
    /// 判断 LobbyMessage 是否由本模块处理
    /// </summary>
    public bool CanHandle(LobbyMessage msg)
    {
        switch (msg.Type)
        {
            case LobbyMessage.ServerToClient.RoomCreated:
            case LobbyMessage.ServerToClient.RoomJoined:
            case LobbyMessage.ServerToClient.PlayerStatusUpdate:
            case LobbyMessage.ServerToClient.GameStarted:
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// 处理大厅相关的消息
    /// </summary>
    public void Handle(LobbyMessage msg)
    {
        Debug.Log($"[Lobby] {msg.Type}");
        // 具体的大厅消息处理逻辑尚未实现
    }
}
