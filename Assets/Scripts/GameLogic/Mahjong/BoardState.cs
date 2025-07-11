using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 表示一局牌的状态，包括轮到谁、是否有人和牌、是否流局等。
/// </summary>
public class BoardState
{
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

    public void AddLog(MjaiEvent ev)
    {
        log.Add(ev);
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
