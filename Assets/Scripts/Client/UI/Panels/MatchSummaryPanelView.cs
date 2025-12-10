#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 对局结束后的总结面板。
/// </summary>
public sealed class MatchSummaryPanelView : MonoBehaviour
{
    [Header("面板根节点（可选）")]
    [SerializeField] private GameObject root;

    [Header("四家玩家名称文本（可选）")]
    [SerializeField] private List<TMP_Text> playerNameLabels = new List<TMP_Text>(4);

    [Header("四家最终分数文本")]
    [SerializeField] private List<TMP_Text> finalScoreLabels = new List<TMP_Text>(4);
    [Header("四家PT变化文本")]
    [SerializeField] private List<TMP_Text> finalPTLabels = new List<TMP_Text>(4);

    [Header("确定按钮（可选）")]
    [SerializeField] private Button confirmButton;
    
    [SerializeField] private Image kanban;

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

    public void Show(IReadOnlyList<string> playerNames, IReadOnlyList<int> finalScores)
    {
        // TODO 没有实现PT的变化。事实上根本就没有去学会PT计算公式啊！
        if (root != null && !root.activeSelf)
        {
            root.SetActive(true);
        }

        gameObject.SetActive(true);

        Apply(playerNameLabels, playerNames, string.Empty);
        Apply(finalScoreLabels, finalScores, 0);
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

    private static void Apply(IList<TMP_Text> labels, IReadOnlyList<string> values, string fallback)
    {
        if (labels == null)
        {
            return;
        }

        for (int i = 0; i < labels.Count; i++)
        {
            var label = labels[i];
            if (!label)
            {
                continue;
            }

            if (values != null && i < values.Count)
            {
                label.gameObject.SetActive(true);
                label.text = values[i] ?? fallback;
            }
            else
            {
                label.gameObject.SetActive(true);
                label.text = fallback;
            }
        }
    }

    private static void Apply(IList<TMP_Text> labels, IReadOnlyList<int> values, int fallback)
    {
        if (labels == null)
        {
            return;
        }

        for (int i = 0; i < labels.Count; i++)
        {
            var label = labels[i];
            if (!label)
            {
                continue;
            }

            if (values != null && i < values.Count)
            {
                label.gameObject.SetActive(true);
                label.text = values[i].ToString();
            }
            else
            {
                label.gameObject.SetActive(true);
                label.text = fallback.ToString();
            }
        }
    }
}
#endif
