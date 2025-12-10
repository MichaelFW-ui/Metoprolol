#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 管理小局结算的状态机，并协调各个面板 Presenter
/// 这是UI Domain的
/// </summary>
public sealed class MatchRoundSettlementPresenter : IDisposable
{
    private enum SettlementState
    {
        Idle,
        WaitingAnimation,
        Presenting,
        Summary
    }

    private enum SettlementPhaseType
    {
        Tenpai,
        AgariDetail,
        PointsDelta
    }

    private struct SettlementPhase
    {
        public SettlementPhase(SettlementPhaseType type, int index = -1)
        {
            Type = type;
            Index = index;
        }

        public SettlementPhaseType Type { get; }
        public int Index { get; }
    }

    private readonly TenpaiPanelPresenter tenpaiPresenter = new TenpaiPanelPresenter();
    private readonly SeisanPanelPresenter seisanPresenter = new SeisanPanelPresenter();
    private readonly PointsDeltaPresenter pointsPresenter = new PointsDeltaPresenter();
    private readonly MatchSummaryPresenter summaryPresenter = new MatchSummaryPresenter();

    private readonly RoundSettlementContext context = new RoundSettlementContext();
    private readonly RyukyokuTenpaiContext tenpaiContext = new RyukyokuTenpaiContext();
    private readonly Queue<SettlementPhase> phaseQueue = new Queue<SettlementPhase>();

    private TableView tableView;
    private int localPlayerSeat;
    private int pendingAnimationCount;
    private bool roundEndReceived;
    private SettlementState state = SettlementState.Idle;
    private Action onRoundSettlementFinished;
    private Action onGameTotallyEnded;
    private bool roundSettlementNotified;
    private bool pendingEndGame;

    public void Dispose()
    {
        if (tableView != null)
        {
            UnsubscribeTableEvents(tableView);
            tableView = null;
        }

        HideAllPanels();
    }

    public void BindViews(
        TableView table,
        TenpaiPanelView tenpaiView,
        SeisanPanelView seisanView,
        RoundDeltaPanelView deltaView,
        MatchSummaryPanelView summaryView)
    {
        if (tableView != null)
        {
            UnsubscribeTableEvents(tableView);
        }

        tableView = table;
        if (tableView != null)
        {
            SubscribeTableEvents(tableView);
        }

        tenpaiPresenter.BindView(tenpaiView);
        seisanPresenter.BindView(seisanView);
        pointsPresenter.BindView(deltaView);
        summaryPresenter.BindView(summaryView);
    }

    public void SetLocalPlayerSeat(int seat)
    {
        localPlayerSeat = Mathf.Clamp(seat, 0, 3);
    }

    public void SetPlayerName(int uiSeat, string name)
    {
        pointsPresenter.SetPlayerName(uiSeat, name);
        summaryPresenter.SetPlayerName(uiSeat, name);
    }

    public void SetPlayerRanking(int uiSeat, int ranking)
    {
        pointsPresenter.SetPlayerRanking(uiSeat, ranking);
    }

    public void SetCallbacks(Action roundFinished, Action gameFinished)
    {
        onRoundSettlementFinished = roundFinished;
        onGameTotallyEnded = gameFinished;
        if (roundFinished != null || gameFinished != null)
        {
            roundSettlementNotified = false;
        }
    }

    public void HandleMjaiEvent(MjaiEvent rawEvent, MjaiEvent uiEvent)
    {
        switch (rawEvent)
        {
            case null:
                return;
            case StartKyokuEvent start:
                OnStartKyoku(start);
                break;
            case RevealAllPlayerTehaiEvent reveal:
                OnRevealAll(reveal);
                break;
            case HoraEvent hora:
                OnHora(hora, uiEvent as HoraEvent);
                break;
            case RyukyokuEvent ryukyoku:
                OnRyukyoku(ryukyoku, uiEvent as RyukyokuEvent);
                break;
            case EndKyokuEvent _:
                roundEndReceived = true;
                TryStartSettlementFlow();
                break;
            case EndGameEvent _:
                pendingEndGame = true;
                TryShowSummary();
                break;
        }
    }

    public void ProceedToNextPhase()
    {
        if (state != SettlementState.Presenting)
        {
            return;
        }

        AdvancePhase();
    }

    private void OnStartKyoku(StartKyokuEvent start)
    {
        context.CommitRoundResults();
        phaseQueue.Clear();
        pendingAnimationCount = 0;
        roundEndReceived = false;
        state = SettlementState.Idle;
        HideAllPanels();
        tenpaiContext.Reset();
        context.ResetForNewRound(start, ToUiSeat);
        roundSettlementNotified = false;
        pendingEndGame = false;
    }

    private void OnRevealAll(RevealAllPlayerTehaiEvent reveal)
    {
        context.ApplyReveal(reveal, ToUiSeat, tenpaiContext);
    }

    private void OnHora(HoraEvent raw, HoraEvent ui)
    {
        int[] deltaUi = RotateArray(raw?.deltas);
        context.AddHora(raw, ui, ToUiSeat, deltaUi);
        QueueAnimation(1);
    }

    private void OnRyukyoku(RyukyokuEvent raw, RyukyokuEvent ui)
    {
        int[] deltaUi = RotateArray(raw?.deltas);
        context.SetRyukyoku(raw, ui, deltaUi);
        QueueAnimation(EstimateRyukyokuAnimations(ui));
    }

    private void QueueAnimation(int count)
    {
        if (count <= 0)
        {
            return;
        }

        pendingAnimationCount += count;
        state = SettlementState.WaitingAnimation;
    }

    private void OnTableAnimationCompleted(int _)
    {
        if (pendingAnimationCount > 0)
        {
            pendingAnimationCount--;
        }

        if (pendingAnimationCount <= 0)
        {
            pendingAnimationCount = 0;
            TryStartSettlementFlow();
        }
    }

    private void TryStartSettlementFlow()
    {
        if (!roundEndReceived)
        {
            return;
        }

        if (pendingAnimationCount > 0)
        {
            return;
        }

        PreparePhaseQueue();

        if (phaseQueue.Count == 0)
        {
            FinishSettlementFlow();
            return;
        }

        AdvancePhase();
    }

    private void PreparePhaseQueue()
    {
        phaseQueue.Clear();

        if (context.ResultType == RoundSettlementContext.RoundResultType.Ryukyoku)
        {
            phaseQueue.Enqueue(new SettlementPhase(SettlementPhaseType.Tenpai));
        }

        if (context.ResultType == RoundSettlementContext.RoundResultType.Hora)
        {
            var snapshots = context.HoraSnapshots;
            if (snapshots != null)
            {
                for (int i = 0; i < snapshots.Count; i++)
                {
                    phaseQueue.Enqueue(new SettlementPhase(SettlementPhaseType.AgariDetail, i));
                }
            }
        }

        phaseQueue.Enqueue(new SettlementPhase(SettlementPhaseType.PointsDelta));
    }

    private void AdvancePhase()
    {
        if (phaseQueue.Count == 0)
        {
            FinishSettlementFlow();
            return;
        }

        var phase = phaseQueue.Dequeue();
        HideAllPanelsExceptSummary();

        bool shown = false;
        switch (phase.Type)
        {
            case SettlementPhaseType.Tenpai:
                pointsPresenter.SetOnConfirmCallback(null);
                tenpaiPresenter.SetOnConfirmCallback(OnTenpaiConfirmed);
                shown = tenpaiPresenter.Show(context);
                if (!shown)
                {
                    OnTenpaiConfirmed();
                    return;
                }
                break;
            case SettlementPhaseType.AgariDetail:
                pointsPresenter.SetOnConfirmCallback(null);
                seisanPresenter.SetOnConfirmCallback(OnSeisanConfirmed);
                shown = seisanPresenter.Show(context, phase.Index);
                if (!shown)
                {
                    OnSeisanConfirmed();
                    return;
                }
                break;
            case SettlementPhaseType.PointsDelta:
                pointsPresenter.SetOnConfirmCallback(OnPointsDeltaConfirmed);
                shown = pointsPresenter.Show(context);
                if (!shown)
                {
                    OnPointsDeltaConfirmed();
                    return;
                }
                break;
        }

        if (!shown)
        {
            AdvancePhase();
            return;
        }

        if (phase.Type == SettlementPhaseType.Tenpai && !tenpaiPresenter.HasConfirmButton)
        {
            OnTenpaiConfirmed();
            return;
        }

        if (phase.Type == SettlementPhaseType.AgariDetail && !seisanPresenter.HasConfirmButton)
        {
            OnSeisanConfirmed();
            return;
        }

        if (phase.Type == SettlementPhaseType.PointsDelta && !pointsPresenter.HasConfirmButton)
        {
            OnPointsDeltaConfirmed();
            return;
        }

        state = SettlementState.Presenting;
    }

    private void FinishSettlementFlow()
    {
        roundEndReceived = false;
        phaseQueue.Clear();
        HideAllPanelsExceptSummary();
        NotifyRoundSettlementFinished();
        context.CommitRoundResults();
        state = SettlementState.Idle;
        TryShowSummary();
    }

    private void ShowSummary()
    {
        HideAllPanels();
        context.CommitRoundResults();
        summaryPresenter.SetOnConfirmCallback(OnSummaryConfirmed);
        NotifyRoundSettlementFinished();

        if (summaryPresenter.Show(context))
        {
            if (!summaryPresenter.HasConfirmButton)
            {
                OnSummaryConfirmed();
                return;
            }

            state = SettlementState.Summary;
        }
        else
        {
            OnSummaryConfirmed();
        }
    }

    private void HideAllPanels()
    {
        tenpaiPresenter.Hide();
        seisanPresenter.Hide();
        pointsPresenter.Hide();
        summaryPresenter.Hide();
        tenpaiPresenter.SetOnConfirmCallback(null);
        seisanPresenter.SetOnConfirmCallback(null);
        pointsPresenter.SetOnConfirmCallback(null);
        summaryPresenter.SetOnConfirmCallback(null);
    }

    private void HideAllPanelsExceptSummary()
    {
        tenpaiPresenter.Hide();
        seisanPresenter.Hide();
        pointsPresenter.Hide();
        tenpaiPresenter.SetOnConfirmCallback(null);
        seisanPresenter.SetOnConfirmCallback(null);
        pointsPresenter.SetOnConfirmCallback(null);
    }

    private void SubscribeTableEvents(TableView table)
    {
        table.PlayerTsumoAgariCompleted.AddListener(OnTableAnimationCompleted);
        table.PlayerRonAgariCompleted.AddListener(OnTableAnimationCompleted);
        table.PlayerRyukyokuCompleted.AddListener(OnTableAnimationCompleted);
    }

    private void UnsubscribeTableEvents(TableView table)
    {
        table.PlayerTsumoAgariCompleted.RemoveListener(OnTableAnimationCompleted);
        table.PlayerRonAgariCompleted.RemoveListener(OnTableAnimationCompleted);
        table.PlayerRyukyokuCompleted.RemoveListener(OnTableAnimationCompleted);
    }

    private int[] RotateArray(int[] source)
    {
        if (source == null || source.Length < 4)
        {
            return null;
        }

        var result = new int[4];
        for (int seat = 0; seat < 4; seat++)
        {
            int uiSeat = ToUiSeat(seat);
            result[uiSeat] = source[seat];
        }
        return result;
    }

    private int EstimateRyukyokuAnimations(RyukyokuEvent ui)
    {
        if (ui == null)
        {
            return 0;
        }

        switch (ui.TypeReason)
        {
            case RyukyokuEvent.RyukyokuType.NineTerminals:
                return 1;
            default:
                return 4;
        }
    }

    private int ToUiSeat(int seat)
    {
        int value = (seat - localPlayerSeat) % 4;
        if (value < 0)
        {
            value += 4;
        }
        return value;
    }

    private void OnPointsDeltaConfirmed()
    {
        pointsPresenter.SetOnConfirmCallback(null);
        NotifyRoundSettlementFinished();
        AdvancePhase();
    }

    private void OnTenpaiConfirmed()
    {
        tenpaiPresenter.SetOnConfirmCallback(null);
        AdvancePhase();
    }

    private void OnSeisanConfirmed()
    {
        seisanPresenter.SetOnConfirmCallback(null);
        AdvancePhase();
    }

    private void OnSummaryConfirmed()
    {
        summaryPresenter.SetOnConfirmCallback(null);
        summaryPresenter.Hide();
        state = SettlementState.Idle;
        onGameTotallyEnded?.Invoke();
        TryShowSummary();
    }

    private void NotifyRoundSettlementFinished()
    {
        if (roundSettlementNotified)
        {
            return;
        }

        roundSettlementNotified = true;
        onRoundSettlementFinished?.Invoke();
    }

    private void TryShowSummary()
    {
        if (!pendingEndGame)
        {
            return;
        }

        if (state == SettlementState.WaitingAnimation || state == SettlementState.Presenting)
        {
            return;
        }

        if (roundEndReceived || pendingAnimationCount > 0 || phaseQueue.Count > 0)
        {
            return;
        }

        pendingEndGame = false;
        ShowSummary();
    }
}
#endif
