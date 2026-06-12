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
    private readonly bool[] shouldDiscardRiichiTile = new bool[4];

    public bool InRiichiState { get; set; }
    public bool UIClickedRiichiButton { get; set; }

    public bool GetShouldDiscardRiichiTile(int seat)
    {
        if (seat < 0 || seat >= shouldDiscardRiichiTile.Length)
            return false;
        return shouldDiscardRiichiTile[seat];
    }

    public void SetShouldDiscardRiichiTile(int seat, bool value)
    {
        if (seat < 0 || seat >= shouldDiscardRiichiTile.Length)
            return;
        shouldDiscardRiichiTile[seat] = value;
    }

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
            Debug.LogWarning("[MatchRiichiContext] 自动摸切请求被忽略：已有自动摸切协程未结束。");
            return;
        }

        simulateTsumogiriRoutine = tableView.StartCoroutine(CoDelay());

        IEnumerator CoDelay()
        {
            yield return new WaitForSeconds(delaySeconds);
            simulateTsumogiriRoutine = null;
            Debug.Log("[MatchRiichiContext] 自动摸切协程触发。");
            if (perform != null && !perform() && !string.IsNullOrEmpty(delayedFailureMessage))
            {
                Debug.LogWarning(delayedFailureMessage);
            }
        }
    }

    public void ProcessUiEvent(MjaiEvent evui)
    {
        if (evui == null)
            return;

        switch (evui)
        {
            case ReachEvent reach when reach.Actor().HasValue:
                SetShouldDiscardRiichiTile(reach.Actor().Value, true);
                break;
            case TsumoEvent tsumo when tsumo.Actor().HasValue:
                int actor = tsumo.Actor().Value;
                int prevSeat = (actor + 3) % 4;
                if (GetShouldDiscardRiichiTile(prevSeat))
                    ClearShouldDiscardRiichiTile(prevSeat);
                break;
            case ReachAcceptedEvent reachAccepted:
                if (reachAccepted.actor == 0)
                {
                    InRiichiState = true;
                }
                break;
            case StartKyokuEvent:
            case RyukyokuEvent:
            case EndKyokuEvent:
            case RevealAllPlayerTehaiEvent:
                ResetShouldDiscardRiichiTile();
                break;
        }
    }

    private void ClearShouldDiscardRiichiTile(int seat)
    {
        SetShouldDiscardRiichiTile(seat, false);
    }

    private void ResetShouldDiscardRiichiTile()
    {
        for (int i = 0; i < shouldDiscardRiichiTile.Length; i++)
            shouldDiscardRiichiTile[i] = false;
    }
}
#endif
