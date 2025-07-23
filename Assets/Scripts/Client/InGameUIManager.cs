using UnityEngine;
using System;
using System.Collections.Generic;

public class InGameUIManager : MonoBehaviour
{
    public static InGameUIManager Instance;

    void Awake()
    {
        Instance = this;
    }
}
