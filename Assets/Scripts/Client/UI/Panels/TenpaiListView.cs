using System.Collections.Generic;
using UnityEngine;
using TMPro;

#if !UNITY_SERVER
/// <summary>
/// 展示听牌列表，包含多个单元以及无役提示。
/// </summary>
public sealed class TenpaiListView : TenpaiListViewOnlyPais
{
    [System.Serializable]
    public struct TenpaiCandidate
    {
        public Tile tile;
        public int remain;

        public bool hasYaku;

        public TenpaiCandidate(Tile tile, int remain, bool hasYaku)
        {
            this.tile = tile;
            this.remain = remain;
            this.hasYaku = hasYaku;
        }
    }


    [Header("无役提示文本")]
    [SerializeField] private TMP_Text noYakuLabel;


    /// <summary>
    /// 设置听牌结果。
    /// </summary>
    public void SetData(List<TenpaiCandidate> candidates, bool isFuriten)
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
                unit.SetData(candidate.tile, candidate.remain, isFuriten, candidate.hasYaku);
            }
            else
            {
                unit.gameObject.SetActive(false);
                unit.ResetVisual();
            }
        }
        UpdateWidth(count);
    }

    public new void SetData(List<Tile> tiles)
    {
        Debug.LogWarning("本次调用无效。");
    }

}
#endif
