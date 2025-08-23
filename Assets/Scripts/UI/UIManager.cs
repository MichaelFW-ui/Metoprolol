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
    }
}
