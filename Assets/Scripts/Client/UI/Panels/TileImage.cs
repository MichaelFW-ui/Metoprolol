using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using System.Collections;
#if UNITY_EDITOR
using UnityEditor;   // 仅编辑器下有效
#endif

[RequireComponent(typeof(RawImage))]
public class TileImage : MonoBehaviour
{
    [Header("牌图集 / Tile Atlas DB")]
    public TileAtlasDB atlasDB;

    [Header("牌面代号 / Tile Code (e.g., 5m, 1z)")]
    public string code = "5m";

    [Header("只读：麻将牌实例 / Tile Instance")]
    public Tile tile;

    [Header("像素收边 / Edge Shrink (pixels)")]
    [Tooltip("建议 <= 打包 padding/2，例如 padding=4 → 1~2")]
    public int shrinkPixels = 1;

    [Header("只读：当前 UI 宽度 / Current UI Width")]
    public float currentUIWidth;

    [Header("只读：当前像素宽度（纹理像素） / Current Pixel Width")]
    public float currentPixelWidth;

    [Header("宽度变化事件（UI 单位）/ On Width Changed")]
    public UnityEvent<float> onWidthChanged;

    [Header("（可选）布局根，用于强制重建 / Optional Layout Root")]
    public RectTransform layoutRoot;

    private RawImage rawImg;
    private RectTransform rt;

    // —— 防递归/防抖 —— 
    private bool _isApplying = false;
    private float _lastAppliedHeight = -1f;
    private const float EPS = 0.1f;

    void Awake()
    {
        rawImg = GetComponent<RawImage>();
        rt = (RectTransform)transform;
        // 🚫 不再在 Awake 里 Apply（此时布局未完成，rt.rect.height 可能为0）
    }

    void OnEnable()
    {
        // 运行时/编辑器启用时，做一轮“强制布局 → 延迟一帧 → Apply”
        StartCoroutine(ApplyAfterLayoutPass());
    }

    void Start()
    {
        // 再保险：Start之后再来一次（保证父级 Start/布局也跑过）
        StartCoroutine(ApplyAfterLayoutPass());
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (Application.isPlaying) return;

        var raw = GetComponent<RawImage>();
        if (raw == null) return;

        // 延迟到本轮 OnValidate/序列化结束后执行
        EditorApplication.delayCall += () =>
        {
            if (this == null || raw == null) return;
            // 在编辑器下也走一次布局→再Apply
            EditorForceLayoutOnce();
            SafeApply();
        };
    }
#endif

    /// <summary>外部动态换牌</summary>
    public void SetCode(string newCode)
    {
        code = newCode;
        SafeApply();
    }

    /// <summary>父链尺寸发生改变时（例如父布局计算完毕），尝试重算宽度</summary>
    void OnRectTransformDimensionsChange()
    {
        if (!isActiveAndEnabled) return;
        // 只有在高度变化“明显”时才重算，避免无限循环
        float h = rt != null ? rt.rect.height : 0f;
        if (Mathf.Abs(h - _lastAppliedHeight) > EPS)
        {
            SafeApply();
        }
    }

    // —— 布局后再 Apply 的通用流程 —— 

    private IEnumerator ApplyAfterLayoutPass()
    {
        // 强制重建一次布局树（若指定了 layoutRoot 就用它；否则用自己）
        ForceLayoutImmediate(layoutRoot ? layoutRoot : rt);

        // 等待到本帧末尾，保证所有 ContentSizeFitter/LayoutGroup 都跑完
        yield return new WaitForEndOfFrame();

        SafeApply();
    }

    private void SafeApply()
    {
        if (_isApplying) return;
        _isApplying = true;
        try
        {
            Apply();
        }
        finally
        {
            _isApplying = false;
        }
    }

    public void Apply()
    {
        UpdateTileFromCode();

        if (atlasDB == null || atlasDB.atlasTexture == null) return;
        if (rawImg == null) rawImg = GetComponent<RawImage>();
        if (rt == null) rt = (RectTransform)transform;

        rawImg.texture = atlasDB.atlasTexture;

        // 1) 取切片的 UV（含 v 翻转）
        if (!atlasDB.TryGetUVRect(code, out var uv)) return;

        // 2) 可选收边（避免采样到相邻格）
        if (shrinkPixels > 0 && rawImg.texture != null)
            uv = Shrink(uv, rawImg.texture, shrinkPixels);

        rawImg.uvRect = uv;

        // 3) 计算内容宽高（像素），得到宽高比
        float texW = rawImg.texture.width * Mathf.Max(0, uv.width);
        float texH = rawImg.texture.height * Mathf.Max(0, uv.height);
        if (texH <= 0f) texH = 1f;
        float aspect = texW / texH;
        currentPixelWidth = texW;

        // 4) 只改“宽度”：高度由 Vertical 拉伸决定
        float h = Mathf.Max(1f, rt.rect.height);
        float w = h * aspect;

        // 当高度几乎没有准备好（很小/0）时，推迟到下一帧再试
        if (h <= 1.0001f)
        {
            // 再做一次布局并延迟一帧重试
            if (gameObject.activeInHierarchy && enabled)
                StartCoroutine(ApplyAfterLayoutPass());
            return;
        }

        // 仅当宽度确实变化较大时才写回，减少触发链
        float currW = rt.rect.width;
        if (Mathf.Abs(currW - w) > EPS)
        {
            rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, w);
            currentUIWidth = w;
            onWidthChanged?.Invoke(w);
        }

        _lastAppliedHeight = h;
    }

    public static void SortByTile(List<TileImage> tiles)
    {
        if (tiles == null) return;
        tiles.Sort((a, b) =>
        {
            if (ReferenceEquals(a, b)) return 0;
            if (a == null) return 1;
            if (b == null) return -1;
            if (a.tile == null && b.tile == null) return 0;
            if (a.tile == null) return 1;
            if (b.tile == null) return -1;
            return a.tile.CompareTo(b.tile);
        });
    }

    private static Rect Shrink(Rect uv, Texture tex, int px)
    {
        float dx = (float)px / tex.width;
        float dy = (float)px / tex.height;
        var r = uv;
        r.xMin += dx; r.yMin += dy;
        r.xMax -= dx; r.yMax -= dy;
        r.width = Mathf.Max(0f, r.width - 2 * dx);
        r.height = Mathf.Max(0f, r.height - 2 * dy);
        return r;
    }

    private void UpdateTileFromCode()
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            tile = null;
            return;
        }

        try
        {
            tile = new Tile(code);
        }
        catch (Exception ex)
        {
            Debug.LogError($"TileImage: 无法根据 code={code} 创建 Tile。异常: {ex.Message}");
            tile = null;
        }
    }

    // —— 工具：强制一轮布局 —— 
    private static void ForceLayoutImmediate(RectTransform root)
    {
        if (root == null) return;

        // 让 Canvas/布局系统把脏标记的布局立刻算完
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(root);

        // 再跑一次通常更稳（父子都脏时）
        Canvas.ForceUpdateCanvases();
    }

#if UNITY_EDITOR
    // 编辑器下也来一次
    private static void EditorForceLayoutOnce()
    {
        Canvas.ForceUpdateCanvases();
    }
#endif
}
