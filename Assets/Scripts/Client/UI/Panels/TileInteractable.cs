// 文件名：TileInteractable.cs
// 作用：给 TileImage 增加“像 Button 一样”的悬停与点击交互，且只在 RawImage 的非透明像素上响应。
// 依赖：同物体上需有 TileImage（RawImage 版本）。
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;
using Vector2 = UnityEngine.Vector2;

[RequireComponent(typeof(TileImage))]
[RequireComponent(typeof(RawImage))]
public class TileInteractable : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler,
    ISelectHandler, IDeselectHandler, ISubmitHandler,
    ICanvasRaycastFilter
{
    public enum InteractionState
    {
        // 能点，有动画
        Active,
        // 有悬浮动画，不能点击
        HoverOnly,
        // 不能交互，灰色
        Banned,
        // 不能交互，没有更改颜色
        Disabled
    }

    [Header("悬停上浮像素 / Hover Lift (px)")]
    public float hoverLiftPx = 8f;

    [Header("悬停缩放 / Hover Scale")]
    public float hoverScale = 1.05f;

    [Header("动画时长 / Anim Duration (s)")]
    public float animDuration = 0.12f;

    [Header("悬停时置顶（同级）/ Bring To Front On Hover")]
    public bool bringToFront = true;

    [Header("交互状态")]
    [SerializeField] private InteractionState interactionState = InteractionState.Active;

    [FormerlySerializedAs("interactable"), SerializeField, HideInInspector]
    private bool legacyInteractable = true;

    [FormerlySerializedAs("hoverOnly"), SerializeField, HideInInspector]
    private bool legacyHoverOnly = false;

    [FormerlySerializedAs("fullyDisabled"), SerializeField, HideInInspector]
    private bool legacyFullyDisabled = false;

    [FormerlySerializedAs("bannedByRules"), SerializeField, HideInInspector]
    private bool legacyBannedByRules = false;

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

    [Header("像素命中过滤 / Alpha Hit Test")]
    public bool alphaHitTest = true;

    [Range(0f, 1f)]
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
    private Vector2 animTargetPos;
    private Vector3 animTargetScale;

    public int OrderIndex => orderIndex;

    private bool hasInitialied = false;

    public bool interactable => interactionState == InteractionState.Active;
    public bool bannedByRules => interactionState == InteractionState.Banned;
    public InteractionState CurrentState => interactionState;

    public void SetInteractionState(InteractionState state)
    {
        interactionState = state;
        ApplyCurrentTint();
    }

    void Awake()
    {
        tileImage = GetComponent<TileImage>();
        rawImage = GetComponent<RawImage>();
        rt = GetComponent<RectTransform>();
        if (rawImage)
            originalColor = rawImage.color;

        MigrateLegacyState();
        Reinitialize();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (!Application.isPlaying)
        {
            if (!tileImage) tileImage = GetComponent<TileImage>();
            if (!rawImage) rawImage = GetComponent<RawImage>();
            if (!rt) rt = GetComponent<RectTransform>();
            if (rawImage)
                originalColor = rawImage.color;
            MigrateLegacyState();
            ApplyCurrentTint();
        }
    }
#endif

    public void Reinitialize()
    {
        if (!rt) rt = GetComponent<RectTransform>();
        if (hasInitialied)
            return;
        baseAnchoredPos = rt.anchoredPosition;
        baseScale = rt.localScale;
        originalSiblingIndex = rt.GetSiblingIndex();

        if (bringToFront)
            rt.SetSiblingIndex(originalSiblingIndex);

        ApplyCurrentTint();

        animTargetPos = baseAnchoredPos;
        animTargetScale = baseScale;
        hasInitialied = true;
    }

    public void SetActiveState() => SetInteractionState(InteractionState.Active);

    public void SetHoverOnlyState() => SetInteractionState(InteractionState.HoverOnly);

    public void SetBannedState() => SetInteractionState(InteractionState.Banned);

    public void SetDisabledState() => SetInteractionState(InteractionState.Disabled);

    public void SetOrderIndex(int index)
    {
        orderIndex = Mathf.Max(-1, index);
    }

    private void ApplyCurrentTint()
    {
        if (!rawImage) return;

        switch (interactionState)
        {
            case InteractionState.Disabled:
                rawImage.color = originalColor;
                break;
            case InteractionState.Banned:
                rawImage.color = new Color(normalTint.r * 0.35f, normalTint.g * 0.35f, normalTint.b * 0.35f, normalTint.a);
                break;
            case InteractionState.Active:
            case InteractionState.HoverOnly:
                if (useHighlightTint)
                    rawImage.color = normalTint;
                else
                    rawImage.color = originalColor;
                break;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!CanHover()) return;
        if (bringToFront)
            rt.SetSiblingIndex(rt.parent.childCount - 1);
        PlayAnim(baseAnchoredPos + new Vector2(0f, hoverLiftPx), baseScale * hoverScale);
        if (useHighlightTint)
            rawImage.color = hoverTint;

        onHoverEnterCode?.Invoke(tileImage != null ? tileImage.code : string.Empty);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!CanHover())
        {
            rt.anchoredPosition = baseAnchoredPos;
            rt.localScale = baseScale;
            return;
        }
        if (bringToFront)
            rt.SetSiblingIndex(originalSiblingIndex);
        PlayAnim(baseAnchoredPos, baseScale);
        if (useHighlightTint)
            rawImage.color = normalTint;

        onHoverExitCode?.Invoke(tileImage != null ? tileImage.code : string.Empty);
    }

    public void ResetBaseScale()
    {
        if (animCo != null)
            StopCoroutine(animCo);
        animCo = null;
        rt.anchoredPosition = baseAnchoredPos;
        rt.localScale = baseScale;
        if (useHighlightTint)
            rawImage.color = normalTint;
    }
    private void OnDisable()
    {
        ResetBaseScale();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!CanClick()) return;
        ClickBump();
        InvokeClickEvents();
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (!CanHover()) return;
        if (bringToFront)
            rt.SetSiblingIndex(rt.parent.childCount - 1);
        PlayAnim(baseAnchoredPos + new Vector2(0f, hoverLiftPx), baseScale * hoverScale);
        if (useHighlightTint)
            rawImage.color = hoverTint;
        onHoverEnterCode?.Invoke(tileImage != null ? tileImage.code : string.Empty);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        if (!CanHover()) return;
        if (bringToFront)
            rt.SetSiblingIndex(originalSiblingIndex);
        PlayAnim(baseAnchoredPos, baseScale);
        if (useHighlightTint)
            rawImage.color = normalTint;
        onHoverExitCode?.Invoke(tileImage != null ? tileImage.code : string.Empty);
    }

    public void OnSubmit(BaseEventData eventData)
    {
        if (!CanClick()) return;
        ClickBump();
        InvokeClickEvents();
    }

    private void PlayAnim(Vector2 targetPos, Vector3 targetScale)
    {
        animTargetPos = targetPos;
        animTargetScale = targetScale;

        if (!CanHover())
        {
            if (animCo != null)
            {
                StopCoroutine(animCo);
                animCo = null;
            }
            rt.anchoredPosition = animTargetPos;
            rt.localScale = animTargetScale;
            return;
        }

        if (animCo != null) StopCoroutine(animCo);
        animCo = StartCoroutine(AnimRoutine(targetPos, targetScale));
    }

    public void SkipAnim()
    {
        if (animCo != null)
        {
            StopCoroutine(animCo);
            animCo = null;
        }

        if (rt == null)
            rt = GetComponent<RectTransform>();

        if (rt != null)
        {
            // FATAL::: 这里的skipAnim导致产生了anim之后马上实现了
            // 然后就会出现莫名其妙的，只用一帧内部的OnPointerEnter就实现了放大！
            // rt.anchoredPosition = animTargetPos;
            // rt.localScale = animTargetScale;
            ResetBaseScale();
        }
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
            rt.localScale = Vector3.LerpUnclamped(fromScale, targetScale, u);
            yield return null;
        }

        rt.anchoredPosition = targetPos;
        rt.localScale = targetScale;
        animCo = null;
    }

    private void InvokeClickEvents()
    {
        if (!CanClick())
            return;
        string code = tileImage != null ? tileImage.code : string.Empty;
        onClickCode?.Invoke(code);
        onClickCodeWithIndex?.Invoke(code, orderIndex);
    }

    private void ClickBump()
    {
        if (!gameObject.activeInHierarchy || !CanHover())
            return;
        if (animCo != null) StopCoroutine(animCo);
        animCo = StartCoroutine(ClickBumpRoutine());
    }

    private IEnumerator ClickBumpRoutine()
    {
        yield return null;
        Vector3 pressedScale = baseScale * (hoverScale * 0.97f);
        Vector2 pressedPos = baseAnchoredPos + new Vector2(0f, hoverLiftPx * 0.85f);

        Vector2 fromPos = rt.anchoredPosition;
        Vector3 fromScale = rt.localScale;

        float downDur = animDuration * 0.4f;
        float upDur = animDuration * 0.6f;

        Vector2 targetPos = baseAnchoredPos + new Vector2(0f, hoverLiftPx);
        Vector3 targetScale = baseScale * hoverScale;
        animTargetPos = targetPos;
        animTargetScale = targetScale;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / downDur;
            float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            rt.anchoredPosition = Vector2.LerpUnclamped(fromPos, pressedPos, u);
            rt.localScale = Vector3.LerpUnclamped(fromScale, pressedScale, u);
            yield return null;
        }

        t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / upDur;
            float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            rt.anchoredPosition = Vector2.LerpUnclamped(pressedPos, targetPos, u);
            rt.localScale = Vector3.LerpUnclamped(pressedScale, targetScale, u);
            yield return null;
        }

        animCo = null;
    }

    public bool IsRaycastLocationValid(Vector2 sp, Camera eventCamera)
    {
        if (!alphaHitTest) return true;
        if (!CanHover() && !CanClick()) return false;
        if (!rawImage || rawImage.texture == null) return false;

        var tex2D = rawImage.texture as Texture2D;
        if (tex2D == null)
            return passWhenTextureNotReadable;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, sp, eventCamera, out var local))
            return false;

        var rect = rt.rect;
        float nx = (local.x - rect.x) / rect.width;
        float ny = (local.y - rect.y) / rect.height;
        if (nx < 0f || nx > 1f || ny < 0f || ny > 1f) return false;

        var uv = rawImage.uvRect;
        float u = uv.x + nx * uv.width;
        float v = uv.y + ny * uv.height;

        float alpha = tex2D.GetPixelBilinear(u, v).a;
        return alpha >= alphaThreshold;
    }

    private bool CanHover()
    {
        return interactionState == InteractionState.Active || interactionState == InteractionState.HoverOnly;
    }

    private bool CanClick()
    {
        return interactionState == InteractionState.Active;
    }

    private void MigrateLegacyState()
    {
        if (legacyFullyDisabled)
        {
            interactionState = InteractionState.Disabled;
        }
        else if (legacyBannedByRules)
        {
            interactionState = InteractionState.Banned;
        }
        else if (!legacyInteractable)
        {
            interactionState = InteractionState.Banned;
        }
        else if (legacyHoverOnly)
        {
            interactionState = InteractionState.HoverOnly;
        }
    }
}
