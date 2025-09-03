using System.Collections.Generic;
using UnityEngine;

public class ClientInGame : MonoBehaviour
{
    public void HandleMjaiEvents(List<string> eventsJson)
    {
        foreach (var json in eventsJson)
        {
            Debug.Log($"[MJAI] {json}");
        }
    }

    public void HandleSyncTimer(float timerLeft)
    {
        Debug.Log($"[SyncTimer] 剩余时间: {timerLeft}");
    }
}
