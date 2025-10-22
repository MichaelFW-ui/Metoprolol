#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 和牌结算面板：展示获胜者手牌与役种信息。
/// </summary>
public sealed class SeisanPanelView : MonoBehaviour
{
    // 将来有用别删。
    [SerializeField] private Image kanban;
    [SerializeField] private GameObject root;
    [SerializeField] private SettlementHandDisplay hand;

    [Header("结算点数组件")]
    [SerializeField] private SettlementPointsView pointsView;

    [Header("确定按钮（可选）")]
    [SerializeField] private Button confirmButton;

    public event Action Confirmed;

    public bool HasConfirmButton => confirmButton != null;

    private void OnEnable()
    {
        if (confirmButton != null)
        {
            confirmButton.onClick.AddListener(HandleConfirmClicked);
        }
    }

    private void OnDisable()
    {
        if (confirmButton != null)
        {
            confirmButton.onClick.RemoveListener(HandleConfirmClicked);
        }
    }

    public void Show(
        IReadOnlyList<string> mainHandCodes,
        IReadOnlyList<string> fuuroCodes,
        string winningTile,
        IReadOnlyList<string> doraIndicators,
        IReadOnlyList<string> uraDoraIndicators,
        string slogan,
        int points,
        int fu,
        int han,
        IReadOnlyList<(string name, int hanValue, bool isYakuman)> yakuInfos)
    {
        if (hand != null)
        {
            hand.SetTiles(
                CopyToList(mainHandCodes),
                CopyToList(fuuroCodes),
                winningTile,
                CopyToList(doraIndicators),
                CopyToList(uraDoraIndicators));
        }

        if (pointsView != null)
        {
            pointsView.ShowSettlement(
                slogan,
                points,
                fu,
                han,
                yakuInfos,
                sequential: true);
        }

        if (root != null && !root.activeSelf)
        {
            root.SetActive(true);
        }

        gameObject.SetActive(true);
    }

    public void TriggerConfirm()
    {
        HandleConfirmClicked();
    }

    public void Hide()
    {
        if (hand != null)
        {
            hand.Reset();
        }
        if (pointsView != null)
        {
            pointsView.ResetView();
        }

        if (root != null)
        {
            root.SetActive(false);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    private void HandleConfirmClicked()
    {
        Confirmed?.Invoke();
    }

    private static List<string> CopyToList(IReadOnlyList<string> source)
    {
        if (source == null || source.Count == 0)
        {
            return new List<string>();
        }

        var list = new List<string>(source.Count);
        for (int i = 0; i < source.Count; i++)
        {
            list.Add(source[i]);
        }
        return list;
    }
}
#endif
