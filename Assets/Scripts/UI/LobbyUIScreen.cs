using UnityEngine;
using System;
using System.Collections.Generic;

public class LobbyUIScreen : MonoBehaviour
{
    public static LobbyUIScreen Instance;

    public event Action OnReadyButtonClicked;
    public event Action OnStartButtonClicked;

    void Awake()
    {
        Instance = this;
    }
}
