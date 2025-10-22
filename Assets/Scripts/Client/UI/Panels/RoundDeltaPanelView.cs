#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 小局结算的点棒增减面板。
/// </summary>
public sealed class RoundDeltaPanelView : MonoBehaviour
{
    [Header("面板根节点（可选）")]
    [SerializeField] private GameObject root;

    [Header("每家的点棒增减文本")]
    [SerializeField] private List<TMP_Text> deltaLabels = new List<TMP_Text>(4);

    [Header("每家的最新总分文本")]
    [SerializeField] private List<TMP_Text> totalLabels = new List<TMP_Text>(4);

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

    public void Show(int[] deltas, int[] totals)
    {
        if (root != null && !root.activeSelf)
        {
            root.SetActive(true);
        }

        gameObject.SetActive(true);

        Apply(deltaLabels, deltas, FormatDelta);
        Apply(totalLabels, totals, value => value.ToString());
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

    private static void Apply(IList<TMP_Text> labels, int[] values, Func<int, string> formatter)
    {
        if (labels == null)
        {
            return;
        }

        int count = labels.Count;
        int valueCount = values?.Length ?? 0;
        for (int i = 0; i < count; i++)
        {
            var label = labels[i];
            if (!label)
            {
                continue;
            }

            if (i < valueCount)
            {
                label.gameObject.SetActive(true);
                label.text = formatter != null ? formatter(values[i]) : values[i].ToString();
            }
            else
            {
                label.gameObject.SetActive(false);
            }
        }
    }

    private static string FormatDelta(int value)
    {
        if (value > 0)
        {
            return $"+{value}";
        }

        return value.ToString();
    }
}
#endif
