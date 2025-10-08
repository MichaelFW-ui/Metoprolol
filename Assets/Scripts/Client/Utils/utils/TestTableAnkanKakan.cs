using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed class TestTableAnkanKakan : MonoBehaviour
{
    [Header("引用")]
    [SerializeField] private TableView tableView;

    [Header("配置")]
    [SerializeField] private int selfSeat = 0;
    [SerializeField] private int upperSeat = 3;
    [SerializeField] private string baseHandString = "1m1m2m3m4m5m6m7m5s5s5s4p4p";
    [SerializeField] private string ponTileCode = "4p";
    [SerializeField] private string kakanDrawCode = "4p";
    [SerializeField] private string ankanTileCode = "5s";
    [SerializeField] private string finalDrawCode = "9p";

    private enum DemoState
    {
        Reset,
        OpponentDiscard,
        SelfPon,
        SelfDiscard,
        DrawForKakan,
        PerformKakan,
        DrawForAnkan,
        PerformAnkan,
        DrawFinal,
        FinalDiscard
    }

    private DemoState currentState = DemoState.Reset;
    private readonly List<string> handCodes = new();
    private PlayerTehaiView selfTehaiView;
    private KawaView selfKawaView;
    private KawaView upperKawaView;
    private string lastDrawCode;

    void Start()
    {
        EnsureRefs();
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Space))
            return;

        if (!EnsureRefs())
            return;

        AdvanceState();
    }

    private void AdvanceState()
    {
        switch (currentState)
        {
            case DemoState.Reset:
                PerformReset();
                currentState = DemoState.OpponentDiscard;
                break;
            case DemoState.OpponentDiscard:
                PerformOpponentDiscard();
                currentState = DemoState.SelfPon;
                break;
            case DemoState.SelfPon:
                PerformSelfPon();
                currentState = DemoState.SelfDiscard;
                break;
            case DemoState.SelfDiscard:
                PerformSelfDiscard();
                currentState = DemoState.DrawForKakan;
                break;
            case DemoState.DrawForKakan:
                PerformDraw(kakanDrawCode);
                currentState = DemoState.PerformKakan;
                break;
            case DemoState.PerformKakan:
                PerformKakan();
                currentState = DemoState.DrawForAnkan;
                break;
            case DemoState.DrawForAnkan:
                PerformDraw(ankanTileCode);
                currentState = DemoState.PerformAnkan;
                break;
            case DemoState.PerformAnkan:
                PerformAnkan();
                currentState = DemoState.DrawFinal;
                break;
            case DemoState.DrawFinal:
                PerformDraw(finalDrawCode);
                currentState = DemoState.FinalDiscard;
                break;
            case DemoState.FinalDiscard:
                PerformFinalDiscard();
                currentState = DemoState.Reset;
                break;
            default:
                currentState = DemoState.Reset;
                break;
        }
    }

    private void PerformReset()
    {
        handCodes.Clear();
        handCodes.AddRange(ParseHandString(baseHandString));

        var table = (ITableView)tableView;
        tableView.ClearMelds(selfSeat);
        selfKawaView?.ClearAll();
        upperKawaView?.ClearAll();

        lastDrawCode = null;
        table.SetTehaiOnTable(selfSeat, BuildTehaiFromCodes(handCodes).GetTiles());
        selfTehaiView?.ConformLast();
    }

    private void PerformOpponentDiscard()
    {
        if (upperKawaView == null)
            return;

        upperKawaView.AddTile(new Tile(ponTileCode), false);
    }

    private void PerformSelfPon()
    {
        var pon = new FuuroPon(new Tile(ponTileCode), new Tile(ponTileCode), new Tile(ponTileCode), upperSeat);
        ((ITableView)tableView).AddFuuro(selfSeat, pon);
        upperKawaView?.TakeLastTile();

        RemoveTileCode(ponTileCode);
        RemoveTileCode(ponTileCode);
    }

    private void PerformSelfDiscard()
    {
        int index = 0;
        if (handCodes.Count == 0)
            return;

        ((ITableView)tableView).DahaiTehai(selfSeat, index, false, false, null);
        handCodes.RemoveAt(index);
    }

    private void PerformDraw(string code)
    {
        if (string.IsNullOrEmpty(code))
            return;

        var tehai = BuildTehaiFromCodes(handCodes);
        tableView.TsumoTile(selfSeat, tehai.GetTiles(), new Tile(code));
        handCodes.Add(code);
        lastDrawCode = code;
    }

    private void PerformKakan()
    {
        int fromPlayer = tableView.GetPonFrom(selfSeat, new Tile(ponTileCode));
        var tiles = new List<Tile>
        {
            new Tile(ponTileCode),
            new Tile(ponTileCode),
            new Tile(kakanDrawCode)
        };
        var kan = new FuuroKan(new Tile(ponTileCode), tiles, fromPlayer, true);
        ((ITableView)tableView).AddFuuro(selfSeat, kan);
        RemoveTileCode(kakanDrawCode);
        lastDrawCode = null;
    }

    private void PerformAnkan()
    {
        var extractedCodes = TakeTileCodes(ankanTileCode, 4);
        if (extractedCodes.Count < 4)
        {
            Debug.LogWarning($"[TestTableAnkanKakan] 暗杠牌不足: {ankanTileCode}", this);
            return;
        }

        var tiles = extractedCodes.Select(code => new Tile(code)).ToArray();
        var ankan = new FuuroAnkan(tiles[0], tiles[1], tiles[2], tiles[3]);
        ((ITableView)tableView).AddFuuro(selfSeat, ankan);
        foreach (var code in extractedCodes)
        {
            RemoveTileCode(code);
        }
        lastDrawCode = null;
    }

    private void PerformFinalDiscard()
    {
        if (handCodes.Count == 0)
            return;

        int index = handCodes.FindIndex(code => code != lastDrawCode);
        if (index < 0)
            index = 0;

        ((ITableView)tableView).DahaiTehai(selfSeat, index, false, false, null);
        handCodes.RemoveAt(index);
        lastDrawCode = null;
    }

    private bool EnsureRefs()
    {
        if (!tableView)
        {
            Debug.LogWarning("[TestTableAnkanKakan] TableView 未设置", this);
            return false;
        }

        selfTehaiView = tableView.GetPlayerTehaiView(selfSeat);
        selfKawaView = tableView.GetKawaView(selfSeat);
        upperKawaView = tableView.GetKawaView(upperSeat);

        if (!selfTehaiView)
        {
            Debug.LogWarning("[TestTableAnkanKakan] 未找到自己的手牌视图", this);
            return false;
        }

        if (!upperKawaView)
        {
            Debug.LogWarning("[TestTableAnkanKakan] 未找到上家牌河视图", this);
            return false;
        }

        return true;
    }

    private static IEnumerable<string> ParseHandString(string src)
    {
        if (string.IsNullOrEmpty(src))
            yield break;

        for (int i = 0; i + 1 < src.Length; i += 2)
        {
            yield return src.Substring(i, 2);
        }
    }

    private static Tehai BuildTehaiFromCodes(IEnumerable<string> codes)
    {
        var tiles = codes.Select(code => new Tile(code));
        return new Tehai(tiles);
    }

    private void RemoveTileCode(string code)
    {
        int idx = handCodes.FindIndex(c => c == code);
        if (idx >= 0)
        {
            handCodes.RemoveAt(idx);
            return;
        }

        try
        {
            var target = new Tile(code).Deaka().ToString();
            idx = handCodes.FindIndex(c => new Tile(c).Deaka().ToString() == target);
            if (idx >= 0)
            {
                handCodes.RemoveAt(idx);
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[TestTableAnkanKakan] 移除牌失败 {code}: {ex.Message}", this);
        }
    }

    private List<string> TakeTileCodes(string code, int count)
    {
        var results = new List<string>(count);
        Tile target;
        try
        {
            target = new Tile(code).Deaka();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[TestTableAnkanKakan] 解析牌失败 {code}: {ex.Message}", this);
            return results;
        }

        foreach (var current in handCodes)
        {
            try
            {
                if (new Tile(current).Deaka().ToString() == target.ToString())
                {
                    results.Add(current);
                    if (results.Count == count)
                        break;
                }
            }
            catch
            {
                // 忽略非法牌码
            }
        }

        return results;
    }
}
