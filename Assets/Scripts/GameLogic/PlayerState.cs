using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;


public class Sutehai
{
    public Tile tile;
    public bool isDora;
    public bool isTedashi;
    public bool isRiichi;

    public override string ToString()
    {
        string dora = isDora ? "!" : "";
        string tedashi = isTedashi ? "" : "^";
        string riichi = isRiichi ? "|" : "";
        return tile.ToString() + dora + tedashi + riichi;
    }
}

public class ChiPon
{
    public Tile[] consumed = new Tile[2];
    public Tile targetTile;

    public override string ToString()
    {
        return $"({consumed[0]}{consumed[1]}+{targetTile})";
    }
}

public class KawaItem
{
    public ChiPon chiPon; // nullable
    public List<Tile> kan = new List<Tile>();
    public Sutehai sutehai;

    public override string ToString()
    {
        string result = "";
        if (kan.Count > 0)
        {
            result += "{" + string.Join("", kan) + "}";
        }
        if (chiPon != null)
        {
            result += chiPon.ToString();
        }
        result += sutehai.ToString();
        return result;
    }
}

public class ActionCandidate
{
    public bool canDiscard;
    public bool canChiLow;
    public bool canChiMid;
    public bool canChiHigh;
    public bool canPon;
    public bool canDaiminkan;
    public bool canKakan;
    public bool canAnkan;
    public bool canRiichi;
    public bool canTsumoAgari;
    public bool canRonAgari;
    public bool canRyukyoku;
    public byte targetActor;

    public bool CanChi => canChiLow || canChiMid || canChiHigh;
    public bool CanKan => canDaiminkan || canKakan || canAnkan;
    public bool CanAgari => canTsumoAgari || canRonAgari;
    public bool CanPass => CanChi || canPon || canDaiminkan || canRonAgari;
    public bool CanAct => canDiscard || CanChi || canPon || CanKan || canRiichi || CanAgari || canRyukyoku;

    public override string ToString()
    {
        return $"[Discard: {canDiscard}, ChiLow: {canChiLow}, ChiMid: {canChiMid}, ChiHigh: {canChiHigh}, Pon: {canPon}, Daiminkan: {canDaiminkan}, Kakan: {canKakan}, Ankan: {canAnkan}, Riichi: {canRiichi}, Tsumo: {canTsumoAgari}, Ron: {canRonAgari}, Ryukyoku: {canRyukyoku}, Actor: {targetActor}]";
    }
}
public class PlayerState
{
    public byte playerId;

    public byte[] tehai = new byte[34];
    public bool[] waits = new bool[34];
    public byte[] doraFactor = new byte[34];
    public byte[] tilesSeen = new byte[34];
    public bool[] akasSeen = new bool[3];
    public bool[] keepShantenDiscards = new bool[34];
    public bool[] nextShantenDiscards = new bool[34];
    public bool[] forbiddenTiles = new bool[34];
    public bool[] discardedTiles = new bool[34];

    public Tile bakaze;
    public Tile jikaze;
    public byte kyoku;
    public byte honba;
    public byte kyotaku;
    public int[] scores = new int[4];
    public byte rank;
    public byte oya;
    public bool isAllLast;
    public List<Tile> doraIndicators = new List<Tile>();

    public List<List<KawaItem?>> kawa = new List<List<KawaItem?>>()
    {
        new List<KawaItem?>(new KawaItem?[24]),
        new List<KawaItem?>(new KawaItem?[24]),
        new List<KawaItem?>(new KawaItem?[24]),
        new List<KawaItem?>(new KawaItem?[24])
    };

    public Sutehai?[] lastTedashis = new Sutehai?[4];
    public Sutehai?[] riichiSutehais = new Sutehai?[4];

    public List<Tile>[] kawaOverview = {
        new List<Tile>(), new List<Tile>(), new List<Tile>(), new List<Tile>()
    };

    public List<List<Tile>>[] fuuroOverview = {
        new List<List<Tile>>(), new List<List<Tile>>(), new List<List<Tile>>(), new List<List<Tile>>()
    };

    public List<Tile>[] ankanOverview = {
        new List<Tile>(), new List<Tile>(), new List<Tile>(), new List<Tile>()
    };

    public bool[] riichiDeclared = new bool[4];
    public bool[] riichiAccepted = new bool[4];

    public byte atTurn;
    public byte tilesLeft;
    public List<Tile> intermediateKan = new List<Tile>();
    public ChiPon? intermediateChiPon;

    public sbyte shanten;

    public Tile? lastSelfTsumo;
    public Tile? lastKawaTile;
    public ActionCandidate lastCans;

    public List<Tile> ankanCandidates = new List<Tile>();
    public List<Tile> kakanCandidates = new List<Tile>();
    public bool chankanChance;

    public bool canWRiichi;
    public bool isWRiichi;
    public bool atRinshan;
    public bool atIppatsu;
    public bool atFuriten;
    public bool toMarkSameCycleFuriten;

    public byte kansOnBoard;

    public bool isMenzen;
    public List<byte> chis = new List<byte>();
    public List<byte> pons = new List<byte>();
    public List<byte> minkans = new List<byte>();
    public List<byte> ankans = new List<byte>();

    public byte[] dorasOwned = new byte[4];
    public byte dorasSeen;
    public bool[] akasInHand = new bool[3];

    public byte tehaiLenDiv3;
    public bool hasNextShantenDiscard;

    public PlayerState(byte playerId)
    {
        if (playerId > 3)
            throw new ArgumentException("player_id must be in [0, 3]");

        this.playerId = playerId;
    }

    public bool Update(MjaiEvent ev)
    {
        return false;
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
               $"oya (rel): {oya}\n" +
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
}