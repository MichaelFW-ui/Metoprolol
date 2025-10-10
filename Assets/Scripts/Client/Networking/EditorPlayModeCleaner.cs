#if UNITY_EDITOR && !UNITY_SERVER
using UnityEditor;
using UnityEngine;
[InitializeOnLoad]
public static class EditorPlayModeCleaner
{
    static EditorPlayModeCleaner()
    {
        EditorApplication.playModeStateChanged += change =>
        {
            if (change == PlayModeStateChange.ExitingPlayMode)
            {
                Debug.Log("[EditorPlayModeCleaner] Closing client connections...");
                try
                {
                    ClientTransportHost.Instance?.ShutdownTransport();
                }
                catch { }
            }
        };
    }
}
#endif
