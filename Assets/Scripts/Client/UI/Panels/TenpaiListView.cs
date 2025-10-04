using System.Collections.Generic;
using UnityEngine;
using TMPro;

#if !UNITY_SERVER
/// <summary>
/// 展示听牌列表，包含多个单元以及无役提示。
/// </summary>
public sealed class TenpaiListView : MonoBehaviour
{
    [System.Serializable]
    public struct TenpaiCandidate
    {
        public Tile tile;
        public int remain;

        public TenpaiCandidate(Tile tile, int remain)
        {
            this.tile = tile;
            this.remain = remain;
        }
    }

    [Header("听牌单元（最多 13 个）")]
    [SerializeField] private List<TenpaiUnitView> unitViews = new List<TenpaiUnitView>(13);

    [Header("无役提示文本")]
    [SerializeField] private TMP_Text noYakuLabel;

    [Header("宽度调整目标 (为空则使用自身)")]
    [SerializeField] private RectTransform widthTarget;

    private RectTransform WidthTarget => widthTarget != null ? widthTarget : (RectTransform)transform;

    /// <summary>
    /// 设置听牌结果。
    /// </summary>
    public void SetData(List<TenpaiCandidate> candidates, bool isNoYaku, bool isFuriten)
    {
        int count = candidates != null ? Mathf.Min(candidates.Count, unitViews.Count) : 0;

        for (int i = 0; i < unitViews.Count; i++)
        {
            var unit = unitViews[i];
            if (!unit)
                continue;

            if (i < count)
            {
                var candidate = candidates[i];
                unit.gameObject.SetActive(true);
                unit.SetData(candidate.tile, candidate.remain, isFuriten);
            }
            else
            {
                unit.gameObject.SetActive(false);
                unit.ResetVisual();
            }
        }

        if (noYakuLabel != null)
        {
            noYakuLabel.gameObject.SetActive(isNoYaku);
        }

        UpdateWidth(count);
    }

    public void UpdateNoYaku(bool isNoYaku)
    {
        if (noYakuLabel != null)
        {
            noYakuLabel.gameObject.SetActive(isNoYaku);
        }
    }

    private void UpdateWidth(int varietyCount)
    {
        var target = WidthTarget;
        if (target == null)
            return;
        if (varietyCount < 2)
            varietyCount = 2;
        float width = 133.33f * varietyCount + 166.67f;
        target.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
    }
}
#endif
