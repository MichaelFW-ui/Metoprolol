using UnityEngine;
using System;
using System.Collections.Generic;

public class InGameUIScreen : MonoBehaviour
{
    public static InGameUIScreen Instance;

    void Awake()
    {
        Instance = this;
    }
}
