// 文件名：TileInteractable.cs
// 作用：给 TileImage 增加“像 Button 一样”的悬停与点击交互，且只在 RawImage 的非透明像素上响应。
// 依赖：同物体上需有 TileImage（RawImage 版本）。
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Vector2 = UnityEngine.Vector2;

[RequireComponent(typeof(TileImage))]
[RequireComponent(typeof(RawImage))]
public class TileInteractable : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler,
    ISelectHandler, IDeselectHandler, ISubmitHandler,
    ICanvasRaycastFilter                                  // ✅ 新增：像素级命中过滤
{
    [Header("悬停上浮像素 / Hover Lift (px)")]
    public float hoverLiftPx = 8f;

    [Header("悬停缩放 / Hover Scale")]
    public float hoverScale = 1.05f;

    [Header("动画时长 / Anim Duration (s)")]
    public float animDuration = 0.12f;

    [Header("悬停时置顶（同级）/ Bring To Front On Hover")]
    public bool bringToFront = true;

    [Header("是否可交互 / Interactable")]
    public bool interactable = true;

    [Header("规则禁用 / Banned By Rules")]
    public bool bannedByRules = false;

    [Header("事件：点击（回传 code）/ On Click (code)")]
    public UnityEvent<string> onClickCode;

    [Header("事件：点击（回传 code+顺序）/ On Click (code + index)")]
    public UnityEvent<string, int> onClickCodeWithIndex;

    [Header("事件：悬停进入（回传 code）/ On Hover Enter (code)")]
    public UnityEvent<string> onHoverEnterCode;

    [Header("事件：悬停离开（回传 code）/ On Hover Exit (code)")]
    public UnityEvent<string> onHoverExitCode;

    [Header("可选：高亮颜色（Alpha 保持）/ Optional: Highlight Tint")]
    public bool useHighlightTint = false;
    public Color hoverTint = new Color(1f, 1f, 1f, 1f);
    public Color normalTint = new Color(1f, 1f, 1f, 1f);

    // === 新增：透明度命中过滤配置 ===
    [Header("像素命中过滤 / Alpha Hit Test")]
    [Tooltip("只在 RawImage 的非透明像素上响应 UI 事件")]
    public bool alphaHitTest = true;

    [Range(0f, 1f)]
    [Tooltip("Alpha 阈值（≥该阈值才算命中）")]
    public float alphaThreshold = 0.1f;

    [Tooltip("Texture2D 不可读时是否直接放行（true：放行；false：屏蔽）")]
    public bool passWhenTextureNotReadable = true;

    private TileImage tileImage;
    private RawImage rawImage;
    private RectTransform rt;

    private Vector2 baseAnchoredPos;
    private Vector3 baseScale;
    private int originalSiblingIndex;
    private Coroutine animCo;
    private Color originalColor;
    private int orderIndex = -1;

    public int OrderIndex => orderIndex;

    void Awake()
    {
        tileImage = GetComponent<TileImage>();
        rawImage  = GetComponent<RawImage>();
        rt        = GetComponent<RectTransform>();
        if (rawImage)
            originalColor = rawImage.color;

        Reinitialize();
    }

    public void Reinitialize()
    {
        if (!rt) rt = GetComponent<RectTransform>();

        baseAnchoredPos = rt.anchoredPosition;
        baseScale = rt.localScale;
        originalSiblingIndex = rt.GetSiblingIndex();

        if (bringToFront)
            rt.SetSiblingIndex(originalSiblingIndex);

        ApplyCurrentTint();
    }

    public void SetInteractable(bool value)
    {
        interactable = value;
        ApplyCurrentTint();
    }

    public void SetBannedByRules(bool value)
    {
        bannedByRules = value;
        ApplyCurrentTint();
    }

    public void SetOrderIndex(int index)
    {
        orderIndex = Mathf.Max(-1, index);
    }

    private void ApplyCurrentTint()
    {
        if (!rawImage) return;

        if (bannedByRules)
        {
            rawImage.color = new Color(normalTint.r * 0.35f, normalTint.g * 0.35f, normalTint.b * 0.35f, normalTint.a);
            return;
        }

        if (useHighlightTint)
        {
            var c = interactable ? normalTint : new Color(normalTint.r * 0.5f, normalTint.g * 0.5f, normalTint.b * 0.5f, normalTint.a);
            rawImage.color = c;
            return;
        }

        rawImage.color = originalColor;
    }

    // ---------------- 事件接口 ----------------
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!interactable || bannedByRules) return;
        if (bringToFront) rt.SetSiblingIndex(rt.parent.childCount - 1);
        PlayAnim(baseAnchoredPos + new Vector2(0f, hoverLiftPx), baseScale * hoverScale);
        if (useHighlightTint) rawImage.color = hoverTint;

        onHoverEnterCode?.Invoke(tileImage != null ? tileImage.code : string.Empty);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!interactable || bannedByRules) return;
        if (bringToFront) rt.SetSiblingIndex(originalSiblingIndex);
        PlayAnim(baseAnchoredPos, baseScale);
        if (useHighlightTint) rawImage.color = normalTint;

        onHoverExitCode?.Invoke(tileImage != null ? tileImage.code : string.Empty);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!interactable || bannedByRules) return;
        ClickBump();
        InvokeClickEvents();
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (!interactable || bannedByRules) return;
        if (bringToFront) rt.SetSiblingIndex(rt.parent.childCount - 1);
        PlayAnim(baseAnchoredPos + new Vector2(0f, hoverLiftPx), baseScale * hoverScale);
        if (useHighlightTint) rawImage.color = hoverTint;
        onHoverEnterCode?.Invoke(tileImage != null ? tileImage.code : string.Empty);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        if (!interactable || bannedByRules) return;
        if (bringToFront) rt.SetSiblingIndex(originalSiblingIndex);
        PlayAnim(baseAnchoredPos, baseScale);
        if (useHighlightTint) rawImage.color = normalTint;
        onHoverExitCode?.Invoke(tileImage != null ? tileImage.code : string.Empty);
    }

    public void OnSubmit(BaseEventData eventData)
    {
        if (!interactable || bannedByRules) return;
        ClickBump();
        InvokeClickEvents();
    }

    // ---------------- 动画实现 ----------------
    private void PlayAnim(Vector2 targetPos, Vector3 targetScale)
    {
        if (animCo != null) StopCoroutine(animCo);
        animCo = StartCoroutine(AnimRoutine(targetPos, targetScale));
    }

    private IEnumerator AnimRoutine(Vector2 targetPos, Vector3 targetScale)
    {
        Vector2 fromPos = rt.anchoredPosition;
        Vector3 fromScale = rt.localScale;
        float t = 0f;
        float dur = Mathf.Max(0.01f, animDuration);

        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / dur;
            float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            rt.anchoredPosition = Vector2.LerpUnclamped(fromPos, targetPos, u);
            rt.localScale       = Vector3.LerpUnclamped(fromScale, targetScale, u);
            yield return null;
        }

        rt.anchoredPosition = targetPos;
        rt.localScale       = targetScale;
        animCo = null;
    }

    private void InvokeClickEvents()
    {
        string code = tileImage != null ? tileImage.code : string.Empty;
        onClickCode?.Invoke(code);
        onClickCodeWithIndex?.Invoke(code, orderIndex);
    }

    private void ClickBump()
    {
        if (!gameObject.activeInHierarchy) return;
        if (animCo != null) StopCoroutine(animCo);
        animCo = StartCoroutine(ClickBumpRoutine());
    }

    private IEnumerator ClickBumpRoutine()
    {
        // 压下→回弹到“悬停状态”
        Vector3 pressedScale = baseScale * (hoverScale * 0.97f);
        Vector2 pressedPos   = baseAnchoredPos + new Vector2(0f, hoverLiftPx * 0.85f);

        Vector2 fromPos = rt.anchoredPosition;
        Vector3 fromScale = rt.localScale;

        float downDur = animDuration * 0.4f;
        float upDur   = animDuration * 0.6f;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / downDur;
            float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            rt.anchoredPosition = Vector2.LerpUnclamped(fromPos, pressedPos, u);
            rt.localScale       = Vector3.LerpUnclamped(fromScale, pressedScale, u);
            yield return null;
        }

        t = 0f;
        Vector2 targetPos   = baseAnchoredPos + new Vector2(0f, hoverLiftPx);
        Vector3 targetScale = baseScale * hoverScale;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / upDur;
            float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            rt.anchoredPosition = Vector2.LerpUnclamped(pressedPos, targetPos, u);
            rt.localScale       = Vector3.LerpUnclamped(pressedScale, targetScale, u);
            yield return null;
        }

        animCo = null;
    }

    // ---------------- 像素级命中判定（关键） ----------------
    // 让 GraphicRaycaster 在命中阶段就过滤透明像素
    public bool IsRaycastLocationValid(Vector2 sp, Camera eventCamera)
    {
        if (!alphaHitTest) return true;                 // 未启用则全部命中
        if (!interactable || bannedByRules) return false;

        if (!rawImage || rawImage.texture == null) return false;

        // 仅支持 Texture2D 的像素读取；RenderTexture/Texture 不可读时可按配置放行或拦截
        var tex2D = rawImage.texture as Texture2D;
        if (tex2D == null)
            return passWhenTextureNotReadable;

        // 1) 屏幕点 -> 本地矩形坐标
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, sp, eventCamera, out var local))
            return false;

        var rect = rt.rect; // 注意：rect.x/y 已含 pivot 偏移
        float nx = (local.x - rect.x) / rect.width;   // 归一化到 [0,1]
        float ny = (local.y - rect.y) / rect.height;
        if (nx < 0f || nx > 1f || ny < 0f || ny > 1f) return false;

        // 2) 考虑 RawImage.uvRect（平移/缩放/翻转）
        var uv = rawImage.uvRect;
        float u = uv.x + nx * uv.width;
        float v = uv.y + ny * uv.height;

        // 3) 采样像素 Alpha（双线性）
        //    需要 Texture2D import 设置为 Read/Write Enabled
        float alpha = tex2D.GetPixelBilinear(u, v).a;

        return alpha >= alphaThreshold;
    }
}
