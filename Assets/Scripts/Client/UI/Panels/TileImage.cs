using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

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

    private RawImage rawImg;

    void Awake()
    {
        rawImg = GetComponent<RawImage>();
        Apply();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (!Application.isPlaying && GetComponent<RawImage>() != null)
            Apply();
    }
#endif

    /// <summary>外部动态换牌</summary>
    public void SetCode(string newCode)
    {
        code = newCode;
        Apply();
    }

    public void Apply()
    {
        UpdateTileFromCode();

        if (atlasDB == null || atlasDB.atlasTexture == null) return;
        if (rawImg == null) rawImg = GetComponent<RawImage>();
        rawImg.texture = atlasDB.atlasTexture;

        // 1) 取切片的 UV（含 v 翻转）
        if (!atlasDB.TryGetUVRect(code, out var uv)) return;

        // 2) 可选收边（避免采样到相邻格）
        if (shrinkPixels > 0 && rawImg.texture != null)
            uv = Shrink(uv, rawImg.texture, shrinkPixels);

        rawImg.uvRect = uv;

        // 3) 计算内容宽高（像素），得到宽高比
        float texW = rawImg.texture.width  * Mathf.Max(0, uv.width);
        float texH = rawImg.texture.height * Mathf.Max(0, uv.height);
        if (texH <= 0f) texH = 1f;
        float aspect = texW / texH;
        currentPixelWidth = texW;

        // 4) **只改“宽度”**：高度由 Vertical 拉伸（上下偏移）决定
        var rt = (RectTransform)transform;

        // 关键：在 Vertical 拉伸下，用 rt.rect.height 读出“当前高度”
        float h = Mathf.Max(1f, rt.rect.height);
        float w = h * aspect;

        // 注意：只设置 Horizontal 轴的尺寸；Vertical 不改
        rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, w);

        currentUIWidth = w;
        onWidthChanged?.Invoke(w);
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
        r.width  = Mathf.Max(0f, r.width  - 2 * dx);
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
}
