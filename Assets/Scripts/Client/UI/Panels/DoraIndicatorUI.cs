using System.Collections.Generic;
using UnityEngine;

#if !UNITY_SERVER
/// <summary>
/// DoraIndicatorUI 用于展示最多五个宝牌指示牌，未提供的位置会使用占位符码 "0z"。
/// </summary>
public sealed class DoraIndicatorUI : MonoBehaviour
{
    private const string FallbackCode = "0z";
    private const int SlotCount = 5;

    [Header("宝牌指示器槽位（从左到右，共五个）")]
    [SerializeField] private TileImage[] indicatorSlots = new TileImage[SlotCount];

    /// <summary>
    /// 接收宝牌指示牌列表，依序更新槽位，缺少的槽位会使用 "0z"。
    /// </summary>
    public void SetDoraIndicators(IReadOnlyList<string> codes)
    {
        if (indicatorSlots == null || indicatorSlots.Length == 0)
        {
            return;
        }

        int providedCount = codes != null ? Mathf.Min(codes.Count, SlotCount) : 0;

        for (int i = 0; i < indicatorSlots.Length; i++)
        {
            var slot = indicatorSlots[i];
            if (!slot)
            {
                continue;
            }

            string targetCode = i < providedCount && !string.IsNullOrEmpty(codes[i])
                ? codes[i]
                : FallbackCode;

            slot.SetCode(targetCode);
        }
    }

    /// <summary>
    /// 兼容使用 List<string> 的调用。
    /// </summary>
    public void SetDoraIndicators(List<string> codes)
    {
        SetDoraIndicators((IReadOnlyList<string>)codes);
    }
}
#endif
