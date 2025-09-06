using UnityEngine;
using System;
using System.Collections.Generic;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;
    private LobbyUIManager lobbyUIManager;
    private InGameUIManager inGameUIManager;

    private LoginUIManager loginUIManager;


    void Awake()
    {
        Instance = this;

        loginUIManager = FindFirstObjectByType<LoginUIManager>();
        lobbyUIManager = FindFirstObjectByType<LobbyUIManager>();
        inGameUIManager = FindFirstObjectByType<InGameUIManager>();

        GameEvents.GameStateChanged += OnGameStateChanged;

        // 初始显示登录界面，隐藏其他
        if (loginUIManager != null) loginUIManager.Show();
        if (lobbyUIManager != null) lobbyUIManager.gameObject.SetActive(false);
        if (inGameUIManager != null) inGameUIManager.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        GameEvents.GameStateChanged -= OnGameStateChanged;
    }

    private void OnGameStateChanged(ClientGameState state)
    {
        switch (state)
        {
            case ClientGameState.InLobby:
                if (loginUIManager != null) loginUIManager.Hide();
                if (lobbyUIManager != null) lobbyUIManager.gameObject.SetActive(true);
                break;
            case ClientGameState.InGame:
                if (loginUIManager != null) loginUIManager.Hide();
                if (lobbyUIManager != null) lobbyUIManager.gameObject.SetActive(false);
                if (inGameUIManager != null) inGameUIManager.gameObject.SetActive(true);
                break;
            case ClientGameState.InLogin:
            default:
                if (loginUIManager != null) loginUIManager.Show();
                if (lobbyUIManager != null) lobbyUIManager.gameObject.SetActive(false);
                if (inGameUIManager != null) inGameUIManager.gameObject.SetActive(false);
                break;
        }
    }
}
