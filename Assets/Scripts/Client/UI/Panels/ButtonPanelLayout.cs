using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum ButtonType { Riichi, Ryukyoku, Cancel, Chi, Pon, Kan, Tsumo, Ron, Skip }

[Serializable]
public class ButtonEntry
{
    public ButtonType type;
    public GameObject buttonGO;
}

public class ButtonPanelLayout : MonoBehaviour
{
    [Header("按显示顺序拖入所有 Anchor（index=0 是第一个）")]
    public RectTransform[] anchors;

    [Header("登记场景中的按钮对象")]
    public List<ButtonEntry> buttons = new();

    [Header("布局规则库（仅 Exact 匹配）")]
    public ButtonLayoutDatabase layoutDB;

    [Header("没命中时的回退顺序（留空=按 available 的枚举顺序）")]
    public List<ButtonType> fallbackOrder = new();

    /// <summary>根据当前可用按钮集合刷新布局。</summary>
    public void ApplyLayout(IEnumerable<ButtonType> available)
    {
        var avail = new HashSet<ButtonType>(available);

        // 1) 全部先隐藏
        foreach (var e in buttons) if (e?.buttonGO) e.buttonGO.SetActive(false);

        // 2) 找到与“出现按钮集合”Exact 相等的 preset（忽略 anchorIndex）
        var preset = FindExactPreset(avail);

        if (preset != null)
        {
            // 2a) 命中：按映射一对一落位
            foreach (var pl in preset.map)
            {
                if (!avail.Contains(pl.type)) continue; // 理论上应都在，防御一下
                int ai = Mathf.Clamp(pl.anchorIndex, 0, anchors.Length - 1);

                var entry = buttons.FirstOrDefault(b => b.type == pl.type);
                if (entry?.buttonGO == null) continue;

                Place(entry.buttonGO, anchors[ai]);
            }
        }
        else
        {
            // 2b) 未命中：顺排落位（从左到右）
            IEnumerable<ButtonType> order = (fallbackOrder.Count > 0)
                ? fallbackOrder.Where(avail.Contains)
                : avail;

            int i = 0;
            foreach (var t in order)
            {
                if (i >= anchors.Length) break;
                var entry = buttons.FirstOrDefault(b => b.type == t);
                if (entry?.buttonGO == null) continue;

                Place(entry.buttonGO, anchors[i]);
                i++;
            }
        }
    }

    private ButtonLayoutPreset FindExactPreset(HashSet<ButtonType> avail)
    {
        if (layoutDB == null || layoutDB.presets == null) return null;

        foreach (var p in layoutDB.presets)
        {
            if (p == null || p.map == null) continue;
            // 这条规则里“出现的按钮集合”
            var set = new HashSet<ButtonType>(p.map.Select(m => m.type));
            if (set.SetEquals(avail)) return p;   // Exact：集合相等（忽略 anchorIndex）
        }
        return null;
    }

    private void Place(GameObject go, RectTransform anchor)
    {
        var rt = go.transform as RectTransform;
        go.SetActive(true);
        rt.SetParent(anchor, worldPositionStays: false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;
    }
}
