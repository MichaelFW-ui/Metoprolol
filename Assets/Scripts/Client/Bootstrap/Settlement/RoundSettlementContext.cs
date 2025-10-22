#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 保存一局结算所需的数据快照，并提供辅助方法。
/// </summary>
public sealed class RoundSettlementContext
{
    public enum RoundResultType
    {
        Unknown,
        Hora,
        Ryukyoku
    }

    private readonly RoundSettlementPlayerViewData[] players = new RoundSettlementPlayerViewData[4];
    private readonly List<HoraSnapshot> horaSnapshots = new List<HoraSnapshot>();

    private readonly int[] latestScores = new int[4];
    private readonly int[] roundDeltas = new int[4];

    private bool scoresInitialized;
    private bool roundScoreApplied;

    public RoundSettlementContext()
    {
        for (int i = 0; i < players.Length; i++)
        {
            players[i] = new RoundSettlementPlayerViewData();
        }
    }

    public RoundResultType ResultType { get; private set; } = RoundResultType.Unknown;

    public IReadOnlyList<HoraSnapshot> HoraSnapshots => horaSnapshots;

    public RyukyokuSnapshot Ryukyoku { get; private set; }

    public bool HasRyukyokuTenpai =>
        ResultType == RoundResultType.Ryukyoku &&
        players.Any(p => p != null && p.TenpaiWaitCodes.Count > 0);

    public bool HasScoreDelta => roundScoreApplied;

    public IReadOnlyList<int> LatestScores => latestScores;

    public StartKyokuEvent CurrentStartKyoku { get; private set; }

    public RoundSettlementPlayerViewData GetPlayer(int uiSeat)
    {
        if (uiSeat < 0 || uiSeat >= players.Length)
        {
            return null;
        }
        return players[uiSeat];
    }

    public IReadOnlyList<int> GetRoundDeltas() => roundDeltas;

    public void ResetForNewRound(StartKyokuEvent start, Func<int, int> toUiSeat)
    {
        ResultType = RoundResultType.Unknown;
        CurrentStartKyoku = start;
        horaSnapshots.Clear();
        Ryukyoku = null;
        roundScoreApplied = false;
        Array.Clear(roundDeltas, 0, roundDeltas.Length);

        foreach (var player in players)
        {
            player.ResetForNextRound();
        }

        if (start?.scores != null)
        {
            for (int seat = 0; seat < start.scores.Length && seat < 4; seat++)
            {
                int uiSeat = toUiSeat != null ? toUiSeat(seat) : seat;
                int score = start.scores[seat];
                latestScores[uiSeat] = score;
                var player = players[uiSeat];
                player.ScoreBeforeRound = score;
                player.ScoreAfterRound = score;
            }
            scoresInitialized = true;
        }
    }

    public void ApplyReveal(RevealAllPlayerTehaiEvent raw, Func<int, int> toUiSeat, RyukyokuTenpaiContext tenpaiContext)
    {
        if (raw == null)
        {
            return;
        }

        tenpaiContext?.Reset();

        for (int seat = 0; seat < 4; seat++)
        {
            var uiSeat = toUiSeat != null ? toUiSeat(seat) : seat;
            var player = players[uiSeat];
            player.HandCodes.Clear();
            player.TenpaiWaitCodes.Clear();
            player.TsumoTile = null;

            List<string> handCodes = raw.tehais != null && seat < raw.tehais.Count ? raw.tehais[seat] : null;
            string tsumoCode = raw.tsumoHais != null && seat < raw.tsumoHais.Count ? raw.tsumoHais[seat] : null;

            if (handCodes != null)
            {
                player.HandCodes.AddRange(handCodes);
            }

            if (!string.IsNullOrWhiteSpace(tsumoCode))
            {
                player.TsumoTile = tsumoCode;
            }

            tenpaiContext?.UpdateSeat(seat, handCodes, tsumoCode);
        }

        if (tenpaiContext != null)
        {
            for (int seat = 0; seat < 4; seat++)
            {
                var uiSeat = toUiSeat != null ? toUiSeat(seat) : seat;
                var waits = tenpaiContext.GetWaits(seat);
                if (waits == null)
                {
                    continue;
                }

                var player = players[uiSeat];
                player.TenpaiWaitCodes.Clear();
                for (int i = 0; i < waits.Length; i++)
                {
                    if (!waits[i])
                    {
                        continue;
                    }

                    var tile = Tile.From34Index(i);
                    player.TenpaiWaitCodes.Add(tile.ToString());
                }
            }
        }
    }

    public void AddHora(HoraEvent raw, HoraEvent ui, Func<int, int> toUiSeat, int[] deltaUi)
    {
        if (raw == null)
        {
            return;
        }

        var snapshot = new HoraSnapshot(raw, ui, toUiSeat != null ? toUiSeat(raw.actor) : raw.actor, deltaUi);
        horaSnapshots.Add(snapshot);

        ResultType = RoundResultType.Hora;

        var winner = GetPlayer(snapshot.UiSeat);
        if (winner != null)
        {
            winner.IsWinner = true;
        }

        ApplyScoreDeltasOnce(deltaUi);
    }

    public void SetRyukyoku(RyukyokuEvent raw, RyukyokuEvent ui, int[] deltaUi)
    {
        if (raw == null)
        {
            return;
        }

        Ryukyoku = new RyukyokuSnapshot(raw, ui, deltaUi);
        ResultType = RoundResultType.Ryukyoku;

        ApplyScoreDeltasOnce(deltaUi);
    }

    public void CommitRoundResults()
    {
        if (!roundScoreApplied)
        {
            return;
        }

        for (int seat = 0; seat < 4; seat++)
        {
            var player = players[seat];
            player.ScoreBeforeRound = player.ScoreAfterRound;
        }
    }

    private void ApplyScoreDeltasOnce(int[] deltaUi)
    {
        if (deltaUi == null || deltaUi.Length < 4)
        {
            return;
        }

        if (!scoresInitialized)
        {
            // 尚未收到 StartKyoku，初始化为 0 分。
            for (int seat = 0; seat < 4; seat++)
            {
                latestScores[seat] = 0;
                var player = players[seat];
                player.ScoreBeforeRound = 0;
                player.ScoreAfterRound = 0;
            }
            scoresInitialized = true;
        }

        if (roundScoreApplied)
        {
            return;
        }

        for (int seat = 0; seat < 4; seat++)
        {
            int delta = deltaUi[seat];
            roundDeltas[seat] = delta;
            latestScores[seat] += delta;

            var player = players[seat];
            player.RoundDelta = delta;
            player.ScoreAfterRound = latestScores[seat];
        }

        roundScoreApplied = true;
    }

    // === 内部辅助类型 ===

    public sealed class HoraSnapshot
    {
        public HoraSnapshot(HoraEvent raw, HoraEvent ui, int uiSeat, int[] deltaUi)
        {
            Raw = raw;
            Ui = ui ?? raw;
            UiSeat = uiSeat;
            DeltasUi = deltaUi != null ? (int[])deltaUi.Clone() : null;
        }

        public HoraEvent Raw { get; }
        public HoraEvent Ui { get; }
        public int UiSeat { get; }
        public int[] DeltasUi { get; }
    }

    public sealed class RyukyokuSnapshot
    {
        public RyukyokuSnapshot(RyukyokuEvent raw, RyukyokuEvent ui, int[] deltaUi)
        {
            Raw = raw;
            Ui = ui ?? raw;
            DeltasUi = deltaUi != null ? (int[])deltaUi.Clone() : null;
        }

        public RyukyokuEvent Raw { get; }
        public RyukyokuEvent Ui { get; }
        public int[] DeltasUi { get; }
    }
}

public sealed class RoundSettlementPlayerViewData
{
    public List<string> HandCodes { get; } = new List<string>();
    public List<string> TenpaiWaitCodes { get; } = new List<string>();
    public string TsumoTile { get; set; }
    public bool IsWinner { get; set; }
    public int ScoreBeforeRound { get; set; }
    public int ScoreAfterRound { get; set; }
    public int RoundDelta { get; set; }

    public void ResetForNextRound()
    {
        HandCodes.Clear();
        TenpaiWaitCodes.Clear();
        TsumoTile = null;
        IsWinner = false;
        RoundDelta = 0;
        ScoreAfterRound = ScoreBeforeRound;
    }
}
#endif
