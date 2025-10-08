using System;
using System.Collections.Generic;
using UnityEngine;
using System.Security.Cryptography;

/// <summary>
/// 表示麻将对局的状态，包括分数、配牌、牌山等信息。
/// </summary>
[Serializable]
public class Board
{
    public byte kyoku;       // 局数（0开始）
    public byte honba;       // 本场
    public byte kyotaku;     // 供托棒数
    public int[] scores = new int[4]; // 分数，初始通常为 [25000, 25000, 25000, 25000]

    public List<Tile>[] haipai = new List<Tile>[4]; // 每人13张牌
    public List<Tile> yama = new();                 // 牌山（剩余摸牌）
    public List<Tile> rinshan = new();              // 岭上牌
    public List<Tile> doraIndicators = new();       // 宝牌指示牌
    public List<Tile> uraIndicators = new();        // 立直时额外翻开的指示牌

    public Board(byte kyoku, byte honba, byte kyotaku, int[] scores)
    {
        this.kyoku = kyoku;
        this.honba = honba;
        this.kyotaku = kyotaku;
        this.scores = (int[])scores.Clone();
        for (int i = 0; i < 4; i++)
            haipai[i] = new List<Tile>(13);
    }

    /// <summary>
    /// 从种子初始化整个局，包括洗牌、配牌、宝牌等。
    /// </summary>
    public void InitFromSeed(ulong nonce, ulong key)
    {
        // 模拟 Rust 的 SHA3 + RNG
        byte[] seedInput = new byte[18];
        BitConverter.GetBytes(nonce).CopyTo(seedInput, 0);
        BitConverter.GetBytes(key).CopyTo(seedInput, 8);
        seedInput[16] = kyoku;
        seedInput[17] = honba;

        byte[] hash = Sha256(seedInput); // TODO: 可替换为真正的 SHA3 实现
        System.Random rng = new System.Random(BitConverter.ToInt32(hash, 0));

        List<Tile> deck = TileUtils.CreateFullDeck(); // 包含136张牌的完整牌组
        TileUtils.Shuffle(deck, rng);

        for (int i = 0; i < 4; i++)
            haipai[i] = deck.GetRange(i * 13, 13);

        int idx = 13 * 4;
        rinshan = deck.GetRange(idx, 4); idx += 4;
        doraIndicators = deck.GetRange(idx, 5); idx += 5;
        uraIndicators = deck.GetRange(idx, 5); idx += 5;
        yama = deck.GetRange(idx, 70); idx += 70;

        Debug.Assert(idx == deck.Count, "Tile count mismatch after init");
    }

    /// <summary>
    /// 将当前 board 封装为完整游戏状态（BoardState）。
    /// </summary>
    public BoardState IntoState()
    {
        var state = new BoardState();
        state.board = this;
        state.oya = (byte)(kyoku % 4);
        state.playerStates = new PlayerState[4];
        for (int i = 0; i < 4; i++)
            state.playerStates[i] = new PlayerState((byte)i);
        state.doraIndicatorsFull = new List<Tile>(doraIndicators);
        return state;
    }

    private byte[] Sha256(byte[] input)
    {
        using var sha = SHA256.Create();
        return sha.ComputeHash(input);
    }
}
