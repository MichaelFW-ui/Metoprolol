using System;
using System.Collections;
using Networking.Protocol;
using UnityEngine;

#if !UNITY_SERVER
/// <summary>
/// 立直状态上下文，记录 UI 层需要记忆的立直流程信息。
/// </summary>
public sealed class MatchRiichiContext
{
    private bool shouldDeliverDahaiInstantlyAfterRiichiReceived;
    private DahaiEvent pendingDahai;
    private Coroutine simulateTsumogiriRoutine;

    /// <summary>
    /// 外部描述：shouldDiscardRiichiTile=true → 发送立直舍牌后等待下一事件判断是否固定。
    /// 使用 shouldCheckRiichiTile 在下一事件到达时判断是否需要复位。
    /// （当前逻辑尚未启用，保留字段与注释以便未来实现。）
    /// </summary>
    public bool ShouldDiscardRiichiTile { get; set; }
    public bool ShouldCheckRiichiTile { get; set; }

    public bool InRiichiState { get; set; }
    public bool UIClickedRiichiButton { get; set; }

    public void StashPendingDahai(DahaiEvent dahai)
    {
        pendingDahai = dahai;
        shouldDeliverDahaiInstantlyAfterRiichiReceived = true;
    }

    public bool TryConsumePendingDahai(Action<DahaiEvent> dispatcher)
    {
        if (!shouldDeliverDahaiInstantlyAfterRiichiReceived || pendingDahai == null)
            return false;

        shouldDeliverDahaiInstantlyAfterRiichiReceived = false;
        var cache = pendingDahai;
        pendingDahai = null;
        dispatcher?.Invoke(cache);
        return true;
    }

    public void ScheduleAutoTsumogiri(TableView tableView,
                                      Func<bool> perform,
                                      float delaySeconds,
                                      string instantFailureMessage,
                                      string delayedFailureMessage)
    {
        if (tableView == null)
        {
            if (perform != null && !perform() && !string.IsNullOrEmpty(instantFailureMessage))
            {
                Debug.LogWarning(instantFailureMessage);
            }
            return;
        }

        if (simulateTsumogiriRoutine != null)
        {
            return;
        }

        simulateTsumogiriRoutine = tableView.StartCoroutine(CoDelay());

        IEnumerator CoDelay()
        {
            yield return new WaitForSeconds(delaySeconds);
            simulateTsumogiriRoutine = null;
            if (perform != null && !perform() && !string.IsNullOrEmpty(delayedFailureMessage))
            {
                Debug.LogWarning(delayedFailureMessage);
            }
        }
    }
}
#endif
