#if !UNITY_SERVER
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 小局结算面板中，负责展示单个玩家的姓名、点数变化、累计分数与排名。
/// </summary>
public sealed class RoundDeltaPanelOnePlayerView : MonoBehaviour
{
    [Header("玩家名称文本")]
    [SerializeField] private TMP_Text playerNameLabel;

    [Header("点棒增减文本")]
    [SerializeField] private TMP_Text deltaLabel;

    [Header("最新总分文本")]
    [SerializeField] private TMP_Text totalLabel;

    [Header("排名文本")]
    [SerializeField] private TMP_Text rankingLabel;
    [Header("排名文本string")]
    [SerializeField] private List<string> rankingText = new()
    {
        "壹位", "贰位", "叁位", "肆位"
    };

    public void SetPlayerName(string name)
    {
        if (!playerNameLabel)
        {
            return;
        }

        playerNameLabel.text = name ?? string.Empty;
    }

    public void SetRanking(int? ranking)
    {
        if (!rankingLabel)
        {
            return;
        }

        if (ranking.HasValue && ranking.Value >= 0)
        {
            rankingLabel.gameObject.SetActive(true);
            rankingLabel.text = rankingText[ranking.Value];
        }
        else
        {
            rankingLabel.gameObject.SetActive(false);
        }
    }

    public void SetDelta(int? delta)
    {
        if (!deltaLabel)
        {
            return;
        }

        if (delta.HasValue)
        {
            deltaLabel.gameObject.SetActive(true);
            deltaLabel.text = FormatDelta(delta.Value);
        }
        else
        {
            deltaLabel.gameObject.SetActive(false);
        }
    }

    public void SetTotal(int? total)
    {
        if (!totalLabel)
        {
            return;
        }

        if (total.HasValue)
        {
            totalLabel.gameObject.SetActive(true);
            totalLabel.text = total.Value.ToString();
        }
        else
        {
            totalLabel.gameObject.SetActive(true);
            totalLabel.text = "0";
        }
    }

    public void RefreshNameAndRank(string name, int? ranking)
    {
        SetPlayerName(name);
        SetRanking(ranking);
    }

    private static string FormatDelta(int value)
    {
        return value > 0 ? $"+{value}" : value.ToString();
    }
}
#endif
