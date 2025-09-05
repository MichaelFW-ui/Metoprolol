using UnityEngine;
using System.Collections.Generic;
public class ServerGameCore : MonoBehaviour
{
    private readonly ServerStoredInfo storedInfo = new();

    public bool TryRegister(string playerId, string passwordMd5)
    {
        return storedInfo.TryRegister(playerId, passwordMd5, playerId);
    }

    public bool TryLogin(string playerId, string passwordMd5)
    {
        return storedInfo.TryLogin(playerId, passwordMd5, out _);
    }

    public void OnMjaiEvents(string playerId, string json)
    {
        // TODO: handle game events
    }

    public void OnSyncTimerReceived(string playerId, float timerLeft)
    {
    }

    public void OnHeartbeatReceived(string playerId, long timestamp)
    {
    }

    public void HandlePlayerDisconnect(string playerId)
    {
    }

    public string CreateRoom(string playerId)
    {
        return "NOT IMPLEMENTED";
    }

    // 新增：校验并应用玩家动作。这里先做最小实现：总是通过，并把动作原样作为事件返回。
    // 未来可在此处做出牌/吃碰杠/和牌等规则校验与状态推进。
    public bool ValidateAndApplyAction(string playerId, string actionJson, out List<string> generatedEvents)
    {
        generatedEvents = new List<string> { actionJson };
        return true; // TODO: 替换为真实规则校验
    }
}
