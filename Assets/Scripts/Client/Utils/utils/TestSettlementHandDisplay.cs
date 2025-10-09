#if !UNITY_SERVER
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

public class TestSettlementResultsUI : MonoBehaviour
{
    [Header("基础组件")]
    [SerializeField] private SettlementHandDisplay handDisplay;
    [SerializeField] private SettlementPointsView pointsView;

    [Header("手牌示例")]
    [SerializeField] private List<string> mainCodes = new()
    {
        "1m","2m","3m","4m","5m","6m","7m","8m","9m", "5p"
    };

    [SerializeField] private List<string> extraCodes = new()
    {
        "2s","2s","2s"
    };

    [SerializeField] private string pointerCode = "0p";

    [SerializeField] private List<string> doraCodes = new()
    {
        "1z","2z","3z"
    };

    [SerializeField] private List<string> uraDoraCodes = new()
    {
        "4z","5z"
    };

    [Header("结算数值")]
    [SerializeField] private int points = 48000;
    [SerializeField] private int fu = 40;
    [SerializeField] private int han = 13;

    [SerializeField] private string slogan = "光灿役满";

    [SerializeField] private List<string> yakuNames = new()
    {
        "天和","大三元","四暗刻","字一色","小四喜","四杠子","绿一色","清老头","国士无双","九莲宝灯","纯正九莲宝灯", "国士无双十三面"
    };

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.A))
        {
            ShowHandExample();
        }

        if (Input.GetKeyDown(KeyCode.B))
        {
            ShowSettlementSequential();
        }
    }

    private void Reset()
    {
        handDisplay = GetComponentInChildren<SettlementHandDisplay>();
        pointsView = GetComponentInChildren<SettlementPointsView>();
    }

    [ContextMenu("展示手牌示例")]
    private void ShowHandExample()
    {
        if (!handDisplay)
        {
            Debug.LogWarning("TestSettlementResultsUI: 未绑定 SettlementHandDisplay");
            return;
        }

        handDisplay.SetTiles(mainCodes, extraCodes, pointerCode, doraCodes, uraDoraCodes);
        handDisplay.RefreshLayouts();
    }

    [ContextMenu("重置手牌展示")]
    private void ResetHand()
    {
        handDisplay?.Reset();
    }

    [ContextMenu("结算即时展示")]
    private void ShowSettlementImmediate()
    {
        ApplySettlement(false);
    }

    [ContextMenu("结算渐进展示")]
    private void ShowSettlementSequential()
    {
        ApplySettlement(true);
    }

    [ContextMenu("重置结算展示")]
    private void ResetSettlement()
    {
        pointsView?.ResetView();
    }

    private void ApplySettlement(bool sequential)
    {
        if (!pointsView)
        {
            Debug.LogWarning("TestSettlementResultsUI: 未绑定 SettlementPointsView");
            return;
        }

        var yakuList = new List<(string yakuName, int hanValue, bool isYakuman)>(yakuNames.Count);
        foreach (var name in yakuNames)
        {
            bool isYakuman = Random.value > 0.5f;
            int hanValue = isYakuman ? 1 : Random.Range(1, 13);
            yakuList.Add((name, hanValue, isYakuman));
        }

        pointsView.ShowSettlement(
            slogan,
            points,
            fu,
            han,
            yakuList,
            sequential);
    }
}
#endif