using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 结算点数界面主控制器，负责役种行、标语以及点符番文本的整体渲染。
/// </summary>
public class SettlementPointsView : MonoBehaviour
{
    [Header("役种行预制体")]
    [SerializeField] private YakuInfoOneLineView yakuLinePrefab;

    [Header("役种锚点（必须 12 项）")]
    [SerializeField] private Transform[] yakuAnchors = new Transform[12];

    [Header("标语文本")]
    [SerializeField] private TMP_Text sloganLabel;

    [Header("点数/符数/番数文本")]
    [SerializeField] private TMP_Text pointLabel;
    [SerializeField] private TMP_Text fuLabel;
    [SerializeField] private TMP_Text hanLabel;

    [Header("逐步展示时每步延迟秒数")]
    [SerializeField] private float stepDelay = 0.35f;

    private readonly List<YakuInfoOneLineView> spawnedYakuViews = new List<YakuInfoOneLineView>(12);
    private Coroutine sequentialRoutine;

    /// <summary>
    /// 完整设置结算信息，并根据 sequential 参数决定展示方式。
    /// </summary>
    public void ShowSettlement(
        string slogan,
        int points,
        int fu,
        int han,
        IReadOnlyList<(string yakuName, int hanValue, bool isYakuman)> yakuInfos,
        bool sequential)
    {
        ResetView();

        if (!yakuLinePrefab)
        {
            Debug.LogError("SettlementPointsView: 缺少 YakuInfoOneLineView 预制体引用。", this);
            return;
        }

        int anchorLength = yakuAnchors?.Length ?? 0;
        int requestedCount = yakuInfos?.Count ?? 0;
        int count = Mathf.Min(anchorLength, requestedCount);
        for (int i = 0; i < count; i++)
        {
            var anchor = yakuAnchors[i];
            if (!anchor) continue;

            var (name, value, isYakuman) = yakuInfos[i];
            var parent = anchor.parent;
            var view = Instantiate(yakuLinePrefab, anchor.position, anchor.rotation, parent);
            view.gameObject.SetActive(true);
            view.SetData(name, value, isYakuman);
            spawnedYakuViews.Add(view);
        }

        if (requestedCount > anchorLength)
        {
            Debug.LogWarning($"SettlementPointsView: 役种数量 {requestedCount} 超过锚点数量 {anchorLength}，多余项已忽略。", this);
        }

        string pointText = points.ToString();
        string fuText = fu.ToString() + "符";
        string hanText = han.ToString() + "番";

        if (sequential)
        {
            PrepareSequentialHiddenState(slogan, pointText, fuText, hanText);
            sequentialRoutine = StartCoroutine(PlaySequentialReveal(slogan, pointText, fuText, hanText));
        }
        else
        {
            ApplyLabel(pointLabel, pointText, true);
            ApplyLabel(fuLabel, fuText, true);
            ApplyLabel(hanLabel, hanText, true);
            bool hasSlogan = !string.IsNullOrWhiteSpace(slogan);
            ApplyLabel(sloganLabel, slogan ?? string.Empty, hasSlogan);
        }
    }

    /// <summary>
    /// 清空所有实例与文本内容。
    /// </summary>
    public void ResetView()
    {
        if (sequentialRoutine != null)
        {
            StopCoroutine(sequentialRoutine);
            sequentialRoutine = null;
        }

        foreach (var view in spawnedYakuViews)
        {
            if (view)
            {
                Destroy(view.gameObject);
            }
        }
        spawnedYakuViews.Clear();

        ClearLabel(pointLabel);
        ClearLabel(fuLabel);
        ClearLabel(hanLabel);
        ApplyLabel(sloganLabel, string.Empty, false);
    }

    private void PrepareSequentialHiddenState(string slogan, string pointText, string fuText, string hanText)
    {
        foreach (var view in spawnedYakuViews)
        {
            if (view)
            {
                view.gameObject.SetActive(false);
            }
        }

        ApplyLabel(pointLabel, pointText, false);
        ApplyLabel(fuLabel, fuText, false);
        ApplyLabel(hanLabel, hanText, false);
        ApplyLabel(sloganLabel, slogan ?? string.Empty, false);
    }

    private IEnumerator PlaySequentialReveal(string slogan, string pointText, string fuText, string hanText)
    {
        foreach (var view in spawnedYakuViews)
        {
            if (!view) continue;
            view.gameObject.SetActive(true);
            yield return new WaitForSeconds(stepDelay);
        }

        ApplyLabel(hanLabel, hanText, true);
        ApplyLabel(fuLabel, fuText, true);
        yield return new WaitForSeconds(stepDelay);

        bool hasSlogan = !string.IsNullOrWhiteSpace(slogan);
        if (hasSlogan)
        {
            ApplyLabel(sloganLabel, slogan ?? string.Empty, true);
            yield return new WaitForSeconds(stepDelay);
        }

        ApplyLabel(pointLabel, pointText, true);
        sequentialRoutine = null;
    }

    private void ApplyLabel(TMP_Text label, string content, bool active)
    {
        if (!label) return;
        label.text = content;
        label.gameObject.SetActive(active);
    }

    private void ClearLabel(TMP_Text label)
    {
        if (!label) return;
        label.text = string.Empty;
        label.gameObject.SetActive(false);
    }
}
