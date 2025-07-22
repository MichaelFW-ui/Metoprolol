using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEditor.UI;




/// <summary>
/// 表示一局牌的状态，包括轮到谁、是否有人和牌、是否流局等。
/// </summary>
public class BoardState
{
    public enum PollResult
    {
        InGame,
        End
    }
    public Board board;                       // 当前对局的初始信息
    public byte oya;                          // 场风/庄家 (0~3)
    public PlayerState[] playerStates;        // 各家状态
    public bool canRenchan = false;           // 是否连庄
    public bool hasHora = false;              // 是否有人和牌
    public bool hasAbortiveRyukyoku = false;  // 是否流局

    public int[] kyokuDeltas = new int[4];    // 该局的得失分变化

    public byte tilesLeft = 70;               // 剩余牌数
    public byte tsumoActor;                   // 当前摸牌者
    public bool dealFromRinshan = false;      // 是否岭上摸牌
    public bool needNewDoraAtDiscard = false;
    public bool needNewDoraAtTsumo = false;
    public int? riichiToBeAccepted = null;

    public bool[] canNagashiMangan = new bool[4] { true, true, true, true };
    public bool canFourWind = true;
    public Tile fourWindTile = null;
    public byte acceptedRiichis = 0;
    public byte kans = 0;
    public bool checkFourKan = false;

    public int?[] paos = new int?[4];         // 包牌者，记录责任人（如大三元、大四喜）
    public List<MjaiEvent> log = new();        // 对局日志记录
    public List<Tile> doraIndicatorsFull = new(); // 所有已知宝牌标志（含暗杠翻牌）

    public BoardState()
    {
        playerStates = new PlayerState[4];
        for (int i = 0; i < 4; i++)
            playerStates[i] = new PlayerState((byte)i);
    }

    public PollResult Poll(MjaiEvent[] reactions)
    {
        var poll = Step(reactions);
        switch (poll)
        {
            case PollResult.InGame:
                if (this.playerStates.Any(c => c.lastCans.CanAct))
                {
                    return poll;
                }
                return PollResult.InGame;

            case PollResult.End:
                var endEvent = new EndKyokuEvent();
                board.scores = board.scores.Zip(kyokuDeltas, (a, b) => a + b).ToArray();
                if (this.hasAbortiveRyukyoku)
                {
                    this.canRenchan = true;
                }
                return poll;
        }
        return PollResult.InGame;
    }

    public bool Haipai()
    {
        return true;
    }

    public bool AbortiveRyukyoku()
    {
        return true;
    }

    public PollResult Step(MjaiEvent[] reactions)
    {
        if (tilesLeft == 70)
        {
            Haipai();
            return PollResult.InGame;
        }

        if (acceptedRiichis == 4)
        {
            AbortiveRyukyoku();
            return PollResult.End;
        }
        // Validate reactions
        for (int actor = 0; actor < reactions.Count(); actor++)
        {
            var ev_ = reactions[actor];
            var result = playerStates[actor].ValidateReaction(ev_);

            if (!result)
            {
                throw new InvalidOperationException(
                    $"Invalid action: {ev_}\nState:\n{playerStates[actor].BriefInfo()}"
                );
            }
        }

        // Validate reactions and find the minimum event
        var ev = reactions
    .OrderBy(ev =>
    {
        // Match event types based on string constants
        switch (ev.Type)
        {
            case MjaiEvent.EventTypes.Hora:
                return 0;
            case MjaiEvent.EventTypes.Daiminkan:
            case MjaiEvent.EventTypes.Pon:
                return 1;
            case MjaiEvent.EventTypes.None:
                return 3;
            default:
                return 2;
        }
    })
    .FirstOrDefault(); // FirstOrDefault is safe, as we know the collection is non-empty

        // Optional: If needed, throw an exception when `ev` is null, but assumed to be non-null here
        if (ev == null)
        {
            throw new InvalidOperationException("No valid event found");
        }

        if (checkFourKan && ev.Type != MjaiEvent.EventTypes.Hora)
        {
            AbortiveRyukyoku();
            return PollResult.End;
        }

        UpdateNagashiManganAndFourWind(ev);

        switch (ev.Type)
        {
            case MjaiEvent.EventTypes.None:
                if (this.tilesLeft == 0)
                {
                    ExhaustiveRyukyoku();
                    return PollResult.End;
                }

                CheckRiichiAccepted();

                var tile = this.dealFromRinshan
                    ? this.board.rinshan.Last()
                    : this.board.yama.Last()
                        ?? throw new InvalidOperationException($"tiles left > 0 ({this.tilesLeft}) but yama is empty");
                if (this.dealFromRinshan)
                {
                    this.board.rinshan.RemoveAt(this.board.rinshan.Count - 1);
                }
                else
                {
                    this.board.yama.RemoveAt(this.board.yama.Count - 1);
                }

                this.tilesLeft--;
                var tsumo = new TsumoEvent
                {
                    actor = this.tsumoActor,
                    pai = tile.ToString()
                };

                if (this.needNewDoraAtTsumo)
                {
                    this.AddNewDora();
                }

                this.Broadcast(tsumo);
                this.AddLog(tsumo);
                break;

            case MjaiEvent.EventTypes.Dahai:
                if (this.needNewDoraAtDiscard)
                {
                    AddNewDora();
                }

                this.Broadcast(ev);
                this.AddLog(ev);
                this.tsumoActor = (byte)((ev.Actor() + 1) % 4);

                if (this.canFourWind && this.CheckFourWind(((DahaiEvent)ev).pai))
                {
                    AbortiveRyukyoku();
                    return PollResult.End;
                }

                if (this.kans == 4 && this.playerStates.All(s => s.KansCount() < 4))
                {
                    // 四槓散了
                    this.checkFourKan = true;
                }
                break;

            case MjaiEvent.EventTypes.Chi:
            case MjaiEvent.EventTypes.Pon:
                this.CheckRiichiAccepted();
                this.Broadcast(ev);
                this.AddLog(ev);
                break;

            case MjaiEvent.EventTypes.Ankan:
                if (this.needNewDoraAtDiscard)
                {
                    this.AddNewDora();
                }

                this.Broadcast(ev);
                this.AddLog(ev);

                // Immediately add new dora
                this.AddNewDora();

                this.tsumoActor = (byte)ev.Actor();

                this.dealFromRinshan = true;
                this.kans++;
                break;

            case MjaiEvent.EventTypes.Daiminkan:
            case MjaiEvent.EventTypes.Kakan:
                if (this.needNewDoraAtDiscard)
                {
                    this.needNewDoraAtTsumo = true;
                }

                this.CheckRiichiAccepted();

                this.Broadcast(ev);
                this.AddLog(ev);

                this.needNewDoraAtDiscard = true;

                this.tsumoActor = (byte)ev.Actor();
                this.dealFromRinshan = true;
                this.kans++;
                break;

            case MjaiEvent.EventTypes.Reach:
                this.Broadcast(ev);
                this.AddLog(ev);
                this.riichiToBeAccepted = ev.Actor();
                break;

            case MjaiEvent.EventTypes.Hora:
                this.HandleHora(ev);
                return PollResult.End;

            case MjaiEvent.EventTypes.Ryukyoku:
                this.AbortiveRyukyoku();
                return PollResult.End;

            default:
                throw new InvalidOperationException($"Unexpected event: {ev}");
        }

        UpdatePaos(ev);
        return PollResult.InGame;

    }

    public bool CheckFourWind(Tile pai)
    {
        return false;
    }
    public bool HandleHora(MjaiEvent ev)
    {
        return false;
    }

    public bool AddNewDora()
    {
        return false;
    }

    public bool UpdateNagashiManganAndFourWind(MjaiEvent ev)
    {
        return false;
    }

    public bool CheckRiichiAccepted()
    {
        return false;
    }
    public bool UpdatePaos(MjaiEvent ev)
    {
        return false;
    }

    public void AddLog(MjaiEvent ev)
    {
        log.Add(ev);
    }

    public bool ExhaustiveRyukyoku()
    {
        return false;
    }

    public void Broadcast(MjaiEvent ev)
    {
        foreach (var ps in playerStates)
        {
            ps.Update(ev);
        }
    }

    public KyokuResult EndResult()
    {
        return new KyokuResult
        {
            kyoku = board.kyoku,
            canRenchan = canRenchan,
            hasHora = hasHora,
            hasAbortiveRyukyoku = hasAbortiveRyukyoku,
            kyotakuLeft = board.kyotaku,
            scores = (int[])board.scores.Clone(),
        };
    }

    public List<MjaiEvent> TakeLog()
    {
        var copy = new List<MjaiEvent>(log);
        log.Clear();
        return copy;
    }

    public AgentContext GetAgentContext()
    {
        return new AgentContext
        {
            playerStates = playerStates,
            log = log,
        };
    }
}
