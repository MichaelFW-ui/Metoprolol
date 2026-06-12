using System;
using System.Linq;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using static TileDefs;
// using UnityEditor.UI;
#nullable enable


public enum TehaiChangeType
{
    Tsumo,
    Discard,
    FuuroConsume
}


/// <summary>
/// Shanten分析：
/// 根据代码内容，我们这样理解：在3N+1手牌的时候，Shanten是必然正确的。
/// 摸牌之后会计算UpdateShantenDiscards，如果是一向听的手牌，摸到的牌可能是进张，获得nextShantenDiscards
/// 也可能是废牌，没有一个nextShantenDiscards。但是注意，还有一种，既不是nextShanten也不是keepShanten，而是倒退向听。
/// 所以代码遇到倒退向听的时候，会重新UpdateShanten。
/// 遇到吃碰杠副露等情况时，会重新UpdateShanten和UpdateShantenDiscards，保持一致性。
/// 所以在手牌3N+1的情况时，Shanten是正确的。
/// 但是手牌在3N+2的情况时，Shanten并不代表最高向听，也不代表最优向听，但是UpdateShantenDiscards之后
/// 得到的结果一定是正确的。
/// </summary>

public class PlayerState
{
    public byte playerId;

    // public byte[] tehai = new byte[34];
    public Tehai tehai = new();
    public bool[] waits = new bool[34];
    public byte[] doraFactor = new byte[34];
    public byte[] tilesSeen = new byte[34];
    public bool[] akasSeen = new bool[3];
    public bool[] keepShantenDiscards = new bool[34];
    public bool[] nextShantenDiscards = new bool[34];
    public bool[] forbiddenTiles = new bool[34];
    public bool[] discardedTiles = new bool[34];

    public Tile? bakaze;
    public Tile? jikaze;
    public byte kyoku;  // starting 0, ending 3
    public byte honba;
    public byte kyotaku;
    public int[] scores = new int[4]; // [0] is current player
    public byte rank;
    public byte relOya;
    public bool isAllLast;
    public List<Tile> doraIndicators = new List<Tile>();



    public ActionCandidate lastCans = new();
    public List<KawaItem>[] kawa = new List<KawaItem>[4] { new(), new(), new(), new() };
    public List<Tile>[] kawaOverview = new List<Tile>[4] { new(), new(), new(), new() };
    public List<Fuuro>[] fuuroOverview = new List<Fuuro>[4] { new(), new(), new(), new() };
    public List<FuuroAnkan>[] ankanOverview = new List<FuuroAnkan>[4] { new(), new(), new(), new() };
    public Tile?[] lastTedashis = new Tile?[4];
    public Tile?[] riichiSutehais = new Tile?[4];
    public bool[] riichiDeclared = new bool[4];
    public bool[] riichiAccepted = new bool[4];
    public bool[] akasInHand = new bool[3];
    public int[] dorasOwned = new int[4];

    public List<FuuroChi> chis = new();
    public List<FuuroPon> pons = new();
    public List<FuuroKan> minkans = new();
    public List<FuuroAnkan> ankans = new();

    public int dorasSeen = 0;
    public int shanten = 0;
    public bool isMenzen = true;
    public bool canWRiichi = true;
    public bool isWRiichi = false;
    public int kansOnBoard = 0;
    public int tehaiLenDiv3 = 4;
    public int tilesLeft = 70;
    public int atTurn = 0;
    public bool hasNextShantenDiscard;
    public bool atIppatsu;
    public bool atFuriten;
    public bool atRinshan;
    public bool toMarkSameCycleFuriten;

    public Tile? lastSelfTsumo = null;
    public Tile? lastKawaTile = null;
    public List<Tile> intermediateKan = new();
    public ChiPon? intermediateChiPon = null;
    public List<Tile> ankanCandidates = new();
    public List<Tile> kakanCandidates = new();
    public bool chankanChance = false;

    public AgariYakuAndDoraResult yaku = new();

    public Rankings rankingsAbs;






    public PlayerState(byte playerId)
    {
        if (playerId > 3)
            throw new ArgumentException("player_id must be in [0, 3]");

        this.playerId = playerId;
    }

    public void GetTehaiAndFuuroOverview(out string tehai, out string fuuro)
    {
        tehai = this.tehai.ToString();

        var segments = new List<string>();

        if (chis.Count > 0)
        {
            segments.AddRange(chis.Select(c => c.ToViewString()));
        }
        if (pons.Count > 0)
        {
            segments.AddRange(pons.Select(p => p.ToViewString(playerId)));
        }
        if (minkans.Count > 0)
        {
            segments.AddRange(minkans.Select(k => k.ToViewString(playerId)));
        }
        if (ankans.Count > 0)
        {
            segments.AddRange(ankans.Select(a => a.ToViewString()));
        }

        fuuro = segments.Count > 0 ? string.Join("", segments) : string.Empty;
    }

    public string BriefInfo()
    {
        // 优化等待牌显示
        string waitsStr = "[";
        for (int i = 0; i < waits.Length; i++)
        {
            if (waits[i]) waitsStr += $" {Tile.From34Index(i)}";
        }
        waitsStr += " ]";

        // 完善副露信息显示
        string fuuroStr = "";
        if (chis.Count > 0)
        {
            fuuroStr += $"Chi: [{string.Join(", ", chis.Select(c => c.ToViewString()))}] ";
        }
        if (pons.Count > 0)
        {
            fuuroStr += $"Pon: [{string.Join(", ", pons.Select(p => p.ToViewString(playerId)))}] ";
        }
        if (minkans.Count > 0)
        {
            fuuroStr += $"Minkan: [{string.Join(", ", minkans.Select(m => m.ToViewString(playerId)))}] ";
        }
        if (fuuroStr == "") fuuroStr = "无";

        // 完善暗杠信息显示
        string ankanStr = ankans.Count > 0
            ? $"[{string.Join(", ", ankans.Select(a => a.ToViewString()))}]"
            : "无";

        // 改进牌河显示格式
        string kawaStr = "";
        int maxKawaLength = kawa.Max(k => k.Count);
        if (maxKawaLength > 0)
        {
            kawaStr += "玩家牌河 (相对位置):\n";
            for (int i = 0; i < maxKawaLength; i++)
            {
                string row = $"{i + 1,2}.";
                for (int p = 0; p < 4; p++)
                {
                    if (i < kawa[p].Count && kawa[p][i] != null)
                    {
                        var item = kawa[p][i];
                        string tileStr = item.sutehai.tile.ToString();
                        if (item.sutehai.isTedashi) tileStr += "*"; // 手出标记
                        if (item.sutehai.isRiichi) tileStr += "R"; // 立直标记
                        row += $"\t{tileStr}";
                    }
                    else
                        row += "\t-";
                }
                kawaStr += row + "\n";
            }
        }
        else
        {
            kawaStr = "牌河为空";
        }

        // 添加更多游戏状态信息
        string gameStateStr = "";
        if (riichiAccepted[0]) gameStateStr += "立直 ";
        if (isWRiichi) gameStateStr += "两立直 ";
        if (atIppatsu) gameStateStr += "一发 ";
        if (isMenzen) gameStateStr += "门清 ";
        if (canWRiichi) gameStateStr += "可两立直 ";
        if (gameStateStr == "") gameStateStr = "无特殊状态";

        string menzenInfo = isMenzen ? "是" : "否";
        string riichiInfo = riichiAccepted[0] ? $"是 (第{riichiSutehais[0]}张)" : "否";

        return $"===== 玩家状态信息 =====\n" +
               $"玩家ID (绝对): {playerId}\n" +
               $"亲家 (相对): {relOya}\n" +
               $"局数: {bakaze}{kyoku + 1}局 {honba}本场\n" +
               $"当前回合: {atTurn}\n" +
               $"自风: {jikaze}\n" +
               $"分数 (相对): [{string.Join(", ", scores)}]\n" +
               $"手牌: [{string.Join(" ", tehai)}]\n" +
               $"副露: {fuuroStr}\n" +
               $"暗杠: {ankanStr}\n" +
               $"手牌组数: {tehaiLenDiv3}\n" +
               $"向听数: {shanten}\n" +
               $"振听: {atFuriten}\n" +
               $"门清: {menzenInfo}\n" +
               $"立直状态: {riichiInfo}\n" +
               $"特殊状态: {gameStateStr}\n" +
               $"听牌: {waitsStr}\n" +
               $"宝牌指示牌: [{string.Join(", ", doraIndicators)}]\n" +
               $"持有宝牌数: [{string.Join(", ", dorasOwned)}]\n" +
               $"已见宝牌: {dorasSeen}\n" +
               $"最后自摸: {lastSelfTsumo}\n" +
               $"最后切牌: {lastKawaTile}\n" +
               $"剩余牌数: {tilesLeft}\n" +
               $"场上杠数: {kansOnBoard}\n" +
               $"供托: {kyotaku}\n" +
               $"\n{kawaStr}";
    }

    public ActionCandidate Update(MjaiEvent mjaiEvent)
    {
        return UpdateWithKeepCans(mjaiEvent, false);
    }

    public ActionCandidate UpdateWithKeepCans(MjaiEvent mjaiEvent, bool keepCansOnAnnounce)
    {
        try
        {
            return UpdateInner(mjaiEvent, keepCansOnAnnounce);
        }
        catch (Exception e)
        {
            throw new Exception($"on event {mjaiEvent}", e);
        }
    }

    public ActionCandidate UpdateInner(MjaiEvent mjaiEvent, bool keepCansOnAnnounce)
    {
        if (!keepCansOnAnnounce || !mjaiEvent.IsInGameAnnounce())
        {
            lastCans = new ActionCandidate
            {
                targetActor = mjaiEvent.Actor() ?? (byte)playerId
            };
            ankanCandidates.Clear();
            kakanCandidates.Clear();
        }

        if (toMarkSameCycleFuriten)
        {
            atFuriten = true;
            toMarkSameCycleFuriten = false;
        }
        if (chankanChance)
        {
            atIppatsu = false;
            chankanChance = false;
        }

        switch (mjaiEvent.Type)
        {
            case MjaiEvent.EventTypes.StartKyoku:
                StartKyoku(mjaiEvent);
                break;
            case MjaiEvent.EventTypes.Tsumo:
                Tsumo(mjaiEvent);
                break;
            case MjaiEvent.EventTypes.Dahai:
                Dahai(mjaiEvent);
                break;
            case MjaiEvent.EventTypes.Chi:
                Chi(mjaiEvent);
                break;
            case MjaiEvent.EventTypes.Pon:
                Pon(mjaiEvent);
                break;
            case MjaiEvent.EventTypes.Daiminkan:
                Daiminkan(mjaiEvent);
                break;
            case MjaiEvent.EventTypes.Kakan:
                Kakan(mjaiEvent);
                break;
            case MjaiEvent.EventTypes.Ankan:
                Ankan(mjaiEvent);
                break;
            case MjaiEvent.EventTypes.Dora:
                AddDoraIndicator(mjaiEvent);
                UpdateDorasOwned(0);
                UpdateDorasOwned(1);
                UpdateDorasOwned(2);
                UpdateDorasOwned(3);
                break;
            case MjaiEvent.EventTypes.Reach:
                Reach(mjaiEvent);
                break;
            case MjaiEvent.EventTypes.ReachAccepted:
                ReachAccepted(mjaiEvent);
                break;
            default:
                break;
        }

        return lastCans;
    }

    public int Rel(byte actor)
    {
        return (actor + 4 - playerId) % 4;
    }


    /// <summary>
    /// 这是检验来自**玩家**的Reaction的。来自系统的，不需要Valid.
    /// </summary>
    /// <param name="ev"></param>
    /// <returns></returns>
    public bool ValidateReaction(MjaiEvent ev)
    {
        try
        {
            if (ev.Actor() != null && ev.Actor() != playerId)
            {
                Debug.LogError($"Actor is {ev.Actor()}, not self ({playerId})");
                return false;
            }

            switch (ev.Type)
            {
                // 出牌时不能返回None
                case MjaiEvent.EventTypes.None:
                    return !lastCans.canDiscard;

                // 反了你了
                case MjaiEvent.EventTypes.StartGame:
                case MjaiEvent.EventTypes.StartKyoku:
                case MjaiEvent.EventTypes.EndGame:
                case MjaiEvent.EventTypes.EndKyoku:
                case MjaiEvent.EventTypes.ReachAccepted:
                    return false;

                case MjaiEvent.EventTypes.Ryukyoku:
                    return lastCans.canRyukyoku;

                case MjaiEvent.EventTypes.Dahai:
                    var dahai = (DahaiEvent)ev;
                    if (!lastCans.canDiscard) return false;
                    var dahaiTile = new Tile(dahai.pai);
                    if (dahai.tsumogiri && lastSelfTsumo != dahaiTile) return false;
                    return tehai.To34Counts()[dahaiTile.To34Index()] > 0;

                case MjaiEvent.EventTypes.Reach:
                    return lastCans.canRiichi;

                case MjaiEvent.EventTypes.Chi:
                    var chicheck = 0;
                    var chi = (ChiEvent)ev;
                    if ((chi.target + 1) % 4 != chi.actor) return false;
                    Debug.Log($"ChiCheck {chicheck++} {chi.pai} {lastKawaTile}");
                    var chiTile = new Tile(chi.pai);
                    if (lastKawaTile!= chiTile) return false;
                    Debug.Log($"ChiCheck {chicheck++}");
                    return chi.consumed.All(t => tehai.To34Counts()[new Tile(t).To34Index()] > 0) &&
                           (lastCans.canChiLow || lastCans.canChiMid || lastCans.canChiHigh);

                case MjaiEvent.EventTypes.Pon:
                    var poncheck = 0;
                    Debug.Log($"PonCheck {poncheck++}");
                    var pon = (PonEvent)ev;
                    if (pon.target == pon.actor) return false;
                    Debug.Log($"PonCheck {poncheck++}");
                    var ponTile = new Tile(pon.pai);
                    if (lastKawaTile != ponTile) return false;
                    Debug.Log($"PonCheck {poncheck++}");
                    if (!lastCans.canPon) return false;
                    Debug.Log($"PonCheck {poncheck++}");
                    return pon.consumed.All(t => tehai.To34Counts()[new Tile(t).To34Index()] > 0);

                case MjaiEvent.EventTypes.Daiminkan:
                    var daiminkan = (DaiminkanEvent)ev;
                    if (daiminkan.target == daiminkan.actor) return false;
                    var daiminkanTile = new Tile(daiminkan.pai);
                    if (lastKawaTile != daiminkanTile) return false;
                    if (!lastCans.canDaiminkan) return false;
                    return daiminkan.consumed.All(t => tehai.To34Counts()[new Tile(t).To34Index()] > 0);

                case MjaiEvent.EventTypes.Kakan:
                    var kakan = (KakanEvent)ev;
                    if (!lastCans.canKakan) return false;
                    var kakanTile = new Tile(kakan.pai);
                    if (!kakanCandidates.Contains(kakanTile.Deaka())) return false;
                    return tehai.To34Counts()[kakanTile.To34Index()] > 0;

                case MjaiEvent.EventTypes.Ankan:
                    var ankan = (AnkanEvent)ev;
                    if (!lastCans.canAnkan) return false;
                    var ankanTile = new Tile(ankan.consumed[0]).Deaka();
                    if (!ankanCandidates.Contains(ankanTile)) return false;
                    return ankan.consumed.All(t => tehai.To34Counts()[new Tile(t).To34Index()] > 0);

                case MjaiEvent.EventTypes.Hora:
                    var hora = (HoraEvent)ev;
                    if (hora.target == playerId)
                        return lastCans.canTsumoAgari;
                    else
                        return lastCans.canRonAgari;

                default:
                    return true;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"ValidateReaction failed: {ex.Message}");
            return false;
        }
    }

    public void UpdateRank()
    {
        rank = (byte)GetRank(scores);
    }

    public int GetRank(int[] scoresRel)
    {
        if (scoresRel == null || scoresRel.Length < 4)
        {
            throw new ArgumentException("scoresRel must contain at least four elements", nameof(scoresRel));
        }

        var scoresAbs = new int[4];
        int len = Math.Min(4, scoresRel.Length);
        for (int offset = 0; offset < len; offset++)
        {
            int absoluteIndex = (playerId + offset) % 4;
            scoresAbs[absoluteIndex] = scoresRel[offset];
        }

        var rankings = new Rankings(scoresAbs);
        rankingsAbs = rankings;
        return rankings.rankByPlayer[playerId];
    }

    public void StartKyoku(MjaiEvent e)
    {
        Debug.Log("Enter StartKyoku");
        var ev = (StartKyokuEvent)e;
        var bakaze = ev.bakaze;
        var doraMarker = ev.dora_marker;
        var kyoku = ev.kyoku;
        var honba = ev.honba;
        var kyotaku = ev.kyotaku;
        var oya = ev.oya;
        var scoresArray = ev.scores;
        var tehais = ev.tehais;

        // Array.Fill<byte>(tehai, 0);
        tehai = new Tehai();
        Array.Fill(waits, false);
        Array.Fill<byte>(doraFactor, 0);
        Array.Fill<byte>(tilesSeen, 0);
        Array.Fill(akasSeen, false);
        Array.Fill(keepShantenDiscards, false);
        Array.Fill(nextShantenDiscards, false);
        Array.Fill(forbiddenTiles, false);
        Array.Fill(discardedTiles, false);

        Debug.Log("StartKyoku 2");
        // tehai = new Tehai(string.Join("", tehais[playerId]));
        // Debug.Log($"StartKyoku 2 {tehai} {tehai.GetTiles().Count} {string.Join("", tehais[playerId])}");
        this.bakaze = new Tile(bakaze);
        this.honba = honba;
        this.kyotaku = kyotaku;
        this.relOya = (byte)Rel(oya);
        this.jikaze = Tile.From34Index((int)((int)TileDefs._1z.To34Index() + (4 - this.relOya) % 4));
        this.kyoku = (byte)(kyoku - 1);
        this.yaku = new();

        // Debug.Log("StartKyoku 2");
        this.isAllLast = bakaze switch
        {
            "1z" => false,
            "2z" => this.kyoku == 3,
            _ => true
        };

        this.scores = new List<int>(scoresArray).ToArray();
        ArrayUtils.RotateLeftInPlace(scores, playerId);

        doraIndicators.Clear();
        Array.Fill(dorasOwned, 0);
        dorasSeen = 0;
        Array.Fill(akasInHand, false);

        // Debug.Log("StartKyoku 2");
        ankanCandidates.Clear();
        kakanCandidates.Clear();
        chankanChance = false;

        atIppatsu = false;
        atRinshan = false;
        atFuriten = false;
        toMarkSameCycleFuriten = false;

        isMenzen = true;
        canWRiichi = true;
        isWRiichi = false;
        chis.Clear();
        pons.Clear();
        minkans.Clear();
        ankans.Clear();

        // Debug.Log("StartKyoku 2");
        kansOnBoard = 0;
        tehaiLenDiv3 = 4;
        hasNextShantenDiscard = false;
        tilesLeft = 70;
        atTurn = 0;

        foreach (var k in kawa) k.Clear();
        Array.Fill(lastTedashis, null);
        foreach (var k in kawaOverview) k.Clear();
        foreach (var k in fuuroOverview) k.Clear();
        foreach (var k in ankanOverview) k.Clear();
        intermediateKan.Clear();
        intermediateChiPon = null;
        Debug.Log("StartKyoku 2");

        Array.Fill(riichiDeclared, false);
        Array.Fill(riichiAccepted, false);
        Array.Fill(riichiSutehais, null);

        lastSelfTsumo = null;
        lastKawaTile = null;

        // Debug.Log($"StartKyoku 2 {tehai} {tehai.GetTiles().Count} {string.Join("", tehais[playerId])}");
        // Debug.Log("StartKyoku 2");
        UpdateRank();
        // Debug.Log("StartKyoku 2");
        AddDoraIndicator(new Tile(doraMarker));
        // Debug.Log("StartKyoku 2");

        foreach (var t in tehais[playerId])
        {
            WitnessTile(t);
            MoveTile(t, TehaiChangeType.Tsumo);
        }
        // Debug.Log("StartKyoku 2");

        Debug.Log($"StartKyoku 2 {tehai} {tehai.GetTiles().Count} {string.Join("", tehais[playerId])}");
        UpdateShanten();
        // Debug.Log("StartKyoku 2");
        UpdateWaitsAndFuriten();
        Debug.Log("StartKyoku 2 END");
        // PadKawaAtStart();
    }

    public void Tsumo(MjaiEvent e)
    {
        var ev = (TsumoEvent)e;

        byte actor = (byte)ev.Actor()!;
        tilesLeft--;
        if (actor != playerId)
        {
            return;
        }
        Tile pai = ev.pai;

        if (tilesLeft < 0)
        {
            throw new Exception("rule violation: attempt to tsumo from exhausted yama");
        }


        atTurn++;
        lastCans.canDiscard = true;
        lastSelfTsumo = pai;
        WitnessTile(pai);
        MoveTile(pai, TehaiChangeType.Tsumo);

        if (canWRiichi)
        {
            lastCans.canRyukyoku = YaokyuuKindCount() >= 9;
        }

        if (!riichiAccepted[0])
        {
            UpdateShantenDiscards();
            //TODO
        }

        if (waits[pai.To34Index()])
        {
            if (isMenzen || riichiAccepted[0] || tilesLeft == 0 || atRinshan || canWRiichi)
            {
                lastCans.canTsumoAgari = true;
            }
            else
            {
                var tehai34 = tehai.To34Index();
                var agariCalc = new AgariCalculator(
                    new Tehai(tehai34.ToTiles()),
                    Tile.From34Index(pai.To34Index()),
                    false,
                    bakaze,
                    jikaze,
                    isMenzen,
                    pons, chis, ankans, minkans
                );
                lastCans.canTsumoAgari = agariCalc.HasYaku();
            }
        }

        if (tilesLeft == 0)
        {
            return;
        }

        if (riichiAccepted[0])
        {
            if (kansOnBoard < 4)
            {
                lastCans.canAnkan = AgariCalculator.CheckAnkanAfterRiichi(
                    tehai,
                    pai,
                    (byte)tehaiLenDiv3,
                    false);
                if (lastCans.canAnkan)
                {
                    ankanCandidates.Add(pai.Deaka());
                }
            }
            return;
        }

        if (kansOnBoard < 4)
        {
            // 手牌中任何牌都可能杠，并不非要是自摸的牌。
            var tehai_34 = tehai.To34Counts();
            for (int tid = 0; tid < tehai_34.Length; tid++)
            {
                int count = tehai_34[tid];
                if (count == 0) continue;
                Tile tile = Tile.From34Index(tid);

                if (count == 4)
                {
                    lastCans.canAnkan = true;
                    ankanCandidates.Add(tile);
                }
                else if (pons.Any(p => p.Tiles[0].To34Index() == tid))
                {
                    lastCans.canKakan = true;
                    kakanCandidates.Add(tile);
                }
            }
        }

        lastCans.canRiichi = isMenzen && tilesLeft >= 4 && scores[0] >= 1000 && (shanten == 0 || (shanten == 1 && hasNextShantenDiscard));
    } // end of Tsumo
    public void Dahai(MjaiEvent e)
    {
        var ev = (DahaiEvent)e;
        byte actor = (byte)ev.Actor()!;
        Tile pai = ev.pai;
        bool tsumogiri = ev.tsumogiri;

        int actorRel = Rel(actor);
        if (actorRel == 0)
        {
            MoveTile(pai, TehaiChangeType.Discard);
        }
        else
        {
            WitnessTile(pai);
        }

        bool isRiichi = riichiDeclared[actorRel] && !riichiAccepted[actorRel];
        var sutehai = new Sutehai(pai, doraFactor[pai.To34Index()] > 0, !tsumogiri, isRiichi);
        var kawaItem = new KawaItem
        {
            kan = new List<Tile>(intermediateKan),
            chiPon = intermediateChiPon,
            sutehai = sutehai
        };
        intermediateKan.Clear();
        intermediateChiPon = null;

        kawa[actorRel].Add(kawaItem);
        kawaOverview[actorRel].Add(pai);
        lastKawaTile = pai;
        Debug.Log($" last kawa tile is {pai}");

        if (!tsumogiri)
        {
            lastTedashis[actorRel] = pai;
        }
        if (isRiichi)
        {
            riichiSutehais[actorRel] = pai;
        }

        if (actorRel == 0)
        {
            Array.Fill(forbiddenTiles, false);
            atRinshan = false;
            atIppatsu = false;
            canWRiichi = false;
            discardedTiles[pai.To34Index()] = true;

            if (!riichiAccepted[0])
            {
                if (nextShantenDiscards[pai.To34Index()])
                {
                    shanten--;
                }
                else if (!keepShantenDiscards[pai.To34Index()])
                {
                    // 实际上分了三种手牌，因为摸牌的时候没有更新shanten
                    // 一向听的手牌摸到废牌，nextshanten为空,keepshanten有若干。如果打出的都不是，那就退向听了。
                    // 所以即使每次摸牌的时候不会UpdateShanten，向听也依然是对的，3N+1时向听绝对是对的。但是3N+2
                    // 不一定。所以要重新考虑怎么用。
                    UpdateShanten();
                }
                Debug.Log($"向听更新为{shanten}");
                UpdateWaitsAndFuriten();
            }
            else if (!atFuriten && waits[pai.To34Index()])
            {
                atFuriten = true;
            }
            return;
        }


        if (!atFuriten && waits[pai.To34Index()])
        {
            if (riichiAccepted[0] || tilesLeft == 0)
            {
                lastCans.canRonAgari = true;
            }
            else
            {
                var agariCalc = new AgariCalculator(
                    tehai + pai,
                    pai,
                    true,
                    bakaze,
                    jikaze,
                    isMenzen,
                    pons, chis, ankans, minkans
                );
                lastCans.canRonAgari = agariCalc.HasYaku();
            }

            if (lastCans.canRonAgari)
            {
                toMarkSameCycleFuriten = true;
            }
            else
            {
                atFuriten = true;
            }
        }

        if (riichiAccepted[0] || tilesLeft == 0)
        {
            // 注意：海底牌不能被鸣牌。
            return;
        }

        if (actorRel == 3 && !pai.IsJihai() && tehaiLenDiv3 > 0)
        {
            SetCanChiFromTile(pai);
        }
        lastCans.canPon = tehai.To34Counts()[pai.To34Index()] >= 2;
        lastCans.canDaiminkan = kansOnBoard < 4 && tehai.To34Counts()[pai.To34Index()] == 3;
    } // end of Dahai

    public void Chi(MjaiEvent e)
    {
        var ev = (ChiEvent)e;
        byte actor = (byte)ev.Actor()!;
        Tile pai = ev.pai;
        Tile[] consumed = Tile.FromArray(ev.consumed.ToArray());

        int actorRel = Rel(actor);
        // var fullSet = new List<Tile>(consumed);
        // fullSet.Add(pai);
        FuuroChi chi = new(pai, consumed[0], consumed[1]);
        fuuroOverview[actorRel].Add(chi);

        intermediateChiPon = new ChiPon
        {
            consumed = consumed,
            targetTile = pai
        };

        if (actorRel != 0)
        {
            foreach (var t in consumed)
            {
                WitnessTile(t);
            }
            UpdateDorasOwned(actorRel);
            //TODO
            canWRiichi = false;
            atIppatsu = false;
            return;
        }

        lastCans.canDiscard = true;
        isMenzen = false;
        tehaiLenDiv3--;
        lastSelfTsumo = null;

        // UpdateDorasOwned(0, pai);
        //TODO
        foreach (var t in consumed)
        {
            MoveTile(t, TehaiChangeType.FuuroConsume);
        }

        int a = consumed[0].To34Index();
        int b = consumed[1].To34Index();
        int min = Math.Min(a, b);
        int max = Math.Max(a, b);
        int deakaTileId = pai.To34Index();
        chis.Add(chi);

        if (tehai.To34Counts()[deakaTileId] > 0)
        {
            forbiddenTiles[deakaTileId] = true;
        }
        if (deakaTileId < min && max % 9 < 8)
        {
            int bigger = max + 1;
            if (tehai.To34Counts()[bigger] > 0)
            {
                forbiddenTiles[bigger] = true;
            }
        }
        else if (deakaTileId > max && min % 9 > 0)
        {
            int smaller = min - 1;
            if (tehai.To34Counts()[smaller] > 0)
            {
                forbiddenTiles[smaller] = true;
            }
        }
        UpdateDorasOwned(0);
        UpdateShanten();
        UpdateShantenDiscards();
    } // end of Chi

    public void Pon(MjaiEvent e)
    {
        var ev = (PonEvent)e;
        byte actor = (byte)ev.Actor()!;
        byte target = ev.target;
        Tile pai = ev.pai;
        Tile[] consumed = Tile.FromArray(ev.consumed.ToArray());

        int actorRel = Rel(actor);
        // var fullSet = new List<Tile>(consumed);
        // fullSet.Add(pai);
        FuuroPon pon = new(pai, consumed[0], consumed[1], target);
        fuuroOverview[actorRel].Add(pon);

        intermediateChiPon = new ChiPon
        {
            consumed = consumed,
            targetTile = pai
        };

        // PadKawaForPonOrDaiminkan(actor, target);
        //TODO

        if (actorRel != 0)
        {
            foreach (var t in consumed)
            {
                WitnessTile(t);
            }
            UpdateDorasOwned(actorRel);
            canWRiichi = false;
            atIppatsu = false;
            return;
        }

        // actorRel == 0, then

        lastCans.canDiscard = true;
        isMenzen = false;
        tehaiLenDiv3--;
        lastSelfTsumo = null;

        //TODO
        foreach (var t in consumed)
        {
            MoveTile(t, TehaiChangeType.FuuroConsume);
        }
        pons.Add(pon);

        if (tehai.To34Counts()[pai.To34Index()] > 0)
        {
            forbiddenTiles[pai.To34Index()] = true;
        }

        UpdateDorasOwned(0);
        UpdateShanten();
        UpdateShantenDiscards();
        //TODO
    } // end of Pon

    public void Daiminkan(MjaiEvent e)
    {
        var ev = (DaiminkanEvent)e;
        byte actor = (byte)ev.Actor()!;
        byte target = ev.target;
        Tile pai = ev.pai;
        Tile[] consumed = Tile.FromArray(ev.consumed.ToArray());

        int actorRel = Rel(actor);
        FuuroKan kan = new(pai, consumed[0], consumed[1], consumed[2], target);
        fuuroOverview[actorRel].Add(kan);

        intermediateKan.Add(pai);
        // PadKawaForPonOrDaiminkan(actor, target);
        //TODO
        kansOnBoard++;

        if (actorRel != 0)
        {
            foreach (var t in consumed)
            {
                WitnessTile(t);
            }
            UpdateDorasOwned(actorRel);
            canWRiichi = false;
            atIppatsu = false;
            return;
        }

        atRinshan = true;
        isMenzen = false;
        tehaiLenDiv3--;

        foreach (var t in consumed)
        {
            MoveTile(t, TehaiChangeType.FuuroConsume);
        }
        minkans.Add(kan);

        UpdateDorasOwned(0);
        UpdateShanten();
        UpdateWaitsAndFuriten();
    } // end of Daiminkan

    public void Kakan(MjaiEvent e)
    {
        var ev = (KakanEvent)e;
        byte actor = (byte)ev.Actor()!;
        Tile pai = ev.pai;

        int actorRel = Rel(actor);
        for (int i = 0; i < fuuroOverview[actorRel].Count; i++)
        {
            var fuuro = fuuroOverview[actorRel][i];

            if (fuuro is FuuroPon pon_ && pon_[0].Deaka().Equals(pai.Deaka()))
            {
                // 用 Pon 的 Kakan 方法生成加杠
                var kakan = pon_.Kakan(pai);

                // 替换原来的 Pon
                fuuroOverview[actorRel][i] = kakan;
                break;
            }
        }


        intermediateKan.Add(pai);
        kansOnBoard++;

        if (actorRel != 0)
        {
            WitnessTile(pai);
            UpdateDorasOwned(actorRel);
            lastKawaTile = pai;

            if (!atFuriten && waits[pai.To34Index()])
            {
                lastCans.canRonAgari = true;
                toMarkSameCycleFuriten = true;
                chankanChance = true;
            }
            else
            {
                atIppatsu = false;
            }

            return;
        }

        atRinshan = true;
        MoveTile(pai, TehaiChangeType.FuuroConsume);
        // 找到与这张加杠牌对应的 Pon（根据 CalledTile 判断）
        var targetPon = pons.FirstOrDefault(t => t.CalledTile.Deaka().Equals(pai.Deaka()));

        if (targetPon != null)
        {
            // 用 Kakan 升级为加杠，传入这次加杠摸到的牌
            var kakan = targetPon.Kakan(pai);
            minkans.Add(kakan);

            // 从 Pon 列表中移除
            pons.Remove(targetPon);
            UpdateDorasOwned(0);
        }


        if (nextShantenDiscards[pai.To34Index()])
        {
            shanten--;
        }
        else if (!keepShantenDiscards[pai.To34Index()])
        {
            UpdateShanten();
        }
        UpdateWaitsAndFuriten();
    } // end of Kakan

    public void Ankan(MjaiEvent e)
    {
        var ev = (AnkanEvent)e;
        byte actor = (byte)ev.Actor()!;
        Tile[] consumed = Tile.FromArray(ev.consumed.ToArray());
        // intermediateKan里面的都是Deaka的
        Tile tile = consumed[0].Deaka();
        int actorRel = Rel(actor);

        FuuroAnkan ankan = new(consumed[0], consumed[1], consumed[2], consumed[3]);
        ankanOverview[actorRel].Add(ankan);
        intermediateKan.Add(tile);
        kansOnBoard++;

        canWRiichi = false;
        atIppatsu = false;


        if (actorRel != 0)
        {
            UpdateDorasOwned(actorRel);
            return;
        }

        atRinshan = true;
        tehaiLenDiv3--;

        foreach (var t in consumed)
        {
            MoveTile(t, TehaiChangeType.FuuroConsume);
        }
        ankans.Add(ankan);

        if (!riichiAccepted[0])
        {
            UpdateShanten();
            UpdateWaitsAndFuriten();
        }
    } // end of Ankan

    /// <summary>
    /// 由于客户端可以连发Mjai了，建议立直的时候连发Reach和Discard.
    /// 或者在MatchCore里面写ReachPending，如果收到了Reach而且ReachPending，则把前端选中的牌打出，Discard.
    /// 都能解决这个问题。
    /// </summary>
    /// <param name="e"></param>
    public void Reach(MjaiEvent e)
    {
        var ev = (ReachEvent)e;
        int actorRel = Rel((byte)ev.Actor()!);
        riichiDeclared[actorRel] = true;
        if (actorRel == 0)
        {
            isWRiichi = canWRiichi;
            lastCans.canDiscard = true;
        }
    } // end of Reach

    public void ReachAccepted(MjaiEvent e)
    {
        var ev = (ReachAcceptedEvent)e;
        int actorRel = Rel((byte)ev.Actor()!);
        riichiAccepted[actorRel] = true;
        scores[actorRel] -= 1000;
        kyotaku++;
        UpdateRank();
        if (actorRel == 0)
        {
            atIppatsu = true;
        }
    } // end of ReachAccepted



    public void WitnessTile(string tile)
    {
        WitnessTile(new Tile(tile));
    }
    public void WitnessTile(byte tile34)
    {
        WitnessTile(Tile.From34Index(tile34));
    }

    public void WitnessTile(Tile tile)
    {


        int tileId = tile.To34Index();
        if (tilesSeen[tileId] >= 4)
        {
            throw new Exception($"rule violation: attempt to witness the fifth {tile}");
        }
        tilesSeen[tileId]++;
        dorasSeen += doraFactor[tileId];

        switch (tile.To34Index())
        {
            case int n when tile.Type == 'm' && tile.IsRed:
                akasSeen[0] = true;
                dorasSeen++;
                break;
            case int n when tile.Type == 'p' && tile.IsRed:
                akasSeen[1] = true;
                dorasSeen++;
                break;
            case int n when tile.Type == 's' && tile.IsRed:
                akasSeen[2] = true;
                dorasSeen++;
                break;
        }
    } // end of WitnessTile

    public void MoveTile(string tile, TehaiChangeType moveType)
    {
        MoveTile(new Tile(tile), moveType);
    }
    public void MoveTile(Tile tile, TehaiChangeType moveType)
    {
        int tid = tile.To34Index();
        Dictionary<char, int> typeMap = new()
        {
            ['m'] = 0,
            ['p'] = 1,
            ['s'] = 2,
        };
        switch (moveType)
        {
            case TehaiChangeType.Tsumo:
                if (tile.IsAka())
                {
                    akasInHand[typeMap[tile.Type]] = true;
                }
                dorasOwned[0] += _CountDorasForTile_akaAndDora(tile);
                // tehai.To34Counts()[tid]++;
                tehai += tile;
                break;

            case TehaiChangeType.Discard:
                if (tile.IsAka() && akasInHand[typeMap[tile.Type]])
                {
                    akasInHand[typeMap[tile.Type]] = false;
                }
                else
                {
                    if (tehai.To34Counts()[tid] <= 0)
                    {
                        throw new Exception($"rule violation: no {tile} in tehai to discard");
                    }
                }
                dorasOwned[0] -= _CountDorasForTile_akaAndDora(tile);
                // tehai.To34Counts()[tid]--;
                tehai -= tile;
                break;

            case TehaiChangeType.FuuroConsume:
                if (tehai.To34Counts()[tid] <= 0)
                {
                    throw new Exception($"rule violation: no {tile} in tehai to consume");
                }
                // tehai.To34Counts()[tid]--;
                tehai -= tile;
                break;
        }
    } // end of MoveTile

    public void AddDoraIndicator(Tile tile)
    {
        doraIndicators.Add(tile);
        int doraTid = tile.NextMaintainType().To34Index();
        doraFactor[doraTid]++;
    } // end of AddDoraIndicator

    public void AddDoraIndicator(MjaiEvent mjaiEvent)

    {
        var ev = (DoraEvent)mjaiEvent;
        Tile tile = new(ev.dora_marker);
        doraIndicators.Add(tile);
        int doraTid = tile.NextMaintainType().To34Index();
        doraFactor[doraTid]++;
    } // end of AddDoraIndicator

    public void UpdateShanten()
    {
        var shantenCalculator = new Shanten();
        shanten = Math.Max(0, shantenCalculator.CalculateShantenAllForState(tehai, tehaiLenDiv3));
        Debug.Log($"向听更新为{shanten}");
    } // end of UpdateShanten

    /// <summary>
    /// 必须在3N+1的长度下使用。
    /// </summary>
    public void UpdateWaitsAndFuriten()
    {
        Debug.Assert(!lastCans.canDiscard, "tehai is not 3n+1");
        Array.Fill(waits, false);
        atFuriten = false;
        if (this.shanten != 0)
            return;

        var counts = tehai.To34Counts();
        var waitsList = new List<Tile>();
        var shantenCalculator = new Shanten();
        for (int tid = 0; tid < counts.Length; tid++)
        {
            if (counts[tid] == 4)
            {
                continue;
            }

            counts[tid]++;
            if (shantenCalculator.CalculateShantenAllForState(counts, tehaiLenDiv3) == Shanten.AGARI_STATE)
            {
                if (discardedTiles[tid])
                {
                    atFuriten = true;
                }

                waits[tid] = true;
                waitsList.Add(Tile.From34Index(tid));
            }
            counts[tid]--;
        }
        Debug.Log($"{String.Join(" ", waitsList)}");
    } // end of UpdateWaitsAndFuriten

    public AgariPoint GetAgariPoints(bool isRon, List<Tile> uraIndicators, out AgariYakuAndDoraResult yakuresult)
    {
        {
            if (tehai == null)
            {
                throw new InvalidOperationException("Tehai is null");
            }
            if (bakaze == null || jikaze == null)
            {
                throw new InvalidOperationException("Bakaze or Jikaze is null");
            }
            if ((isRon && !lastCans.canRonAgari) || (!isRon && !lastCans.canTsumoAgari))
            {
                throw new InvalidOperationException("Cannot agari in current state");
            }

            // 获取和牌
            Tile winningTile = (isRon ? lastKawaTile : lastSelfTsumo)!;
            if (winningTile == null)
            {
                throw new InvalidOperationException("No winning tile found");
            }

            var agariTehai = isRon ? tehai + winningTile : tehai;

            // 计算基本点数
            var agariCalc = new AgariCalculator(
                agariTehai,
                winningTile,
                isRon,
                bakaze,
                jikaze,
                isMenzen,
                pons, chis, ankans, minkans
            );

            // 计算附加番
            int additionalHans = 0;
            if (isRon)
            {
                if (riichiAccepted[0]) additionalHans++; // 立直
                if (isWRiichi) additionalHans++; // 两立直
                if (atIppatsu) additionalHans++; // 一发
                if (tilesLeft == 0) additionalHans++; // 河底捞鱼
                if (chankanChance) additionalHans++; // 抢杠
            }
            else
            {
                if (riichiAccepted[0]) additionalHans++; // 立直
                if (isWRiichi) additionalHans++; // 两立直
                if (atIppatsu) additionalHans++; // 一发
                if (isMenzen) additionalHans++; // 门前清自摸和
                if (tilesLeft == 0 && !atRinshan) additionalHans++; // 海底摸月
                if (atRinshan) additionalHans++; // 岭上开花
            }

            // 计算里宝牌
            int uraDoraCount = 0;
            if (riichiAccepted[0])
            {
                if (uraIndicators != null)
                {
                    foreach (var ura in uraIndicators)
                    {
                        if (ura == null)
                        {
                            Debug.LogWarning("[PlayerState] 计算里宝牌时遇到空指示牌，已跳过。");
                            continue;
                        }

                        var nextDora = ura.NextMaintainType();
                        uraDoraCount += agariTehai.To34Counts()[nextDora.To34Index()];
                    }
                }
            }
            var winningTileDoras = isRon ? _CountDorasForTile_akaAndDora(winningTile) : 0;
            var totalDoras = dorasOwned[0] + winningTileDoras;
            var agari = agariCalc.CalculateAgari(additionalHans, totalDoras + uraDoraCount);
            if (agari == null)
            {
                throw new InvalidOperationException(
                    $"Agari calculation returned null. isRon={isRon}, tehai={agariTehai}, winningTile={winningTile}, " +
                    $"lastCans={lastCans}, additionalHans={additionalHans}, doras={totalDoras}, uraDoras={uraDoraCount}");
            }

            var points = agari.GetAgariPoint(relOya == 0);
            // this.yaku = agariCalc.yaku;
            var aka = GetAkaDoraCount(0) + (isRon && winningTile.IsRed ? 1 : 0);
            this.yaku = AgariYakuAndDoraResult.FromBase(agariCalc.yaku, totalDoras - aka, aka, uraDoraCount);
            this.yaku.Han = agari.Han;
            this.yaku.Fu = agari.Fu;
            if (isRon)
            {
                if (riichiAccepted[0]) yaku.Riichi = true; // 立直
                if (isWRiichi) yaku.DoubleRiichi = true; // 两立直
                if (atIppatsu) yaku.Ippatsu = true; // 一发
                if (tilesLeft == 0) yaku.Houtei = true; // 河底捞鱼
                if (chankanChance) yaku.Chankan = true; // 抢杠
            }
            else
            {
                if (riichiAccepted[0]) yaku.Riichi = true; // 立直
                if (isWRiichi) yaku.DoubleRiichi = true; // 两立直
                if (atIppatsu) yaku.Ippatsu = true; // 一发
                if (isMenzen) yaku.MenzenTsumo = true; // 门前清自摸和
                if (tilesLeft == 0 && !atRinshan) yaku.Haitei = true; // 海底摸月
                if (atRinshan) yaku.RinshanKaihou = true; // 岭上开花
            }
            yakuresult = this.yaku;
            return points;
        }
    }

    public int KansCount()
    {
        return minkans.Count + ankans.Count;
    }

    public int YaokyuuKindCount()
    {
        int kindCount = 0;
        var counts = tehai.To34Counts();
        for (int i = 0; i < counts.Length; i++)
        {
            if (counts[i] > 0 && Tile.From34Index(i).IsYaokyuu()) kindCount++;
        }
        return kindCount;
    }

    private List<Tile> CountsToTiles(int[] counts)
    {
        var tiles = new List<Tile>();
        for (int i = 0; i < counts.Length; i++)
        {
            for (int j = 0; j < counts[i]; j++)
            {
                tiles.Add(Tile.From34Index(i));
            }
        }
        return tiles;
    }

    /// <summary>
    /// 这里要求shanten是摸牌前的shanten.
    /// 弃牌之后是shantenAfter。
    /// 只有shanterAfter < shanten才证明是进项的切牌。
    /// 就算手牌是和牌形，shanten也是等于0. 这时候
    /// </summary>
    public void UpdateShantenDiscards()
    {
        Array.Fill(nextShantenDiscards, false);
        Array.Fill(keepShantenDiscards, false);
        hasNextShantenDiscard = false;

        Debug.Assert(tehai.GetTiles().Count % 3 == 2);
        var tehaiCopy = tehai.To34Counts().ToArray();
        for (int tid = 0; tid < tehaiCopy.Length; tid++)
        {
            if (tehaiCopy[tid] == 0) continue;

            tehaiCopy[tid]--;
            var shantenAfter = new Shanten().CalculateShantenAllForState(tehaiCopy, tehaiLenDiv3);
            tehaiCopy[tid]++;

            if (shantenAfter < shanten)
            {
                nextShantenDiscards[tid] = true;
                hasNextShantenDiscard = true;
            }
            else if (shantenAfter == shanten)
            {
                keepShantenDiscards[tid] = true;
            }
        }
    }

    public void SetCanChiFromTile(Tile tile)
    {
        lastCans.canChiLow = false;
        lastCans.canChiMid = false;
        lastCans.canChiHigh = false;

        int tileId = tile.To34Index();
        int literalNum = tileId % 9 + 1;
        var tehai34 = tehai.To34Counts();

        // 检查低吃
        if (literalNum <= 7 && tehai34[tileId + 1] > 0 && tehai34[tileId + 2] > 0)
        {
            // 要求吃之后有牌打。这里可以放食替的规则。
            var tehaiAfter = tehai34.ToArray();
            tehaiAfter[tileId] = 0;
            tehaiAfter[tileId + 1]--;
            tehaiAfter[tileId + 2]--;
            if (literalNum < 7) tehaiAfter[tileId + 3] = 0;
            lastCans.canChiLow = tehaiAfter.Any(t => t > 0);
        }

        // 检查中吃
        if (literalNum >= 2 && literalNum <= 8 && tehai34[tileId - 1] > 0 && tehai34[tileId + 1] > 0)
        {
            // 要求吃之后有牌打。这里可以放食替的规则。
            var tehaiAfter = tehai34.ToArray();
            tehaiAfter[tileId] = 0;
            tehaiAfter[tileId - 1]--;
            tehaiAfter[tileId + 1]--;
            lastCans.canChiMid = tehaiAfter.Any(t => t > 0);
        }

        // 检查高吃
        if (literalNum >= 3 && tehai34[tileId - 2] > 0 && tehai34[tileId - 1] > 0)
        {
            // 要求吃之后有牌打。这里可以放食替的规则。
            var tehaiAfter = tehai34.ToArray();
            tehaiAfter[tileId] = 0;
            tehaiAfter[tileId - 2]--;
            tehaiAfter[tileId - 1]--;
            if (literalNum > 3) tehaiAfter[tileId - 3] = 0;
            lastCans.canChiHigh = tehaiAfter.Any(t => t > 0);
        }
    }

    public void PadKawaAtStart()
    {
        for (int i = 0; i < 4; i++)
        {
            if (kawa[i].Count == 0)
            {
                kawa[i].AddRange(new Tile[0]);
                kawaOverview[i].AddRange(new Tile[0]);
            }
        }
    } // end of PadKawaAtStart

    private int _CountDorasForTile_akaAndDora(Tile tile)
    {
        if (tile == null)
        {
            throw new ArgumentNullException(nameof(tile));
        }

        int count = tile.IsRed ? 1 : 0;
        foreach (var indicator in doraIndicators)
        {
            if (indicator == null)
            {
                Debug.LogWarning("[PlayerState] 计算宝牌时遇到空指示牌，已跳过。");
                continue;
            }

            // 注意Deaka。
            if (tile.Deaka().Equals(indicator.NextMaintainType()))
            {
                count++;
            }
        }
        return count;
    }


    public void UpdateDorasOwned(int actorRel)
    {
        try
        {
            int doraCount = 0;

            //  1. 统计副露中的所有牌
            for (int i = 0; i < fuuroOverview[actorRel].Count; i++)
            {
                var fuuro = fuuroOverview[actorRel][i];
                foreach (var tile in fuuro)
                {
                    doraCount += _CountDorasForTile_akaAndDora(tile);
                }
            }
            // 1.5统计暗杠中的宝牌
            for (int i = 0; i < ankanOverview[actorRel].Count; i++)
            {
                var fuuro = ankanOverview[actorRel][i];
                foreach (var tile in fuuro)
                {
                    doraCount += _CountDorasForTile_akaAndDora(tile);
                }
            }


            //  2. 如果是自己（actorRel=0），还统计手牌 tehai
            if (actorRel == 0 && tehai != null)
            {
                foreach (var tile in tehai)
                {
                    doraCount += _CountDorasForTile_akaAndDora(tile);
                }
            }

            //  3. 更新宝牌数
            this.dorasOwned[actorRel] = doraCount;
        }
        catch (Exception ex)
        {
            Debug.LogError($"UpdateDorasOwned failed: {ex.Message}");
        }
    }

    public int GetAkaDoraCount(int actorRel)
    {
        try
        {
            int doraCount = 0;

            //  1. 统计副露中的所有牌
            for (int i = 0; i < fuuroOverview[actorRel].Count; i++)
            {
                var fuuro = fuuroOverview[actorRel][i];
                foreach (var tile in fuuro)
                {
                    doraCount += tile.IsRed ? 1 : 0;
                }
            }

            // 1.5 统计Ankan中的牌
            for (int i = 0; i < ankanOverview[actorRel].Count; i++)
            {
                var fuuro = ankanOverview[actorRel][i];
                foreach (var tile in fuuro)
                {
                    doraCount += tile.IsRed ? 1 : 0;
                }
            }

            //  2. 如果是自己（actorRel=0），还统计手牌 tehai
            if (actorRel == 0 && tehai != null)
            {
                foreach (var tile in tehai)
                {
                    doraCount += tile.IsRed ? 1 : 0;
                }
            }

            return doraCount;
        }
        catch (Exception ex)
        {
            Debug.LogError($"GetAkaDoraCount failed: {ex.Message}");
            return -1;
        }
    }

    public int CountKans()
    {
        return minkans.Count + ankans.Count;
    }

    // 应当在3N+2时访问。
    public bool CanDiscardAndRonWaitTileWhileHasYaku(Tile discardTile, Tile ronTile)
    {
        // C#的关键误区：C# 中.Any(x => x)，和.Any()不一样。
        // if (shanten == 1 && nextShantenDiscards[discardTile.To34Index()])
        // // 当前一项听，打出discardTile进向听
        // {

        // 最新注释：已经验证过了，tehai-discardTile是听牌状态，不用验证shanten。
            var agariCalc = new AgariCalculator(
                    tehai - discardTile + ronTile,
                    ronTile,
                    true,
                    bakaze,
                    jikaze,
                    isMenzen,
                    pons, chis, ankans, minkans
                );
            return agariCalc.HasYaku();
        // }
        // else if (shanten == 0 && keepShantenDiscards[discardTile.To34Index()])
        // {
            // 当前听牌，打出这一张维持听牌
            // var agariCalc = new AgariCalculator(
            //         tehai - discardTile + ronTile,
            //         ronTile,
            //         true,
            //         bakaze,
            //         jikaze,
            //         isMenzen,
            //         pons, chis, ankans, minkans
            //     );
            // return agariCalc.HasYaku();
        // }
        // else{ return false; }
    }
}
