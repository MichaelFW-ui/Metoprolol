using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.Animations;

public readonly struct KyokuFairnessProof
{
    public KyokuFairnessProof(string deckSaltMd5, string saltMd5)
    {
        DeckSaltMd5 = deckSaltMd5;
        SaltMd5 = saltMd5;
    }

    public string DeckSaltMd5 { get; }
    public string SaltMd5 { get; }
}

public class GameResult
{
    public string[] PlayerIds;
    public int[] Scores;
    public (ulong, ulong) Seed;
    public List<List<MjaiEvent>> GameLog;
    public ulong SeedNonce;
    public ulong SeedKey;
    public List<KyokuFairnessProof> FairnessProofs;
}

public class Game
{
    public int Length;
    public (ulong, ulong) Seed;
    public int Kyoku;
    public int Honba;
    public int Kyotaku;
    public int[] Scores;
    public MahjongSettings Settings;  // 游戏规则设置
    public List<List<MjaiEvent>> GameLog = new List<List<MjaiEvent>>();
    public List<KyokuFairnessProof> FairnessProofLog = new List<KyokuFairnessProof>();
    public bool KyokuStarted;
    public bool Ended;
    public bool EndGameEventSent;
    public bool InRenchan;
    public BoardState _boardState;
    // public Board _board;

    public MjaiEvent[] LastReactions = new MjaiEvent[4];

    public List<MjaiEvent> Poll(MjaiEvent[] reactions, out bool[] actionCandidate)
    {
        if (Ended)
        {
            actionCandidate = new bool[4]{false , false, false, false};
            return TakeEndGameEvents();
        }

        if (!KyokuStarted)
        {
            if (Kyoku >= Length + 4 ||
                (Kyoku >= Length && !InRenchan && Scores.Any(s => s >= 30000)))
            {
                Ended = true;
                actionCandidate = new bool[4]{false , false, false, false};
                return TakeEndGameEvents();
            }

            var nextBoard = new Board((byte)Kyoku, (byte)Honba, (byte)Kyotaku, Scores);
            var proof = nextBoard.InitFromSeed(Seed.Item1, Seed.Item2);
            FairnessProofLog.Add(new KyokuFairnessProof(proof.DeckSaltMd5, proof.SaltMd5));
            _boardState = nextBoard.IntoState();
            KyokuStarted = true;
        }

        var pollResult = _boardState.Poll(reactions, out actionCandidate);
        var responses = _boardState.GetPendingResponses();

        // TODO 必须处理responses

        switch (pollResult)
        {
            case BoardState.PollResult.InGame:
                // 游戏进行中，不需要特殊处理
                // 在libriichi里面，这里应当是为agents设置状态。但是我们并不移植AI。
                return responses;

            case BoardState.PollResult.End:
                KyokuStarted = false;
                InRenchan = false;

                var kyokuResult = _boardState.EndResult();
                Kyotaku = kyokuResult.kyotakuLeft;
                Scores = kyokuResult.scores;
                GameLog.Add(_boardState.TakeLog());

                if (Scores.Any(s => s < 0))
                {
                    Ended = true;
                    responses.AddRange(TakeEndGameEvents());
                    return responses;
                }

                if (kyokuResult.hasAbortiveRyukyoku)
                {
                    Honba++;
                    // 玩家回应NoneEvent视为结束动画等待新的开局。
                    Array.Fill(actionCandidate, true);
                    return responses;
                }

                if (!kyokuResult.canRenchan)
                {
                    Kyoku++;
                    if (kyokuResult.hasHora)
                        Honba = 0;
                    else
                        Honba++;
                    // 玩家回应NoneEvent视为结束动画等待新的开局。
                    Array.Fill(actionCandidate, true);
                    return responses;
                }

                int oya = kyokuResult.kyoku % 4;
                if (kyokuResult.kyoku >= Length - 1 && Scores[oya] >= 30000)
                {
                    int top = Scores.Select((s, i) => (s, i))
                        .OrderByDescending(x => x.s)
                        .First().i;
                    if (top == oya)
                    {
                        Ended = true;
                        responses.AddRange(TakeEndGameEvents());
                        return responses;
                    }
                }
                // 玩家回应NoneEvent视为结束动画等待新的开局。
                Array.Fill(actionCandidate, true);
                InRenchan = true;
                Honba++;
                break;
        }
        return responses;
    }

    private List<MjaiEvent> TakeEndGameEvents()
    {
        if (EndGameEventSent)
        {
            return new List<MjaiEvent>();
        }

        EndGameEventSent = true;
        return new List<MjaiEvent> { new EndGameEvent() };
    }


    public GameResult EndGame()
    {
        if (Kyotaku > 0)
            {
                int topPlayerIndex = Scores.Select((s, i) => (s, i))
                    .OrderByDescending(x => x.s)
                    .First().i;
                Scores[topPlayerIndex] += Kyotaku * 1000;
            }

        return new GameResult
        {
            PlayerIds = new string[4],
            Scores = Scores,
            Seed = Seed,
            GameLog = GameLog,
            SeedNonce = Seed.Item1,
            SeedKey = Seed.Item2,
            FairnessProofs = new List<KyokuFairnessProof>(FairnessProofLog)
        };
    }
    public void Commit(MjaiEvent[] reactions)
    {
        this.LastReactions = reactions;
    }
}
