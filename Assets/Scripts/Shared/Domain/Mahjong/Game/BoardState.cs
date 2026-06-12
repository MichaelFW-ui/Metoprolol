using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
// using UnityEditor.UI;
using NUnit.Framework.Constraints;
// using Mono.Cecil.Cil;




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

    private Queue<MjaiEvent> pendingResponses = new Queue<MjaiEvent>();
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

    public PollResult Poll(MjaiEvent[] reactions, out bool[] actionCandidate)
    {
        while (true)
        {
            var poll = Step(reactions);
            actionCandidate = playerStates.Select(p => p.lastCans.CanAct).ToArray();
            switch (poll)
            {
                case PollResult.InGame:
                    if (this.playerStates.Any(c => c.lastCans.CanAct))
                    {
                        return poll;
                    }
                    break;

                case PollResult.End:
                    var endEvent = new EndKyokuEvent();
                    this.Broadcast(endEvent);
                    this.AddLog(endEvent);
                    board.scores = board.scores.Zip(kyokuDeltas, (a, b) => a + b).ToArray();
                    if (this.hasAbortiveRyukyoku)
                    {
                        this.canRenchan = true;
                    }
                    return poll;
            }
            reactions = new MjaiEvent[1] {new NoneEvent()};
        }
    }

    public bool Haipai()
    {
        // try
        {
            // 计算场风 (1z=东, 2z=南, 3z=西, 4z=北)
            var bakaze = new Tile('z', (int)(1 + this.board.kyoku / 4));

            var startKyoku = new StartKyokuEvent
            {
                bakaze = bakaze.ToString(),
                dora_marker = this.board.doraIndicators.Last().ToString(),
                kyoku = (byte)(this.oya + 1),
                honba = this.board.honba,
                kyotaku = this.board.kyotaku,
                oya = this.oya,
                scores = (int[])this.board.scores.Clone(),
                tehais = this.board.haipai
                    .Select(tiles => tiles.Select(t => t.ToString()).ToList())
                    .ToList()
            };

            this.Broadcast(startKyoku);
            this.AddLog(startKyoku);

            var tile = this.board.yama.Last();
            this.board.yama.RemoveAt(this.board.yama.Count - 1);
            this.tilesLeft--;

            var firstTsumo = new TsumoEvent
            {
                actor = this.oya,
                pai = tile.ToString()
            };
            this.Broadcast(firstTsumo);
            this.AddLog(firstTsumo);


            return true;
        }
        // catch (Exception ex)
        // {
        //     Debug.LogError($"Haipai failed: {ex.Message}");
        //     return false;
        // }
    }

    public bool AbortiveRyukyoku(RyukyokuEvent.RyukyokuType reason, int actor)
    {
        BroadcastRevealAllPlayerTehai(actor);
        var ryukyoku = new RyukyokuEvent(reason, new int[4]);
        Broadcast(ryukyoku);
        AddLog(ryukyoku);
        hasAbortiveRyukyoku = true;
        return true;
    }
    public static List<MjaiEvent> GetTopReactions(List<MjaiEvent> reactions)
    {
        if (reactions == null || reactions.Count == 0) return new();

        int MinPriority(MjaiEvent ev) =>
            ev.Type switch
            {
                MjaiEvent.EventTypes.Hora => 0,
                MjaiEvent.EventTypes.Daiminkan => 1,
                MjaiEvent.EventTypes.Pon => 1,
                MjaiEvent.EventTypes.None => 3,
                _ => 2
            };

        var min = reactions.Min(MinPriority);
        return reactions.Where(ev => MinPriority(ev) == min).ToList();
    }

    public PollResult Step(MjaiEvent[] reactions)
    {
        // if (pendingResponses.Count > 0)
        // {
        //     throw new InvalidOperationException("There are unprocessed responses from last step");
        // }
        if (false)
        {

        }
        else
        {
            if (tilesLeft == 70)
            {
                Haipai();
                return PollResult.InGame;
            }

            if (acceptedRiichis == 4)
            {
                AbortiveRyukyoku(RyukyokuEvent.RyukyokuType.FourRiichi, -1);
                return PollResult.End;
            }
            // Validate reactions
            for (int i = 0; i < reactions.Count(); i++)
            {
                var ev_ = reactions[i];
                var actor = ev_.Actor() ?? 0;
                var result = playerStates[actor].ValidateReaction(ev_);

                if (!result)
                {
                    throw new InvalidOperationException(
                        $"Invalid action: {ev_}\nState:\n{playerStates[actor].BriefInfo()}"
                    );
                }
            }

            // Validate reactions and find the minimum event
            var top = GetTopReactions(new List<MjaiEvent>(reactions));
            // Optional: If needed, throw an exception when `ev` is null, but assumed to be non-null here
            if (top.Count == 0)
            {
                throw new InvalidOperationException("No valid event found");
            }

            if (checkFourKan && top[0].Type != MjaiEvent.EventTypes.Hora)
            {
                AbortiveRyukyoku(RyukyokuEvent.RyukyokuType.FourKans, -1);
                return PollResult.End;
            }
            // 如果是hora，没有任何变化；如果是其他的，理论上只有一个，top[0] is all we got.
            UpdateNagashiManganAndFourWind(top[0]);

            var ev = top[0];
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
                        AbortiveRyukyoku(RyukyokuEvent.RyukyokuType.FourWindDraw, -1);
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
                    this.HandleHora(top);
                    return PollResult.End;

                case MjaiEvent.EventTypes.Ryukyoku:
                    this.AbortiveRyukyoku(RyukyokuEvent.RyukyokuType.NineTerminals, (int)ev.Actor());
                    return PollResult.End;

                default:
                    throw new InvalidOperationException($"Unexpected event: {ev}");
            }

            UpdatePaos(ev);
            return PollResult.InGame;
        }
    }

    public bool CheckFourWind(Tile pai)
    {
        try
        {
            // 检查是否是风牌(1z-4z)
            if (!(pai.Type == 'z' && pai.Number >= 1 && pai.Number <= 4))
            {
                this.canFourWind = false;
                return false;
            }

            // 这个时候Tsumoactor已经指向了下一个玩家。如果canWRiichi，就还没走完第一巡
            if (this.playerStates[this.tsumoActor].canWRiichi)
            {
                if (this.fourWindTile != null)
                {
                    this.canFourWind = this.fourWindTile.Equals(pai);
                    return false;
                }
                else
                {
                    this.fourWindTile = pai;
                    return false;
                }
            }
            // 反之，走完了。检查是否四风连大。
            else if (this.fourWindTile != null)
            {
                if (this.fourWindTile.Equals(pai))
                {
                    return true;
                }
                this.canFourWind = false;
                return false;
            }
            else
            {
                throw new InvalidOperationException("Unexpected state when checking four wind");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"CheckFourWind failed: {ex.Message}");
            return false;
        }
    }
    public static void ValidateMultiHora(List<HoraEvent> horaEvents)
    {
        if (horaEvents == null || horaEvents.Count <= 1) return; // 单个或无和牌，不需要判断

        var targets = horaEvents.Select(h => h.target).Distinct().ToList();
        var actors = horaEvents.Select(h => h.actor).ToList();

        // 所有 target 必须相同
        if (targets.Count != 1)
            throw new System.Exception("多家和牌时 target 不一致，不合法");

        byte target = targets[0];

        // 每个 actor 必须不同，且都不能等于 target（排除自摸）
        var actorSet = new HashSet<byte>();
        foreach (var actor in actors)
        {
            if (actor == target)
                throw new System.Exception($"actor({actor}) 与 target({target}) 相同，不能是自摸");

            if (!actorSet.Add(actor))
                throw new System.Exception($"actor({actor}) 重复，不合法的多家和");
        }
    }
    public static List<HoraEvent> SortByHeadJump(List<HoraEvent> horaEvents)
    {
        if (horaEvents.Count <= 1) return horaEvents;

        // 取得唯一 target（ValidateMultiHora 已确保合法）
        byte target = horaEvents[0].target;

        // 排序 key：谁离 target 最近
        return horaEvents
            .OrderBy(ev => (ev.actor - target + 4) % 4)
            .ToList();
    }

    /// <summary>
    /// 由于玩家发送Hora的时候并不知道里宝牌，因此deltas基本上可以忽略。
    /// 这里服务器发送的才是真正的HoraEvent。
    /// </summary>
    /// <param name="ev"></param>
    /// <returns></returns>
    public bool HandleHoraOnce(MjaiEvent ev)
    {
        try
        {
            var hora = (HoraEvent)ev;
            this.hasHora = true;

            bool isRon = hora.actor != hora.target;
            int honbaLeft = this.board.honba;
            int kyotakuPoint = this.board.kyotaku * 1000;
            this.board.kyotaku = 0;

            // 获取里宝牌指示牌
            var uraIndicators = this.board.uraIndicators
                .Take(5 - this.board.doraIndicators.Count)
                .Select(t => t.ToString())
                .ToList();

            // 获取和牌
            Tile winningTile;
            if (isRon)
            {
                winningTile = this.playerStates[hora.target].lastKawaTile;
            }
            else
            {
                winningTile = this.playerStates[hora.actor].lastSelfTsumo;
            }

            if (winningTile == null)
            {
                throw new InvalidOperationException("No winning tile found");
            }

            // 计算得分
            var point = this.playerStates[hora.actor].GetAgariPoints(
                isRon,
                this.board.uraIndicators
                    .Take(5 - this.board.doraIndicators.Count)
                    .ToList(), out var yaku
            );

            // var yaku = this.playerStates[hora.actor].yaku;

            // 处理得分
            if (isRon)
            {
                // 处理荣和
                var deltas = new int[4];
                if (paos[hora.actor] != null)
                {
                    int PaoCount = yaku.Daisuushii ? 2 : yaku.Daisangen ? 1 : throw new InvalidOperationException("Did not Pao but?");
                    point.PaoCount(PaoCount, out AgariPoint normalPoint, out int paoRon);
                    var paoTarget = (int)paos[hora.actor];
                    deltas[paoTarget] = -paoRon - honbaLeft * 300;
                    deltas[hora.target] = -normalPoint.Ron;
                }
                else
                {
                    deltas[hora.target] = -point.Ron - honbaLeft * 300;
                }
                deltas[hora.actor] = point.Ron + kyotakuPoint + honbaLeft * 300;

                for (int i = 0; i < 4; i++)
                    this.kyokuDeltas[i] += deltas[i];
                playerStates[hora.actor].GetTehaiAndFuuroOverview(out var agariTehai, out var agariFuuro);

                var horaEv = new HoraEvent
                {
                    actor = hora.actor,
                    target = hora.target,
                    deltas = deltas,
                    ura_markers = this.playerStates[hora.actor].riichiAccepted[0] ? uraIndicators : new List<string>(),
                    yaku = yaku.Compress(),
                    tehai = agariTehai,
                    fuuro = agariFuuro,
                    winningTile = winningTile.ToString()
                };
                this.Broadcast(horaEv);
                this.AddLog(horaEv);
            }
            else
            {
                // 处理自摸
                var deltas = new int[4];

                if (paos[hora.actor] != null)
                {
                    int PaoCount = yaku.Daisuushii ? 2 : yaku.Daisangen ? 1 : throw new InvalidOperationException("Did not Pao but?");
                    point.PaoCount(PaoCount, out AgariPoint normalPoint, out int paoRon);
                    if (hora.actor == this.oya)
                    {
                        Array.Fill(deltas, -normalPoint.TsumoOya);
                    }
                    else
                    {
                        Array.Fill(deltas, -normalPoint.TsumoKo);
                        deltas[this.oya] = -normalPoint.TsumoOya;
                    }
                    var paoTarget = (int)paos[hora.actor];
                    deltas[paoTarget] += -paoRon - honbaLeft * 300;
                }
                else
                {
                    if (hora.actor == this.oya)
                    {
                        Array.Fill(deltas, -point.TsumoOya - honbaLeft * 100);
                    }
                    else
                    {
                        Array.Fill(deltas, -point.TsumoKo - honbaLeft * 100);
                        deltas[this.oya] = -point.TsumoOya - honbaLeft * 100;
                    }
                }
                deltas[hora.actor] = point.TsumoTotal(hora.actor == this.oya) + kyotakuPoint + honbaLeft * 300;

                for (int i = 0; i < 4; i++)
                    this.kyokuDeltas[i] += deltas[i];
                playerStates[hora.actor].GetTehaiAndFuuroOverview(out var agariTehai, out var agariFuuro);
                // 手牌中含有winning Tile，需要去除；
                var winningCode = winningTile?.ToString();
                if (!string.IsNullOrEmpty(agariTehai) && !string.IsNullOrEmpty(winningCode))
                {
                    int removeIndex = agariTehai.IndexOf(winningCode, StringComparison.Ordinal);
                    if (removeIndex >= 0)
                    {
                        agariTehai = agariTehai.Remove(removeIndex, winningCode.Length);
                    }
                }
                var horaEv = new HoraEvent
                {
                    actor = hora.actor,
                    target = hora.target,
                    deltas = deltas,
                    ura_markers = this.playerStates[hora.actor].riichiAccepted[0] ? uraIndicators : new List<string>(),
                    yaku = yaku.Compress(),
                    tehai = agariTehai,
                    fuuro = agariFuuro,
                    winningTile = winningTile.ToString()
                };
                this.Broadcast(horaEv);
                this.AddLog(horaEv);
            }

            this.canRenchan = hora.actor == this.oya;
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"HandleHora failed on event: {Newtonsoft.Json.JsonConvert.SerializeObject(ev)}");
            Debug.LogException(ex);
            return false;
        }
    }
    public bool HandleHora(List<MjaiEvent> evs)
    {
        if (evs.Count() == 1)
        {
            return HandleHoraOnce(evs[0]);
        }
        var horaEvents = evs.Cast<HoraEvent>().ToList();

        ValidateMultiHora(horaEvents);

        var sorted = SortByHeadJump(horaEvents);
        bool[] result = new bool[3];
        for (int i = 0; i < sorted.Count && i < 3; i++)
        {
            result[i] = HandleHoraOnce(sorted[i]);
        }

        return result.All(x => x);

    }

    public bool AddNewDora()
    {
        try
        {
            if (this.board.doraIndicators.Count == 0)
            {
                throw new InvalidOperationException("Illegal kan: already 4 kans and this is the 5th");
            }

            var dora = this.board.doraIndicators.Last();
            this.board.doraIndicators.RemoveAt(this.board.doraIndicators.Count - 1);
            var doraEv = new DoraEvent
            {
                dora_marker = dora.ToString()
            };
            this.Broadcast(doraEv);
            this.AddLog(doraEv);
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"AddNewDora failed: {ex.Message}");
            return false;
        }
    }

    public bool UpdateNagashiManganAndFourWind(MjaiEvent ev)
    {
        try
        {
            switch (ev.Type)
            {
                case MjaiEvent.EventTypes.Dahai:
                    var dahai = (DahaiEvent)ev;
                    if (!new Tile(dahai.pai).IsYaokyuu())
                    {
                        this.canNagashiMangan[dahai.actor] = false;
                    }
                    break;

                case MjaiEvent.EventTypes.Chi:
                    var chi = (ChiEvent)ev;
                    this.canNagashiMangan[chi.target] = false;
                    this.canFourWind = false;
                    break;

                case MjaiEvent.EventTypes.Pon:
                    var pon = (PonEvent)ev;
                    this.canNagashiMangan[pon.target] = false;
                    this.canFourWind = false;
                    break;

                case MjaiEvent.EventTypes.Daiminkan:
                    var daiminkan = (DaiminkanEvent)ev;
                    this.canNagashiMangan[daiminkan.target] = false;
                    this.canFourWind = false;
                    break;

                case MjaiEvent.EventTypes.Ankan:
                    this.canFourWind = false;
                    break;
            }
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"UpdateNagashiManganAndFourWind failed: {ex.Message}");
            return false;
        }
    }

    public bool CheckRiichiAccepted()
    {
        try
        {
            if (this.riichiToBeAccepted.HasValue)
            {
                var actor = (byte)this.riichiToBeAccepted.Value;
                var riichiAccepted = new ReachAcceptedEvent { actor = actor };
                this.Broadcast(riichiAccepted);
                this.AddLog(riichiAccepted);
                this.board.scores[actor] -= 1000;
                this.board.kyotaku += 1;
                this.acceptedRiichis += 1;
                this.riichiToBeAccepted = null;
            }
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"CheckRiichiAccepted failed: {ex.Message}");
            return false;
        }
    }
    public bool UpdatePaos(MjaiEvent ev)
    {
        try
        {
            switch (ev.Type)
            {
                case MjaiEvent.EventTypes.Pon:
                    var pon = (PonEvent)ev;
                    ProcessPao(pon.actor, pon.target, new Tile(pon.pai));
                    break;

                case MjaiEvent.EventTypes.Daiminkan:
                    var daiminkan = (DaiminkanEvent)ev;
                    ProcessPao(daiminkan.actor, daiminkan.target, new Tile(daiminkan.pai));
                    break;
            }
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"UpdatePaos failed: {ex.Message}");
            return false;
        }
    }

    private void ProcessPao(byte actor, byte target, Tile pai)
    {
        if (!pai.IsJihai()) return;

        var jihais = 0u;
        var state = playerStates[actor];

        // 检查所有碰和明杠中的字牌
        foreach (var p in state.pons)
        {
            var tile = p.Tiles[0];
            if (tile.IsJihai())
                jihais |= 1u << (tile.Number - 1); // 字牌Number对应1-7
        }
        foreach (var m in state.minkans)
        {
            var tile = m.Tiles[0];
            if (tile.IsJihai())
                jihais |= 1u << (tile.Number - 1);
        }

        bool daisanein = (jihais & 0b1110000) == 0b1110000; // 大三元(5-7)
        bool daisuushi = (jihais & 0b0001111) == 0b0001111; // 大四喜(1-4)

        if ((daisanein && pai.Number >= 5 && pai.Number <= 7) ||
            (daisuushi && pai.Number >= 1 && pai.Number <= 4))
        {
            this.paos[actor] = (int)target;
        }
    }

    public void AddLog(MjaiEvent ev)
    {
        log.Add(ev);
    }

    private void BroadcastRevealAllPlayerTehai(int shouldShowTsumoHaiIndex)
    {
        var reveal = new RevealAllPlayerTehaiEvent();

        for (int i = 0; i < playerStates.Length; i++)
        {
            var state = playerStates[i];
            var tiles = state.tehai.GetTiles().Select(t => t.ToString()).ToList();
            reveal.tehais.Add(tiles);
            // 保证 tsumoHais 索引与座位对应
            reveal.tsumoHais.Add(i == shouldShowTsumoHaiIndex ? state.lastSelfTsumo?.ToString() : null);
        }

        Broadcast(reveal);
    }

    public bool ExhaustiveRyukyoku()
    {
        try
        {
            int[] deltas = new int[4];
            this.canRenchan = this.playerStates[this.oya].shanten == 0;

            bool hasNagashiMangan = false;
            for (int i = 0; i < 4; i++)
            {
                if (this.canNagashiMangan[i])
                {
                    hasNagashiMangan = true;
                    if (i == this.oya)
                    {
                        int[] dod = new int[4] { -4000, -4000, -4000, -4000 };
                        dod[i] = 12000;
                        for (int j = 0; j < 4; j++) deltas[j] += dod[j];
                    }
                    else
                    {
                        int[] dod = new int[4] { -2000, -2000, -2000, -2000 };
                        dod[i] = 8000;
                        dod[this.oya] = -4000;
                        for (int j = 0; j < 4; j++) deltas[j] += dod[j];
                    }
                }
            }

            if (!hasNagashiMangan)
            {
                var tenpaiActors = new List<int>();
                for (int i = 0; i < 4; i++)
                {
                    if (this.playerStates[i].shanten == 0)
                        tenpaiActors.Add(i);
                }

                int plus, minus;
                switch (tenpaiActors.Count)
                {
                    case 1:
                        plus = 3000;
                        minus = -1000;
                        break;
                    case 2:
                        plus = 1500;
                        minus = -1500;
                        break;
                    case 3:
                        plus = 1000;
                        minus = -3000;
                        break;
                    default: // 0 or 4
                        plus = 0;
                        minus = 0;
                        break;
                }

                if (plus > 0)
                {
                    int[] dod = new int[4];
                    Array.Fill(dod, minus);
                    foreach (int i in tenpaiActors)
                        dod[i] = plus;
                    for (int j = 0; j < 4; j++) deltas[j] += dod[j];
                }
            }

        for (int i = 0; i < 4; i++)
            this.kyokuDeltas[i] += deltas[i];

        BroadcastRevealAllPlayerTehai(-1);

        var ryukyoku = new RyukyokuEvent(RyukyokuEvent.RyukyokuType.ExhaustiveDraw, deltas);
            this.Broadcast(ryukyoku);
            this.AddLog(ryukyoku);
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"ExhaustiveRyukyoku failed: {ex.Message}");
            return false;
        }
    }

    public void Broadcast(MjaiEvent ev)
    {
        foreach (var ps in playerStates)
        {
            ps.Update(ev);
        }
        pendingResponses.Enqueue(ev);
    }

    /// <summary>
    /// 获取待处理的响应事件，调用后会自动清空
    /// </summary>
    public List<MjaiEvent> GetPendingResponses()
    {
        var responses = pendingResponses.ToList();
        pendingResponses.Clear();
        return responses;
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
