using Unity.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ClientGameCore
{
    private List<string> hand = new();
    private List<string> river = new();

    public ClientGameCore()
    {

    }
    public void OnMjaiEventsReceived(List<string> mjaiEvents)
    {
        foreach (var json in mjaiEvents)
        {
            Debug.Log($"[MJAI] {json}");
            // TODO: 解析 json，更新 UI/状态
        }
    }

    public void OnLobbyMessage(string json)
    {
        Debug.Log($"[Lobby] {json}");
        // TODO: 解析 lobby 控制指令，如 join_room / start_game 等
    }

    public void OnSyncTimerReceived(float timerLeft)
    {
        Debug.Log($"[SyncTimer] 剩余时间: {timerLeft}");
        // TODO: 更新UI计时器显示
    }

    public void OnHeartbeatReceived(long timestamp)
    {
        Debug.Log($"[Heartbeat] 时间戳: {timestamp}");
        // TODO: 处理心跳逻辑
    }
}