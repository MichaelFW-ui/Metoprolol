#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 负责驱动整场对局结束时的总结面板。
/// </summary>
public sealed class MatchSummaryPresenter
{
    private MatchSummaryPanelView view;
    private readonly string[] playerNames = new string[4];
    private Action onConfirmCallback;

    public void BindView(MatchSummaryPanelView target)
    {
        if (view != null)
        {
            view.Confirmed -= HandleConfirmed;
        }

        view = target;
        onConfirmCallback = null;
        if (view != null)
        {
            view.Hide();
            view.Confirmed += HandleConfirmed;
        }
    }

    public void SetPlayerName(int uiSeat, string name)
    {
        if (uiSeat < 0 || uiSeat >= playerNames.Length)
        {
            return;
        }

        playerNames[uiSeat] = name;
    }

    public void Hide()
    {
        view?.Hide();
        onConfirmCallback = null;
    }

    public bool HasConfirmButton => view != null && view.HasConfirmButton;

    public void SetOnConfirmCallback(Action callback)
    {
        onConfirmCallback = callback;
    }

    public bool Show(RoundSettlementContext context)
    {
        if (view == null || context == null)
        {
            return false;
        }

        var scores = context.LatestScores;
        if (scores == null || scores.Count == 0)
        {
            return false;
        }

        var finalScores = scores.ToArray();
        var names = new List<string>(playerNames.Length);
        names.AddRange(playerNames);

        view.Show(names, finalScores);
        return true;
    }

    private void HandleConfirmed()
    {
        onConfirmCallback?.Invoke();
    }
}
#endif
