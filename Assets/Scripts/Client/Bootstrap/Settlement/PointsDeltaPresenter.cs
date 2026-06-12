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
    private readonly string[] playerNames = new string[4];
    private readonly int[] playerRankings = new int[4];

    public PointsDeltaPresenter()
    {
        for (int i = 0; i < playerNames.Length; i++)
        {
            playerNames[i] = string.Empty;
            playerRankings[i] = -1;
        }
    }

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
            view.Initialize(playerNames, playerRankings);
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
        view.Initialize(playerNames, playerRankings);
    }

    public void SetPlayerRanking(int uiSeat, int ranking)
    {
        if (uiSeat < 0 || uiSeat >= playerRankings.Length)
        {
            return;
        }

        playerRankings[uiSeat] = ranking;
        view.Initialize(playerNames, playerRankings);
    }

    public void Hide()
    {
        view.Hide();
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

        var rankingsAfterRound = CalculateRankings(totalArray);
        view.Initialize(playerNames, rankingsAfterRound);
        view.Show(deltaArray, totalArray);
        return true;
    }

    private int[] CalculateRankings(int[] scores)
    {
        if (scores == null || scores.Length < 4)
        {
            return playerRankings;
        }

        var rankings = new Rankings(scores);
        return rankings.rankByPlayer.Select(rank => (int)rank).ToArray();
    }

    private void HandleConfirmed()
    {
        onConfirmCallback?.Invoke();
    }
}
#endif
