#if !UNITY_SERVER
using System;
using System.Linq;

/// <summary>
/// 负责驱动点棒增减面板。
/// </summary>
public sealed class PointsDeltaPresenter
{
    private RoundDeltaPanelView view;
    private Action onConfirmCallback;

    public void BindView(RoundDeltaPanelView target)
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

        if (!context.HasScoreDelta)
        {
            return false;
        }

        var deltas = context.GetRoundDeltas();
        if (deltas == null || deltas.Count < 4)
        {
            return false;
        }

        int[] deltaArray = deltas.ToArray();
        int[] totalArray = context.LatestScores?.ToArray();
        if (totalArray == null || totalArray.Length < 4)
        {
            totalArray = new int[4];
        }

        view.Show(deltaArray, totalArray);
        return true;
    }

    private void HandleConfirmed()
    {
        onConfirmCallback?.Invoke();
    }
}
#endif
