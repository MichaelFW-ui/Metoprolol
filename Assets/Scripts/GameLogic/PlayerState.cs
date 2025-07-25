using System;
using System.Linq;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using static TileDefs;
#nullable enable


public enum TehaiChangeType
{
    Tsumo,
    Discard,
    FuuroConsume
}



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
    public List<Tile>[] kawa = new List<Tile>[4] { new(), new(), new(), new() };
    public List<Tile>[] kawaOverview = new List<Tile>[4] { new(), new(), new(), new() };
    public List<List<Tile>>[] fuuroOverview = new List<List<Tile>>[4] { new(), new(), new(), new() };
    public List<Tile>[] ankanOverview = new List<Tile>[4] { new(), new(), new(), new() };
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






    public PlayerState(byte playerId)
    {
        if (playerId > 3)
            throw new ArgumentException("player_id must be in [0, 3]");

        this.playerId = playerId;
    }

    public string BriefInfo()
    {
        string waitsStr = "[";
        for (int i = 0; i < waits.Length; i++)
        {
            if (waits[i]) waitsStr += $" {i}";
        }
        waitsStr += " ]";

        string kawaStr = "";
        for (int i = 0; i < 24; i++)
        {
            string row = $"{i,2}.";
            for (int p = 0; p < 4; p++)
            {
                if (i < kawa[p].Count && kawa[p][i] != null)
                    row += $"\t{kawa[p][i]}";
                else
                    row += "\t-";
            }
            kawaStr += row + "\n";
        }

        return $"player (abs): {playerId}\n" +
               $"oya (rel): {relOya}\n" +
               $"kyoku: {bakaze}{kyoku + 1}-{honba}\n" +
               $"turn: {atTurn}\n" +
               $"jikaze: {jikaze}\n" +
               $"score (rel): [{string.Join(", ", scores)}]\n" +
               $"tehai: [{string.Join(", ", tehai)}]\n" +
               $"fuuro: [未实现]\n" +
               $"ankan: [未实现]\n" +
               $"tehai len: {tehaiLenDiv3}\n" +
               $"shanten: {shanten}\n" +
               $"furiten: {atFuriten}\n" +
               $"waits: {waitsStr}\n" +
               $"dora indicators: [{string.Join(", ", doraIndicators)}]\n" +
               $"doras owned: [{string.Join(", ", dorasOwned)}]\n" +
               $"doras seen: {dorasSeen}\n" +
               $"last self tsumo: {lastSelfTsumo}\n" +
               $"last kawa tile: {lastKawaTile}\n" +
               $"tiles left: {tilesLeft}\n" +
               $"kawa:\n{kawaStr}";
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
                    var chi = (ChiEvent)ev;
                    if ((chi.target + 1) % 4 != chi.actor) return false;
                    var chiTile = new Tile(chi.pai);
                    if (lastKawaTile != chiTile) return false;
                    return chi.consumed.All(t => tehai.To34Counts()[new Tile(t).To34Index()] > 0) &&
                           (lastCans.canChiLow || lastCans.canChiMid || lastCans.canChiHigh);

                case MjaiEvent.EventTypes.Pon:
                    var pon = (PonEvent)ev;
                    if (pon.target == pon.actor) return false;
                    var ponTile = new Tile(pon.pai);
                    if (lastKawaTile != ponTile) return false;
                    if (!lastCans.canPon) return false;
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
        int[] scoresAbs = new int[4];
        Array.Copy(scoresRel, scoresAbs, 4);
        Array.Copy(scoresAbs, playerId, scoresRel, 0, 4);
        Rankings r = new Rankings(scoresAbs);
        return r.rankByPlayer[playerId];
    }

    public void StartKyoku(MjaiEvent e)
    {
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
        // tehai = new Tehai();
        Array.Fill(waits, false);
        Array.Fill<byte>(doraFactor, 0);
        Array.Fill<byte>(tilesSeen, 0);
        Array.Fill(akasSeen, false);
        Array.Fill(keepShantenDiscards, false);
        Array.Fill(nextShantenDiscards, false);
        Array.Fill(forbiddenTiles, false);
        Array.Fill(discardedTiles, false);

        tehai = new Tehai(string.Join("", tehais[playerId]));
        this.bakaze = new Tile(bakaze);
        this.honba = honba;
        this.kyotaku = kyotaku;
        this.relOya = (byte)Rel(oya);
        this.jikaze = Tile.From34Index((int)((int)TileDefs._1z.To34Index() + (4 - this.relOya) % 4));
        this.kyoku = (byte)(kyoku - 1);

        this.isAllLast = bakaze switch
        {
            "1z" => false,
            "2z" => this.kyoku == 3,
            _ => true
        };

        this.scores = scoresArray;
        ArrayUtils.RotateLeftInPlace(scores, playerId);

        doraIndicators.Clear();
        Array.Fill(dorasOwned, 0);
        dorasSeen = 0;
        Array.Fill(akasInHand, false);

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

        Array.Fill(riichiDeclared, false);
        Array.Fill(riichiAccepted, false);
        Array.Fill(riichiSutehais, null);

        lastSelfTsumo = null;
        lastKawaTile = null;

        UpdateRank();
        AddDoraIndicator(new Tile(doraMarker));

        foreach (var t in tehais[playerId])
        {
            WitnessTile(t);
            MoveTile(t, TehaiChangeType.Tsumo);
        }

        UpdateShanten();
        UpdateWaitsAndFuriten();
        // PadKawaAtStart();
    }

    public void Tsumo(MjaiEvent e)
    {
        var ev = (TsumoEvent)e;

        byte actor = (byte)ev.Actor()!;
        Tile pai = ev.pai;

        if (tilesLeft <= 0)
        {
            throw new Exception("rule violation: attempt to tsumo from exhausted yama");
        }
        tilesLeft--;

        if (actor != playerId)
        {
            return;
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
            // UpdateShantenDiscards();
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

        kawa[actorRel].Add(pai);
        kawaOverview[actorRel].Add(pai);
        lastKawaTile = pai;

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
                    UpdateShanten();
                }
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
                    // new Tehai(temp34.ToTiles()),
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
        var fullSet = new List<Tile>(consumed);
        fullSet.Add(pai);
        fuuroOverview[actorRel].Add(fullSet);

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
            foreach (var t in fullSet)
            {
                // UpdateDorasOwned(actorRel, t);
                //TODO
            }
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
        chis.Add(new FuuroChi(pai, consumed[0], consumed[0]));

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
        var fullSet = new List<Tile>(consumed);
        fullSet.Add(pai);
        fuuroOverview[actorRel].Add(fullSet);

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
            foreach (var t in fullSet)
            {
                // UpdateDorasOwned(actorRel, t);
                //TODO
            }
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
        pons.Add(new FuuroPon(pai, target));

        if (tehai.To34Counts()[pai.To34Index()] > 0)
        {
            forbiddenTiles[pai.To34Index()] = true;
        }

        UpdateShanten();
        // UpdateShantenDiscards();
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
        var fullSet = new List<Tile>(consumed);
        fullSet.Add(pai);
        fuuroOverview[actorRel].Add(fullSet);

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
            foreach (var t in fullSet)
            {
                UpdateDorasOwned(actorRel, t);
            }
            canWRiichi = false;
            atIppatsu = false;
            return;
        }

        atRinshan = true;
        isMenzen = false;
        tehaiLenDiv3--;

        UpdateDorasOwned(0, pai);
        foreach (var t in consumed)
        {
            MoveTile(t, TehaiChangeType.FuuroConsume);
        }
        minkans.Add(new FuuroKan(pai, target));

        UpdateShanten();
        UpdateWaitsAndFuriten();
    } // end of Daiminkan

    public void Kakan(MjaiEvent e)
    {
        var ev = (KakanEvent)e;
        byte actor = (byte)ev.Actor()!;
        Tile pai = ev.pai;

        int actorRel = Rel(actor);
        foreach (var fuuro in fuuroOverview[actorRel])
        {
            if (fuuro.Count > 0 && fuuro[0].Deaka().Equals(pai.Deaka()))
            {
                fuuro.Add(pai);
                break;
            }
        }

        intermediateKan.Add(pai);
        kansOnBoard++;

        if (actorRel != 0)
        {
            WitnessTile(pai);
            UpdateDorasOwned(actorRel, pai);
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
        var pon = pons.FirstOrDefault(t => t.Tiles[0].To34Index() == pai.To34Index());
        if (pon != null)
        {
            minkans.Add(pon.Kakan());
            pons.Remove(pon);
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
        Tile tile = new(consumed[0].Type, consumed[0].Number, false);
        int actorRel = Rel(actor);

        ankanOverview[actorRel].Add(tile);
        intermediateKan.Add(tile);
        kansOnBoard++;

        canWRiichi = false;
        atIppatsu = false;

        if (actorRel != 0)
        {
            foreach (var t in consumed)
            {
                WitnessTile(t);
                UpdateDorasOwned(actorRel, t);
            }
            return;
        }

        atRinshan = true;
        tehaiLenDiv3--;

        foreach (var t in consumed)
        {
            MoveTile(t, TehaiChangeType.FuuroConsume);
        }
        ankans.Add(new FuuroAnkan(tile));

        if (!riichiAccepted[0])
        {
            UpdateShanten();
            UpdateWaitsAndFuriten();
        }
    } // end of Ankan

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
            ['z'] = 2,
        };
        switch (moveType)
        {
            case TehaiChangeType.Tsumo:
                tehai.To34Counts()[tid]++;
                if (tile.IsAka())
                {
                    akasInHand[typeMap[tile.Type]] = true;
                }
                tehaiLenDiv3++;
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
                tehai.To34Counts()[tid]--;
                tehaiLenDiv3--;
                break;

            case TehaiChangeType.FuuroConsume:
                if (tehai.To34Counts()[tid] <= 0)
                {
                    throw new Exception($"rule violation: no {tile} in tehai to consume");
                }
                tehai.To34Counts()[tid]--;
                break;
        }
    } // end of MoveTile

    public void AddDoraIndicator(Tile tile)
    {
        doraIndicators.Add(tile);
        int doraTid = tile.NextDora().To34Index();
        doraFactor[doraTid]++;
    } // end of AddDoraIndicator

    public void AddDoraIndicator(MjaiEvent mjaiEvent)

    {
        var ev = (DoraEvent)mjaiEvent;
        Tile tile = new(ev.dora_marker);
        doraIndicators.Add(tile);
        int doraTid = tile.NextDora().To34Index();
        doraFactor[doraTid]++;
    } // end of AddDoraIndicator

    public void UpdateShanten()
    {
        var shantenCalculator = new Shanten();
        shanten = shantenCalculator.CalculateShanten(tehai);
    } // end of UpdateShanten

    public void UpdateWaitsAndFuriten()
    {
        Array.Fill(waits, false);
        atFuriten = false;

        var waitsList = AgariCalculator.CalculateWaits(tehai);
        foreach (Tile tid in waitsList)
        {
            waits[tid.To34Index()] = true;
        }
        if (lastKawaTile != null && waits[lastKawaTile.To34Index()])
        {
            atFuriten = true;
        }
    } // end of UpdateWaitsAndFuriten

    public AgariPoint GetAgariPoints(bool isRon, List<Tile> uraIndicators)
    {
        try
        {
            if ((isRon && !lastCans.canRonAgari) || (!isRon && !lastCans.canTsumoAgari))
            {
                throw new InvalidOperationException("Cannot agari in current state");
            }

            // 获取和牌
            Tile winningTile = isRon ? lastKawaTile : lastSelfTsumo;
            if (winningTile == null)
            {
                throw new InvalidOperationException("No winning tile found");
            }

            // 计算基本点数
            var agariCalc = new AgariCalculator(
                tehai,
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
                foreach (var ura in uraIndicators)
                {
                    var nextDora = ura.NextDora();
                    uraDoraCount += tehai.To34Counts()[nextDora.To34Index()];
                }
            }

            return agariCalc.CalculateAgari(additionalHans, dorasOwned[0] + uraDoraCount).GetAgariPoint(relOya == 0);
        }
        catch (Exception ex)
        {
            Debug.LogError($"GetAgariPoints failed: {ex.Message}");
            return new AgariPoint(); // 返回默认值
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
        if (counts[i] > 0) kindCount++;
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

public void UpdateShantenDiscards()
{
    Array.Fill(nextShantenDiscards, false);
    Array.Fill(keepShantenDiscards, false);
    hasNextShantenDiscard = false;

    var tehaiCopy = tehai.To34Counts().ToArray();
    for (int tid = 0; tid < tehaiCopy.Length; tid++)
    {
        if (tehaiCopy[tid] == 0) continue;
        
        tehaiCopy[tid]--;
        var tiles = CountsToTiles(tehaiCopy);
        var shantenAfter = new Shanten().CalculateShanten(new Tehai(tiles));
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
        var tehaiAfter = tehai34.ToArray();
        tehaiAfter[tileId] = 0;
        tehaiAfter[tileId - 1]--;
        tehaiAfter[tileId + 1]--;
        lastCans.canChiMid = tehaiAfter.Any(t => t > 0);
    }

    // 检查高吃
    if (literalNum >= 3 && tehai34[tileId - 2] > 0 && tehai34[tileId - 1] > 0)
    {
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



    public void UpdateDorasOwned(int actorRel, Tile t)
    {
        try
        {
            // 计算当前牌是否是宝牌
            bool isDora = false;
            foreach (var indicator in this.doraIndicators)
            {
                if (t.Equals(indicator.NextDora()))
                {
                    isDora = true;
                    break;
                }
            }

            // 更新该玩家拥有的宝牌数
            if (isDora)
            {
                this.dorasOwned[actorRel]++;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"UpdateDorasOwned failed: {ex.Message}");
        }
    }

    public int CountKans()
    {
        return minkans.Count + ankans.Count;
    }
}
