using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerStateManager : MonoBehaviour
{
    public int playerId;

    // 手牌（34种牌型数量）
    public int[] tehai = new int[34];

    // 可听牌（等待区）
    public bool[] waits = new bool[34];

    // 河牌（每个玩家）
    public List<string>[] kawa = new List<string>[4];

    // 玩家副露（吃、碰、杠）
    public List<List<string>>[] furos = new List<List<string>>[4];

    // 座风/场风等
    public string bakaze;
    public string jikaze;

    // 分数信息（与自己对齐）
    public int[] scores = new int[4];

    // 其他状态
    public int kyoku;
    public int honba;
    public int kyotaku;
    public int oya;
    public int tilesLeft;

    // 上一次自摸的牌
    public string lastDrawnTile;

    // 最新合法行动（如 ActionCandidate）
    public ActionCandidate lastCandidate;

    void Awake()
    {
        for (int i = 0; i < 4; i++)
        {
            kawa[i] = new List<string>();
            furos[i] = new List<List<string>>();
        }
    }

    public void OnReceiveMjaiEvent(Dictionary<string, object> evt)
    {
        string type = evt["type"].ToString();
        switch (type)
        {
            case "tsumo":
                HandleTsumo(evt);
                break;
            case "dahai":
                HandleDahai(evt);
                break;
            case "chi":
            case "pon":
            case "ankan":
            case "daiminkan":
            case "kakan":
                HandleFuuro(evt);
                break;
            case "hora":
                HandleHora(evt);
                break;
            case "ryukyoku":
                HandleRyukyoku(evt);
                break;
            case "start_kyoku":
                HandleStartKyoku(evt);
                break;
        }
    }
    void HandleTsumo(Dictionary<string, object> evt)
    {
        int actor = Convert.ToInt32(evt["actor"]);
        string tile = evt["pai"].ToString();
        if (actor == playerId)
        {
            lastDrawnTile = tile;
            // 可选择加入 tehai[]
            Debug.Log($"玩家 {actor} 摸牌: {tile}");
        }
        else
        {
            // 其他玩家摸牌不可见
        }
    }

    void HandleDahai(Dictionary<string, object> evt)
    {
        int actor = Convert.ToInt32(evt["actor"]);
        string tile = evt["pai"].ToString();
        // TODO
    }
    void HandleFuuro(Dictionary<string, object> evt)
    {
        int actor = Convert.ToInt32(evt["actor"]);
        string tile = evt["pai"].ToString();
        // TODO
    }

    void HandleHora(Dictionary<string, object> evt)
    {
        int actor = Convert.ToInt32(evt["actor"]);
        string tile = evt["pai"].ToString();
        // TODO
    }

    void HandleRyukyoku(Dictionary<string, object> evt)
    {
        int actor = Convert.ToInt32(evt["actor"]);
        string tile = evt["pai"].ToString();
        // TODO
    }
    
    void HandleStartKyoku(Dictionary<string, object> evt)
    {
        int actor = Convert.ToInt32(evt["actor"]);
        string tile = evt["pai"].ToString();
        // TODO
    }
    
    
}
