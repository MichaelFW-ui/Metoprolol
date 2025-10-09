#if !UNITY_SERVER
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 结算画面的手牌展示：主手牌、可选副露、指示牌。
/// </summary>
public class SettlementHandDisplay : MonoBehaviour
{
    [Header("主手牌槽位（从左到右）")]
    [SerializeField] private List<TileImage> mainHandTiles = new List<TileImage>();

    [Header("副露/补充槽位（从左到右）")]
    [SerializeField] private List<TileImage> extraTiles = new List<TileImage>();

    [Header("结算指示牌")]
    [SerializeField] private TileImage pointerTile;

    [Header("宝牌指示器")]
    [SerializeField] private DoraIndicatorUI doraIndicator;
    [SerializeField] private DoraIndicatorUI uraDoraIndicator;

    [Header("是否在SetTiles后强制刷新布局")]
    [SerializeField] private bool forceRebuildLayout = true;

    /// <summary>
    /// 按顺序填入手牌、补充牌、指示牌与宝牌信息。
    /// </summary>
    public void SetTiles(
        List<string> mainCodes,
        List<string> extraCodes,
        string pointerCode,
        List<string> doraCodes,
        List<string> uraDoraCodes)
    {
        ApplyTileList(mainHandTiles, mainCodes);
        ApplyTileList(extraTiles, extraCodes);
        ApplyPointer(pointerCode);
        ApplyDoraIndicators(doraIndicator, doraCodes);
        ApplyDoraIndicators(uraDoraIndicator, uraDoraCodes);

        if (forceRebuildLayout)
            RefreshLayouts();
    }

    /// <summary>
    /// 恢复默认显隐：主手牌显示、额外手牌隐藏、指示牌显示。
    /// </summary>
    public void Reset()
    {
        SetListActive(mainHandTiles, true);
        SetListActive(extraTiles, false);
        if (pointerTile)
        {
            pointerTile.gameObject.SetActive(true);
        }
        ApplyDoraIndicators(doraIndicator, null);
        ApplyDoraIndicators(uraDoraIndicator, null);
        if (forceRebuildLayout)
            RefreshLayouts();
    }

    private static void ApplyTileList(List<TileImage> targets, List<string> codes)
    {
        if (targets == null || targets.Count == 0) return;

        int count = codes?.Count ?? 0;
        for (int i = 0; i < targets.Count; i++)
        {
            var tileImage = targets[i];
            if (!tileImage) continue;

            if (i < count && !string.IsNullOrEmpty(codes[i]))
            {
                tileImage.SetCode(codes[i]);
                tileImage.gameObject.SetActive(true);
            }
            else
            {
                tileImage.gameObject.SetActive(false);
            }
        }
    }

    private void ApplyPointer(string pointerCode)
    {
        if (!pointerTile) return;

        if (!string.IsNullOrEmpty(pointerCode))
        {
            pointerTile.SetCode(pointerCode);
            pointerTile.gameObject.SetActive(true);
        }
        else
        {
            pointerTile.gameObject.SetActive(false);
        }
    }

    private static void ApplyDoraIndicators(DoraIndicatorUI indicator, List<string> codes)
    {
        if (!indicator)
        {
            return;
        }

        indicator.SetDoraIndicators(codes);
    }

    private static void SetListActive(List<TileImage> targets, bool active)
    {
        if (targets == null) return;
        foreach (var tileImage in targets)
        {
            if (!tileImage) continue;
            tileImage.gameObject.SetActive(active);
        }
    }

    /// <summary>
    /// 强制刷新所有父布局（避免 Unity 的延迟布局问题）。
    /// </summary>
    public void RefreshLayouts()
    {
        Canvas.ForceUpdateCanvases();

        foreach (var layout in GetComponentsInParent<HorizontalLayoutGroup>())
            LayoutRebuilder.ForceRebuildLayoutImmediate(layout.GetComponent<RectTransform>());

        foreach (var layout in GetComponentsInParent<VerticalLayoutGroup>())
            LayoutRebuilder.ForceRebuildLayoutImmediate(layout.GetComponent<RectTransform>());
    }
}
#endif