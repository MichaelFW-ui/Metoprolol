using System.Collections.Generic;
using UnityEngine;
using TMPro;

#if !UNITY_SERVER
/// <summary>
/// 展示听牌列表，包含多个单元。
/// </summary>
public class TenpaiListViewOnlyPais : MonoBehaviour
{

    [Header("听牌单元（最多 13 个）")]
    [SerializeField] protected List<TenpaiUnitView> unitViews = new List<TenpaiUnitView>(13);

    [Header("宽度调整目标 (为空则使用自身)")]
    [SerializeField] private RectTransform widthTarget;

    private RectTransform WidthTarget => widthTarget != null ? widthTarget : (RectTransform)transform;

    /// <summary>
    /// 设置听牌结果。
    /// </summary>
    public void SetData(List<Tile> tiles)
    {
        int count = tiles != null ? Mathf.Min(tiles.Count, unitViews.Count) : 0;

        for (int i = 0; i < unitViews.Count; i++)
        {
            var unit = unitViews[i];
            if (!unit)
                continue;

            if (i < count)
            {
                var tile = tiles[i];
                unit.gameObject.SetActive(true);
                unit.SetData(tile, 4, false, true, false);
            }
            else
            {
                unit.gameObject.SetActive(false);
                unit.ResetVisual();
            }
        }

        UpdateWidth(count);
    }


    protected void UpdateWidth(int varietyCount)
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
