using UnityEngine;
using System;
using System.Collections.Generic;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;
    private LobbyUIManager lobbyUIManager;
    private InGameUIManager inGameUIManager;

    void Awake()
    {
        Instance = this;

        lobbyUIManager = FindFirstObjectByType<LobbyUIManager>();
        inGameUIManager = FindFirstObjectByType<InGameUIManager>();

    }
}
