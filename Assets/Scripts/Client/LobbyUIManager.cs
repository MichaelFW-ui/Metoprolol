using UnityEngine;
using System;
using System.Collections.Generic;

public class LobbyUIManager : MonoBehaviour
{
    public static LobbyUIManager Instance;

    public event Action OnReadyButtonClicked;
    public event Action OnStartButtonClicked;

    void Awake()
    {
        Instance = this;
    }
}
