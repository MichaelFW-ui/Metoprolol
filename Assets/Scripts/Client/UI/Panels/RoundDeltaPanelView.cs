#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 小局结算的点棒增减面板。
/// </summary>
public sealed class RoundDeltaPanelView : MonoBehaviour
{
    [Header("面板根节点（可选）")]
    [SerializeField] private GameObject root;

    [Header("四家子视图")]
    [SerializeField] private List<RoundDeltaPanelOnePlayerView> playerViews = new List<RoundDeltaPanelOnePlayerView>(4);

    [Header("确定按钮（可选）")]
    [SerializeField] private Button confirmButton;

    public event Action Confirmed;

    public bool HasConfirmButton => confirmButton != null;

    private readonly string[] cachedPlayerNames = new string[4];
    private readonly int[] cachedRankings = new int[4];
    private readonly bool[] rankingAvailable = new bool[4];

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

    public void Initialize(IReadOnlyList<string> playerNames, IReadOnlyList<int> rankings)
    {
        CopyPlayerNames(playerNames);
        CopyRankings(rankings);
        ApplyPlayerBasics();
    }

    public void Show(int[] deltas, int[] totals)
    {
        if (root != null && !root.activeSelf)
        {
            root.SetActive(true);
        }

        gameObject.SetActive(true);

        ApplyPlayerBasics();
        ApplyDeltas(deltas);
        ApplyTotals(totals);
    }

    public void Hide()
    {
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

    public void TriggerConfirm()
    {
        HandleConfirmClicked();
    }

    private void CopyPlayerNames(IReadOnlyList<string> playerNames)
    {
        for (int i = 0; i < cachedPlayerNames.Length; i++)
        {
            if (playerNames != null && i < playerNames.Count)
            {
                cachedPlayerNames[i] = playerNames[i] ?? string.Empty;
            }
            else
            {
                cachedPlayerNames[i] = string.Empty;
            }
        }
    }

    private void CopyRankings(IReadOnlyList<int> rankings)
    {
        for (int i = 0; i < cachedRankings.Length; i++)
        {
            if (rankings != null && i < rankings.Count)
            {
                int value = rankings[i];
                cachedRankings[i] = value;
                rankingAvailable[i] = value >= 0;
            }
            else
            {
                cachedRankings[i] = 0;
                rankingAvailable[i] = false;
            }
        }
    }

    private void ApplyPlayerBasics()
    {
        int count = playerViews?.Count ?? 0;
        for (int i = 0; i < count; i++)
        {
            var view = playerViews[i];
            if (!view)
            {
                continue;
            }

            string name = i < cachedPlayerNames.Length ? cachedPlayerNames[i] : string.Empty;
            int? ranking = i < cachedRankings.Length && rankingAvailable[i] ? cachedRankings[i] : (int?)null;
            view.RefreshNameAndRank(name, ranking);
        }
    }

    private void ApplyDeltas(int[] values)
    {
        int count = playerViews?.Count ?? 0;
        int valueCount = values?.Length ?? 0;
        for (int i = 0; i < count; i++)
        {
            var view = playerViews[i];
            if (!view)
            {
                continue;
            }

            int? delta = i < valueCount ? values[i] : (int?)null;
            view.SetDelta(delta);
        }
    }

    private void ApplyTotals(int[] values)
    {
        int count = playerViews?.Count ?? 0;
        int valueCount = values?.Length ?? 0;
        for (int i = 0; i < count; i++)
        {
            var view = playerViews[i];
            if (!view)
            {
                continue;
            }

            int? total = i < valueCount ? values[i] : (int?)null;
            view.SetTotal(total);
        }
    }
}
#endif
