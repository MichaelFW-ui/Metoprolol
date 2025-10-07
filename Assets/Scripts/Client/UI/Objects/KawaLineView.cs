using UnityEngine;
using System.Collections.Generic;

[ExecuteAlways]
public sealed class KawaLineView : MonoBehaviour
{
    [SerializeField] private List<TileView> slots = new List<TileView>(); // 行内槽位，Inspector 预填

    [Header("Layout (Z+ 为左, Z- 为右)")]
    [Tooltip("行内从左到右的本地方向，按你要求用 Z-（Vector3.back）")]
    [SerializeField] private Vector3 axisLocal = Vector3.back; // 左→右
    [SerializeField] private float yLift = 0f;                  // 轻微抬高
    [Tooltip("相邻两牌间距（世界单位），为 0 时使用极小 ε 防止粘连闪烁")]
    public float meldSpacing = 0.02f;

    [Header("Rotations (local)")]
    [SerializeField] private Vector3 verticalEuler = Vector3.zero;       // 竖
    [SerializeField] private Vector3 riichiEuler  = new Vector3(0,90,0); // 横（可按你模型调成 -90）

    [Header("Editor Fallback")]
    [SerializeField] private float fallbackWidth = 0.03f;

    [SerializeField, Tooltip("当前已放置数（仅运行时生效）")]
    private int count = 0;

    private readonly List<bool> riichiFlags = new(); // 记录朝向

    public int Capacity => slots.Count;
    public int Count => count;

    void OnEnable()  { Rebuild(); }
#if UNITY_EDITOR
    void OnValidate(){ Rebuild(); }
#endif

    // --------- 运行时 API ----------
    public void ClearAll()
    {
        count = 0;
        riichiFlags.Clear();
        foreach (var tv in slots) if (tv) tv.gameObject.SetActive(!Application.isPlaying);
        Rebuild();
    }

    public TileView AddTile(Tile tile, bool riichi)
    {
        if (count >= slots.Count) return null;
        var tv = slots[count];
        if (!tv) return null;

        tv.gameObject.SetActive(true);
        tv.SetCode(tile.ToString());
        tv.transform.localEulerAngles = riichi ? riichiEuler : verticalEuler;

        riichiFlags.Add(riichi);
        count++;
        Rebuild();
        return tv;
    }

    public bool TakeLastTile()
    {
        if (count <= 0) return false;
        count--;
        var tv = slots[count];
        if (tv) tv.gameObject.SetActive(false);
        if (riichiFlags.Count > 0) riichiFlags.RemoveAt(riichiFlags.Count - 1);
        Rebuild();
        return true;
    }

    public TileView PeekLastTile()
    {
        if (count <= 0) return null;
        return slots[count - 1];
    }

    // --------- 核心排布 ----------
    public void Rebuild()
    {
        if (slots.Count == 0) return;

        // 世界向量
        var axisW = transform.TransformDirection(axisLocal).normalized; // 左→右（Z-）
        var upW   = transform.up;

        // spacing 兜底
        float spacing = (meldSpacing > 0f) ? meldSpacing : 1e-4f;

        // 编辑器：全部显示；运行时：只排 count
        bool editorShowAll = !Application.isPlaying;
        int visibleCount = editorShowAll ? slots.Count : Mathf.Min(count, slots.Count);

        // 可见性 & 朝向
        for (int i = 0; i < slots.Count; i++)
        {
            var tv = slots[i];
            if (!tv) continue;

            if (editorShowAll)
            {
                tv.gameObject.SetActive(true);
                tv.transform.localEulerAngles =
                    (i < count && i < riichiFlags.Count && riichiFlags[i]) ? riichiEuler : verticalEuler;
            }
            else
            {
                bool on = i < visibleCount;
                tv.gameObject.SetActive(on);
                if (on)
                    tv.transform.localEulerAngles =
                        (i < riichiFlags.Count && riichiFlags[i]) ? riichiEuler : verticalEuler;
            }
        }

        // 从 “左边缘起点 = transform.position（Z+）” 开始，沿 axisW（Z-）推进
        Vector3 startLeftWorld = transform.position;
        float cursor = 0f;

        for (int i = 0; i < visibleCount; i++)
        {
            var tv = slots[i];
            if (!tv) continue;

            if (TryMeasureWidthAndPivot(tv.transform, axisW, out float w, out float pivotOff))
            {
                // 左边缘世界点
                Vector3 leftWorld = startLeftWorld + cursor * axisW;
                // 目标中心点 = 左边缘 + (w/2 - pivotOff) * 轴方向 + yLift * up
                Vector3 centerWorld = leftWorld + (0.5f * w - pivotOff) * axisW + yLift * upW;

                tv.transform.position = centerWorld;

                cursor += w + spacing; // 紧密 + 间隔
            }
            else
            {
                // 回退宽度
                float w1 = Mathf.Max(1e-6f, fallbackWidth);
                Vector3 leftWorld = startLeftWorld + cursor * axisW;
                Vector3 centerWorld = leftWorld + 0.5f * w1 * axisW + yLift * upW;
                tv.transform.position = centerWorld;
                cursor += w1+ spacing;
            }
        }
    }

    // --------- 几何测量 ----------
    static bool TryMeasureWidthAndPivot(Transform tr, Vector3 dir, out float width, out float pivotOffset)
    {
        width = 0f; pivotOffset = 0f;
        var rends = tr.GetComponentsInChildren<Renderer>(true);
        if (rends == null || rends.Length == 0) return false;

        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);

        width = ProjectBoundsLengthOnDir(b, dir);
        pivotOffset = Vector3.Dot(b.center - tr.position, dir); // center 相对 pivot 的投影
        return true;
    }

    static float ProjectBoundsLengthOnDir(Bounds b, Vector3 dirN)
    {
        Vector3 e = b.extents, c = b.center;
        float minP = float.PositiveInfinity, maxP = float.NegativeInfinity;
        for (int sx = -1; sx <= 1; sx += 2)
        for (int sy = -1; sy <= 1; sy += 2)
        for (int sz = -1; sz <= 1; sz += 2)
        {
            Vector3 v = c + Vector3.Scale(e, new Vector3(sx, sy, sz));
            float p = Vector3.Dot(v, dirN);
            if (p < minP) minP = p; if (p > maxP) maxP = p;
        }
        return Mathf.Max(0f, maxP - minP);
    }
}
