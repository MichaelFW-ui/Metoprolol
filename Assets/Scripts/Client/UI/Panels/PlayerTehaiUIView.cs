using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
// 这里不能用UnityEngine.UI，Claude code你别瞎改了行不行。

// —— 方向与状态枚举（保持与你的风格一致）——
// public enum TehaiUIViewState
// {
//     Normal,    // 3N+1，最后一张不位移
//     HasTsumo,  // 3N+2，最后一张与前一张保持一小段间距（不远）
//     HasFuuro,  // 3N+2，但最后一张不位移（副露后）
//     AfterDahai // 3N+1，但间距可能不对，需要整体动画归位→Normal
// }


///
/// 这个他妈的动画太乱了。你能重构一下吗？

/// <summary>
/// PlayerTehaiUIView —— 基于 TileImage（RawImage）的手牌大类（UI 版）
/// 功能：读取手牌、支持自摸偏移、打牌、打牌后整体归位动画。
/// 用法：
/// 1) 在 Canvas 下摆好若干个子物体（14~15个），每个子物体挂 TileImage（你前面写的那个）
/// 2) 把这些 TileImage 按从左到右顺序拖到 handTiles 列表
/// 3) 调用 SetHand(List<string> codes, bool lastIsTsumo) 初始化；
///    调用 DiscardAt(int idx) 打牌；必要时调用 ConformLast() 做整体归位
/// </summary>
public class PlayerTehaiUIView : MonoBehaviour
{
    [Header("手牌引用（从左到右） / Hand Tile Items (Left→Right)")]
    [SerializeField] private List<TileImage> handTiles = new List<TileImage>();

    [Header("布局参数 / Layout")]
    [Tooltip("手牌布局的基准锚点（Inspector 指定）")]
    [SerializeField] private RectTransform layoutAnchor;

    [Tooltip("相邻两张牌的水平间距（UI 单位，建议 px）")]
    [SerializeField] private float gapOfTilesX = 42f;

    [Tooltip("自摸牌相对上一张的额外偏移（不远）")]
    [SerializeField] private float tsumoOffsetX = 18f;

    [Tooltip("当前 UI 状态")]
    [SerializeField] private TehaiUIViewState state = TehaiUIViewState.Normal;

    [Header("动画参数 / Animation")]
    [SerializeField] private float adjustDuration = 0.48f;      // 归位动画时长
    [SerializeField] private float spacingTolerance = 0.75f;    // 容差（UI 单位）
    [SerializeField]
    private AnimationCurve adjustEase =        // 动画曲线
        AnimationCurve.EaseInOut(0, 0, 1, 1);
    [SerializeField] private float initialDrawStepDelay = 0.25f; // 发牌阶段每批延迟

    [Header("调试只读 / Debug-Only")]
    [SerializeField] private int actualTileCount = 13;          // 实际显示张数
    [SerializeField] private bool snapshotCaptured = false;
    [SerializeField] private Vector2 initialFirstAnchoredPos;

    [Header("状态显示 / Furiten 指示器")]
    [SerializeField] private GameObject furitenIndicator;

    private Coroutine initialDrawRoutine;
    [SerializeField, Tooltip("当前是否存在运行中的动画协程")]
    private bool isAnimationDone = true;
    private readonly List<CoroutineTracker> runningCoroutines = new List<CoroutineTracker>();
    private readonly Queue<Action> afterAnimationQueue = new Queue<Action>();
    private bool isProcessingAfterAnimationQueue;
    private readonly HashSet<string> bannedOverrides = new();
    private TileInteractable.InteractionState allShould = TileInteractable.InteractionState.HoverOnly;
    private bool hasInteractionOverride;
    private TileInteractable.InteractionState overrideState = TileInteractable.InteractionState.HoverOnly;

    public bool IsAnimationDone => isAnimationDone;
    public TehaiUIViewState CurrentState => state;
    public int ActiveTileCount => Mathf.Clamp(actualTileCount, 0, handTiles?.Count ?? 0);


    public void RunAfterAnimation(Action action)
    {
        if (action == null)
            return;

        if (isAnimationDone)
        {
            action();
            return;
        }

        afterAnimationQueue.Enqueue(action);
    }

    public event Action<string, int> OnTileClickedWithIndex;

    private sealed class CoroutineTracker
    {
        public Coroutine Handle;
        public IEnumerator Enumerator;
    }

    // ————————— 生命周期 —————————

    void Awake()
    {
        CaptureInitialSnapshot();
    }

    void OnEnable()
    {
        BindTileInteractables();
    }

    void OnDisable()
    {
        UnbindTileInteractables();
    }

    void Start()
    {
        if (handTiles == null || handTiles.Count < 2)
            throw new Exception($"手牌数量至少需要 2 张，当前是 {handTiles?.Count ?? 0}");
        ConformLast();
        // 在 B 的 CanvasGroup 上
        Image cg = furitenIndicator.GetComponentInChildren<Image>();
        cg.raycastTarget = false;
    }

    // ————————— 公共 API —————————

    /// <summary>获取内部 TileImage 列表（从左到右）</summary>
    public List<TileImage> GetTileImages() => handTiles;

    public void SetBannedByRulesForCode(string code)
    {
        if (string.IsNullOrEmpty(code) || handTiles == null) return;
        bannedOverrides.Add(code);
        ApplyDesiredStates();
    }

    public void ClearAllBan()
    {
        if (handTiles == null) return;
        bannedOverrides.Clear();
        ApplyDesiredStates();
    }

    /// <summary>
    /// 设置手牌（读取手牌）
    /// codes：按从左到右的 code 列表（如 "1m", "5p", "7z"...）
    /// lastIsTsumo：最后一张是否为自摸牌（是则稍微偏移）
    /// </summary>
    public void SetHand(List<string> codes, bool lastIsTsumo)
    {
        StopAllAnimations();
        if (codes == null) { ClearAll(); return; }

        // 渲染 code
        int n = Mathf.Min(codes.Count, handTiles.Count);
        for (int i = 0; i < n; i++)
        {
            if (handTiles[i] != null)
            {
                handTiles[i].gameObject.SetActive(true);
                handTiles[i].SetCode(codes[i]);
            }
        }
        // 多余的隐藏
        for (int i = n; i < handTiles.Count; i++)
            if (handTiles[i] != null) handTiles[i].gameObject.SetActive(false);

        actualTileCount = n;
        InitializeGapFromTileWidth();
        state = DetermineState(actualTileCount, lastIsTsumo);
        UpdateAllShouldFromState();
        ConformLast();
    }

    /// <summary>
    /// 基于当前 UI 已有的手牌，追加一张自摸牌并刷新布局
    /// </summary>
    public void SetTsumoWithoutHand(string tsumoCode)
    {
        // 容易竞争，建议加上自己的AfterAnimation
        // TODO
        // CRITICAL
        if (!isAnimationDone)
        {
            RunAfterAnimation(() => SetTsumoWithoutHand(tsumoCode));
            return;
        }
        if (string.IsNullOrWhiteSpace(tsumoCode))
        {
            Debug.LogWarning("SetTsumoWithoutHand: tsumoCode 为空");
            return;
        }

        var codes = new List<string>();
        int count = Mathf.Clamp(actualTileCount, 0, handTiles?.Count ?? 0);
        for (int i = 0; i < count; i++)
        {
            var tileImage = handTiles[i];
            if (tileImage == null) continue;
            if (!string.IsNullOrEmpty(tileImage.code))
            {
                codes.Add(tileImage.code);
            }
            else if (tileImage.tile != null)
            {
                codes.Add(tileImage.tile.ToString());
            }
        }

        codes.Add(tsumoCode);
        Debug.Log($"{string.Concat(codes)}");
        SetHand(codes, true);
    }

    /// <summary>
    /// 以抓牌动画方式初始化 13 张手牌：4+4+4+1 批次亮牌，最后执行排序动画
    /// </summary>
    public void InitialHandWithDrawAnim(List<string> codes)
    {
        if (codes == null || codes.Count < 13)
        {
            Debug.LogWarning("InitialHandWithDrawAnim: 需要至少 13 张牌");
            return;
        }

        StopAllAnimations();
        SkipAllTileAnims();
        initialDrawRoutine = RunTrackedCoroutine(CoInitialHandWithDrawAnim(codes));
        RunAfterAnimation(() => ConformLast());
    }
    public void SkipAllTileAnims()
    {
        for (int i = 0; i < handTiles.Count; i++)
        {
            var tile = handTiles[i];
            if (!tile) continue;
            var interactable = tile.GetComponent<TileInteractable>();
            if (!interactable) continue;
            interactable.SkipAnim();
        }
    }
    /// <summary>
    /// 直接设置手牌并即时排布（无动画）
    /// </summary>
    public void SetHandNoAnim(List<string> codes, bool lastIsTsumo)
    {
        StopAllAnimations();
        if (codes == null) { ClearAll(); return; }

        int n = Mathf.Min(codes.Count, handTiles.Count);
        for (int i = 0; i < n; i++)
        {
            if (handTiles[i] != null)
            {
                handTiles[i].gameObject.SetActive(true);
                handTiles[i].SetCode(codes[i]);
            }
        }
        for (int i = n; i < handTiles.Count; i++)
            if (handTiles[i] != null) handTiles[i].gameObject.SetActive(false);

        actualTileCount = n;
        InitializeGapFromTileWidth();
        state = DetermineState(actualTileCount, lastIsTsumo);
        UpdateAllShouldFromState();
        SetActiveTilesTemporarilyDisabled();

        Vector2 basePos = GetFirstAnchoredPos();
        switch (state)
        {
            case TehaiUIViewState.Normal:
                SortHandTilesByTile(actualTileCount);
                break;
            case TehaiUIViewState.HasTsumo:
                break;
            case TehaiUIViewState.HasFuuro:
                break;
        }

        var targets = BuildLinearAnchoredPositions(basePos, actualTileCount);
        if (state == TehaiUIViewState.HasTsumo && actualTileCount > 0)
            ApplyTsumoOffset(targets, actualTileCount - 1);

        ApplyTargetsInstant(targets, actualTileCount);
        UpdateTileActivation();
        ReinitializeInteractables(actualTileCount);
        ApplyDesiredStates();
    }

    /// <summary>
    /// 按索引打出一张牌：
    /// - handTiles 中把 idx 的元素移到末尾（逻辑 15 号位）并隐藏
    /// - 实际数量 -1
    /// - 标记状态为 AfterDahai（等待整体归位）
    /// </summary>
    public void DiscardAt(int idx)
    {
        if (handTiles == null || handTiles.Count == 0) return;

        int count = Mathf.Clamp(actualTileCount, 0, handTiles.Count);
        if (count <= 0) return;
        if (idx < 0 || idx >= count)
        {
            Debug.LogWarning($"DiscardAt: idx 越界 (idx={idx}, count={count})");
            return;
        }

        // 取我要打出的 UI 元素
        TileImage target = handTiles[idx];

        // 从列表中移出并插到末尾（逻辑第 15 个）
        handTiles.RemoveAt(idx);
        handTiles.Insert(handTiles.Count, target);

        // 计算“第 15 位”的临时位置（在当前基准右侧一个间距）
        Vector2 basePos = GetFirstAnchoredPos();
        Vector2 outPos = basePos + new Vector2(gapOfTilesX * count, 0f);

        // 放到“场外位”（末尾）并隐藏
        var container = GetContainer(target);
        if (container)
            container.anchoredPosition = outPos;
        target.gameObject.SetActive(false);

        // 实际张数 -1
        actualTileCount = count - 1;

        // 前 actualTileCount 张保持显示
        UpdateTileActivation();
        SetActiveTilesTemporarilyDisabled();
        UpdateTileOrderMetadata(actualTileCount);

        // 标记状态（需整体归位）
        state = TehaiUIViewState.AfterDahai;
        UpdateAllShouldFromState();
    }

    public void HandleDahaiCodeWithIndex(string code, int orderIndex)
    {
        if (string.IsNullOrEmpty(code))
            return;

        int maxIndex = Mathf.Clamp(actualTileCount, 0, handTiles.Count) - 1;
        if (orderIndex < 0 || orderIndex > maxIndex)
        {
            Debug.LogWarning($"HandleDahaiCodeWithIndex: orderIndex 超出范围 (index={orderIndex}, max={maxIndex}, actual={actualTileCount})");
            return;
        }
        // Debug.Log($"clicked {orderIndex}");

        OnTileClickedWithIndex?.Invoke(code, orderIndex);
    }

    /// <summary>
    /// 批量移除用于副露的牌：
    /// - 根据传入的牌列表，在当前手牌中逐一匹配 TileImage
    /// - 找到的牌移至末尾（逻辑场外位）并隐藏
    /// - 实际数量减少相应数量，状态切换为 AfterDahai
    /// </summary>
    public void FuuroAt(List<Tile> tiles)
    {
        if (tiles == null || tiles.Count == 0) return;
        if (handTiles == null || handTiles.Count == 0) return;

        int count = Mathf.Clamp(actualTileCount, 0, handTiles.Count);
        if (count <= 0) return;

        var matchedIndices = new List<int>();
        var consumed = new HashSet<int>();

        foreach (var targetTile in tiles)
        {
            if (targetTile == null) continue;

            int found = -1;
            for (int i = 0; i < count; i++)
            {
                if (consumed.Contains(i)) continue;
                var tileImage = handTiles[i];
                var tile = tileImage ? tileImage.tile : null;
                if (tile != null && tile.Equals(targetTile))
                {
                    found = i;
                    break;
                }
            }

            if (found >= 0)
            {
                matchedIndices.Add(found);
                consumed.Add(found);
            }
            else
            {
                Debug.LogWarning($"FuuroAt: 未找到匹配的牌 {targetTile}。");
            }
        }

        if (matchedIndices.Count == 0) return;

        matchedIndices.Sort();

        int currentCount = count;
        Vector2 basePos = GetFirstAnchoredPos();

        SetActiveTilesTemporarilyDisabled();

        for (int idx = matchedIndices.Count - 1; idx >= 0; idx--)
        {
            int removeIndex = matchedIndices[idx];
            if (removeIndex < 0 || removeIndex >= currentCount) continue;

            TileImage target = handTiles[removeIndex];
            handTiles.RemoveAt(removeIndex);
            handTiles.Insert(handTiles.Count, target);

            Vector2 outPos = basePos + new Vector2(gapOfTilesX * currentCount, 0f);
            var container = GetContainer(target);
            if (container)
                container.anchoredPosition = outPos;
            if (target)
                target.gameObject.SetActive(false);

            currentCount = Mathf.Max(0, currentCount - 1);
        }

        actualTileCount = currentCount;
        StopAllAnimations();
        UpdateTileActivation();
        ReinitializeInteractables(currentCount);
        state = TehaiUIViewState.AfterDahai;
        UpdateAllShouldFromState();
        SetActiveTilesTemporarilyDisabled();
    }

    /// <summary>
    /// 整体归位：AfterDahai → 动画把所有牌回到规则间距，最后切回 Normal
    /// 其他状态则仅把末张对齐目标位（自摸偏移）
    /// </summary>
    public void ConformLast()
    {
        if (handTiles == null || handTiles.Count == 0) return;

        int count = Mathf.Clamp(actualTileCount, 0, handTiles.Count);
        if (count == 0)
        {
            UpdateTileActivation();
            return;
        }

        Vector2 basePos = GetFirstAnchoredPos();

        if (state == TehaiUIViewState.AfterDahai)
        {
            HandleAfterDahai(basePos, count);
            return;
        }


        Vector2[] targets;
        switch (state)
        {
            case TehaiUIViewState.Normal:
                SortHandTilesByTile(count);
                targets = BuildLinearAnchoredPositions(basePos, count);
                break;
            case TehaiUIViewState.HasTsumo:
                targets = BuildLinearAnchoredPositions(basePos, count);
                ApplyTsumoOffset(targets, count - 1);
                break;
            case TehaiUIViewState.HasFuuro:
                targets = BuildLinearAnchoredPositions(basePos, count);
                break;
            default:
                targets = BuildLinearAnchoredPositions(basePos, count);
                break;
        }

        bool animateNormal = state == TehaiUIViewState.Normal && NeedsAdjust(targets, count, spacingTolerance);
        StopAllAnimations();
        SetActiveTilesTemporarilyDisabled();
        if (animateNormal)
        {
            RunTrackedCoroutine(CoAdjustAll(targets, count, () =>
            {
                UpdateTileActivation();
                ReinitializeInteractables(count);
                UpdateTileOrderMetadata(count);
                ApplyDesiredStates();
            }));
        }
        else
        {
            ApplyTargetsInstant(targets, count);
            UpdateTileActivation();
            ReinitializeInteractables(count);
            UpdateTileOrderMetadata(count);
            ApplyDesiredStates();
        }
    }

    /// <summary>
    /// 重置到初始摆放（不清手牌 code，仅复位位置）
    /// </summary>
    public void ResetAll()
    {
        StopAllAnimations();
        ClearInteractionOverride();
        state = TehaiUIViewState.Normal;
        UpdateAllShouldFromState();
        SetActiveTilesTemporarilyDisabled();

        if (!snapshotCaptured || handTiles == null || handTiles.Count == 0)
        {
            actualTileCount = 0;
            SetActiveTilesTemporarilyDisabled();
            ApplyDesiredStates();
            return;
        }

        int n = handTiles.Count;
        var targets = BuildLinearAnchoredPositions(initialFirstAnchoredPos, n);
        for (int i = 0; i < n; i++)
        {
            if (!handTiles[i]) continue;
            var container = GetContainer(handTiles[i]);
            if (container)
                container.anchoredPosition = targets[i];
            handTiles[i].gameObject.SetActive(true);
            var tile = handTiles[i];
            if (!tile) continue;
            var interactable = tile.GetComponent<TileInteractable>();
            if (!interactable) continue;
            interactable.ResetBaseScale();
        }


        actualTileCount = n;
        UpdateTileActivation();
        ReinitializeInteractables(n);
        ApplyDesiredStates();
        SetFuritenIndicatorVisible(false);
    }

    // ————————— 私有工具 —————————

    private void CaptureInitialSnapshot()
    {
        if (snapshotCaptured) return;
        InitializeGapFromTileWidth();
        if (layoutAnchor)
        {
            initialFirstAnchoredPos = layoutAnchor.anchoredPosition;
        }
        else
        {
            Debug.LogWarning("PlayerTehaiUIView: 未指定 layoutAnchor，将使用 Vector2.zero 作为初始锚点。");
            initialFirstAnchoredPos = Vector2.zero;
        }

        snapshotCaptured = true;
    }

    private void InitializeGapFromTileWidth()
    {
        if (handTiles == null) return;
        foreach (var tileImage in handTiles)
        {
            if (!tileImage) continue;
            float width = tileImage.currentUIWidth;
            if (width <= 0f && tileImage.transform is RectTransform rt)
                width = rt.rect.width;
            if (width > 0f)
            {
                gapOfTilesX = width;
                return;
            }
        }
    }

    private Vector2 GetFirstAnchoredPos()
    {
        if (layoutAnchor)
            return layoutAnchor.anchoredPosition;

        if (handTiles == null || handTiles.Count == 0) return Vector2.zero;
        var first = handTiles[0];
        var container = GetContainer(first);
        return container ? container.anchoredPosition : Vector2.zero;
    }

    private Vector2[] BuildLinearAnchoredPositions(Vector2 basePos, int count)
    {
        var targets = new Vector2[count];
        for (int i = 0; i < count; i++)
            targets[i] = basePos + new Vector2(gapOfTilesX * i, 0f);
        return targets;
    }

    private void ApplyTsumoOffset(Vector2[] targets, int index)
    {
        if (targets == null || targets.Length == 0) return;
        if (index < 0 || index >= targets.Length) return;
        targets[index] += new Vector2(tsumoOffsetX, 0f);
    }

    /// <summary>
    /// 即使是Fuuro造成的牌的减少，也会调用这个函数。因为副露任何多张牌，
    /// 都不会引起顺序的变化。因此这里相当于对最后一张手牌对插入排序，并且保持不变。
    /// 不需要使用Sort函数，这个是不稳定排序。
    /// </summary>
    /// <param name="basePos"></param>
    /// <param name="count"></param>
    private void HandleAfterDahai(Vector2 basePos, int count)
    {
        SetActiveTilesTemporarilyDisabled();
        InsertLastTileByTileOrder(count);
        var targets = BuildLinearAnchoredPositions(basePos, count);

        bool needAdjust = NeedsAdjust(targets, count, spacingTolerance);
        if (needAdjust)
        {
            StopAllAnimations();
            SetActiveTilesTemporarilyDisabled();
            RunTrackedCoroutine(CoAdjustAll(targets, count, () =>
            {
                state = actualTileCount % 3 == 1 ? TehaiUIViewState.Normal : TehaiUIViewState.HasFuuro;
                UpdateAllShouldFromState();
                UpdateTileActivation();
                ReinitializeInteractables(count);
                ApplyDesiredStates();
            }));
        }
        else
        {
            StopAllAnimations();
            state = actualTileCount % 3 == 1 ? TehaiUIViewState.Normal : TehaiUIViewState.HasFuuro;
            UpdateAllShouldFromState();
            ApplyTargetsInstant(targets, count);
            UpdateTileActivation();
            ReinitializeInteractables(count);
            ApplyDesiredStates();
        }
    }

    private bool NeedsAdjust(Vector2[] targets, int count, float tol)
    {
        float tol2 = tol * tol;
        for (int i = 0; i < count; i++)
        {
            var container = GetContainerAtIndex(i);
            if (!container) continue;
            var cur = container.anchoredPosition;
            if ((cur - targets[i]).sqrMagnitude > tol2)
                return true;
        }
        return false;
    }

    private IEnumerator CoAdjustAll(Vector2[] targets, int count, Action onDone)
    {
        var starts = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            var container = GetContainerAtIndex(i);
            starts[i] = container ? container.anchoredPosition : Vector2.zero;
        }

        float t = 0f, dur = Mathf.Max(0.0001f, adjustDuration);
        while (t < 1f)
        {
            t += Time.deltaTime / dur;
            float u = adjustEase.Evaluate(Mathf.Clamp01(t));

            for (int i = 0; i < count; i++)
            {
                var container = GetContainerAtIndex(i);
                if (!container) continue;
                Vector2 p = Vector2.LerpUnclamped(starts[i], targets[i], u);
                container.anchoredPosition = p;
            }
            yield return null;
        }

        // 强制终点对齐
        for (int i = 0; i < count; i++)
        {
            var container = GetContainerAtIndex(i);
            if (!container) continue;
            container.anchoredPosition = targets[i];
        }

        onDone?.Invoke();
    }

    private void ApplyTargetsInstant(Vector2[] targets, int count)
    {
        for (int i = 0; i < count; i++)
        {
            var tile = handTiles[i];
            if (!tile) continue;
            var container = GetContainer(tile);
            if (!container) continue;
            container.anchoredPosition = targets[i];
        }
    }

    private void SortHandTilesByTile(int count)
    {
        if (handTiles == null) return;
        count = Mathf.Clamp(count, 0, handTiles.Count);
        if (count <= 1) return;

        var segment = new List<TileImage>(count);
        for (int i = 0; i < count; i++)
            segment.Add(handTiles[i]);

        TileImage.SortByTile(segment);

        for (int i = 0; i < count; i++)
            handTiles[i] = segment[i];

        UpdateTileOrderMetadata(count);
    }

    private int InsertLastTileByTileOrder(int count)
    {
        if (handTiles == null) return -1;
        count = Mathf.Clamp(count, 0, handTiles.Count);
        if (count <= 1) return count - 1;

        int lastIndex = count - 1;
        var lastTileImage = handTiles[lastIndex];
        var lastTile = lastTileImage ? lastTileImage.tile : null;
        if (lastTile == null)
        {
            SortHandTilesByTile(count);
            return -1;
        }

        int insertIndex = lastIndex;
        for (int i = 0; i < lastIndex; i++)
        {
            var candidate = handTiles[i];
            var candidateTile = candidate ? candidate.tile : null;

            if (candidateTile == null || lastTile.CompareTo(candidateTile) < 0)
            {
                insertIndex = i;
                break;
            }
        }

        if (insertIndex == lastIndex)
            return lastIndex;

        var buffer = handTiles[lastIndex];
        for (int i = lastIndex; i > insertIndex; i--)
            handTiles[i] = handTiles[i - 1];

        handTiles[insertIndex] = buffer;
        UpdateTileOrderMetadata(count);
        return insertIndex;
    }

    private TehaiUIViewState DetermineState(int tileCount, bool lastIsTsumo)
    {
        if (tileCount <= 0) return TehaiUIViewState.Normal;

        if (tileCount % 3 == 2)
            return lastIsTsumo ? TehaiUIViewState.HasTsumo : TehaiUIViewState.HasFuuro;

        return TehaiUIViewState.Normal;
    }

    private void ReinitializeInteractables(int count)
    {
        if (handTiles == null) return;

        UpdateTileOrderMetadata(count);

        count = Mathf.Clamp(count, 0, handTiles.Count);
        if (count <= 0) return;

        for (int i = 0; i < count; i++)
        {
            var tile = handTiles[i];
            if (!tile) continue;
            var interactable = tile.GetComponent<TileInteractable>();
            interactable?.Reinitialize();
        }

        ApplyDesiredStates();
    }

    private void SetActiveTilesTemporarilyDisabled()
    {
        if (handTiles == null) return;
        int count = ActiveTileCount;
        // for (int i = 0; i < handTiles.Count; i++)
        for (int i = 0; i < count; i++)
        {
            var tile = handTiles[i];
            if (!tile) continue;
            var interactable = tile.GetComponent<TileInteractable>();
            if (!interactable) continue;

            var code = GetTileCode(tile);
            if (!string.IsNullOrEmpty(code) && bannedOverrides.Contains(code))
            {
                interactable.SetInteractionState(TileInteractable.InteractionState.Banned);
                interactable.SkipAnim();
            }
            else
            {
                interactable.SetInteractionState(TileInteractable.InteractionState.Disabled);
                interactable.SkipAnim();
            }
        }
    }

    private void ApplyDesiredStates()
    {
        if (handTiles == null) return;
        int activeCount = ActiveTileCount;

        for (int i = 0; i < handTiles.Count; i++)
        {
            var tile = handTiles[i];
            if (!tile) continue;
            var interactable = tile.GetComponent<TileInteractable>();
            if (!interactable) continue;

            var code = GetTileCode(tile);
            if (!string.IsNullOrEmpty(code) && bannedOverrides.Contains(code))
            {
                interactable.SetInteractionState(TileInteractable.InteractionState.Banned);
                interactable.SkipAnim();
                continue;
            }

            var desiredState = hasInteractionOverride ? overrideState : allShould;

            if (i < activeCount && tile.gameObject.activeSelf)
            {
                interactable.SetInteractionState(desiredState);
                interactable.SkipAnim();
            }
            else
            {
                interactable.SetInteractionState(TileInteractable.InteractionState.Disabled);
                interactable.SkipAnim();
            }
        }
    }

    private void UpdateTileOrderMetadata(int activeCount)
    {
        if (handTiles == null || handTiles.Count == 0) return;

        int clampedCount = Mathf.Clamp(activeCount, 0, handTiles.Count);
        for (int i = 0; i < handTiles.Count; i++)
        {
            var tile = handTiles[i];
            if (!tile) continue;
            var interactable = tile.GetComponent<TileInteractable>();
            if (!interactable) continue;

            int orderIndex = i < clampedCount ? i : -1;
            interactable.SetOrderIndex(orderIndex);
        }
    }

    public void SetAllInteractableState(TileInteractable.InteractionState state)
    {
        allShould = state;
        if (!hasInteractionOverride)
        {
            ApplyDesiredStates();
        }
    }

    public void ForceAllInteractableState(TileInteractable.InteractionState state)
    {
        overrideState = state;
        hasInteractionOverride = true;
        ApplyDesiredStates();
    }

    public void ClearInteractionOverride()
    {
        if (!hasInteractionOverride)
            return;
        hasInteractionOverride = false;
        ApplyDesiredStates();
    }

    public bool HasInteractionOverride => hasInteractionOverride;

    public TileInteractable.InteractionState CurrentOverrideState => overrideState;

    private void BindTileInteractables()
    {
        if (handTiles == null) return;

        foreach (var tile in handTiles)
        {
            var interactable = tile ? tile.GetComponent<TileInteractable>() : null;
            if (!interactable) continue;

            interactable.onClickCodeWithIndex.RemoveListener(HandleDahaiCodeWithIndex);
            interactable.onClickCodeWithIndex.AddListener(HandleDahaiCodeWithIndex);
            // Debug.Log("Bind One");
        }
    }

    private void UnbindTileInteractables()
    {
        if (handTiles == null) return;

        foreach (var tile in handTiles)
        {
            var interactable = tile ? tile.GetComponent<TileInteractable>() : null;
            if (!interactable) continue;

            interactable.onClickCodeWithIndex.RemoveListener(HandleDahaiCodeWithIndex);
        }
    }

    private void UpdateTileActivation()
    {
        for (int i = 0; i < handTiles.Count; i++)
        {
            if (!handTiles[i]) continue;
            handTiles[i].gameObject.SetActive(i < actualTileCount);
        }

        ApplyDesiredStates();
    }

    private void ClearAll()
    {
        StopAllAnimations();
        state = TehaiUIViewState.Normal;
        UpdateAllShouldFromState();
        actualTileCount = 0;
        bannedOverrides.Clear();
        if (handTiles == null) return;
        foreach (var t in handTiles)
            if (t) t.gameObject.SetActive(false);
        UpdateTileOrderMetadata(0);
        ApplyDesiredStates();
        SetFuritenIndicatorVisible(false);
    }

    public void SetFuritenIndicatorVisible(bool visible)
    {
        if (furitenIndicator && furitenIndicator.activeSelf != visible)
            furitenIndicator.SetActive(visible);
    }

    private Coroutine RunTrackedCoroutine(IEnumerator routine)
    {
        if (routine == null)
            return null;

        var tracker = new CoroutineTracker { Enumerator = routine };
        runningCoroutines.Add(tracker);
        isAnimationDone = false;

        IEnumerator Runner()
        {
            try
            {
                while (routine.MoveNext())
                {
                    yield return routine.Current;
                }
            }
            finally
            {
                if (routine is IDisposable disposable)
                    disposable.Dispose();

                tracker.Enumerator = null;
                tracker.Handle = null;
                runningCoroutines.Remove(tracker);
                if (runningCoroutines.Count == 0)
                {
                    isAnimationDone = true;
                    if (!isProcessingAfterAnimationQueue)
                    {
                        FlushAfterAnimationQueue();
                    }
                }
            }
        }

        tracker.Handle = StartCoroutine(Runner());
        if (tracker.Handle == null)
        {
            if (routine is IDisposable disposable)
                disposable.Dispose();
            runningCoroutines.Remove(tracker);
            if (runningCoroutines.Count == 0)
            {
                isAnimationDone = true;
                if (!isProcessingAfterAnimationQueue)
                {
                    FlushAfterAnimationQueue();
                }
            }
        }

        return tracker.Handle;
    }

    private void StopAllAnimations()
    {
        if (runningCoroutines.Count > 0)
        {
            foreach (var tracker in runningCoroutines)
            {
                if (tracker == null) continue;

                if (tracker.Handle != null)
                {
                    StopCoroutine(tracker.Handle);
                    tracker.Handle = null;
                }

                if (tracker.Enumerator is IDisposable disposable)
                {
                    disposable.Dispose();
                    tracker.Enumerator = null;
                }
            }
            runningCoroutines.Clear();
        }

        initialDrawRoutine = null;
        isAnimationDone = true;
        if (!isProcessingAfterAnimationQueue)
        {
            FlushAfterAnimationQueue();
        }
    }

    private string GetTileCode(TileImage tileImage)
    {
        if (tileImage == null) return null;
        if (!string.IsNullOrEmpty(tileImage.code))
            return tileImage.code;
        return tileImage.tile?.ToString();
    }

    private RectTransform GetContainer(TileImage tile)
    {
        if (!tile) return null;
        return tile.transform.parent as RectTransform ?? tile.transform as RectTransform;
    }

    private RectTransform GetContainerAtIndex(int index)
    {
        if (handTiles == null || index < 0 || index >= handTiles.Count)
            return null;
        return GetContainer(handTiles[index]);
    }

    private void UpdateAllShouldFromState()
    {
        allShould = state == TehaiUIViewState.HasTsumo || state == TehaiUIViewState.HasFuuro
            ? TileInteractable.InteractionState.Active
            : TileInteractable.InteractionState.HoverOnly;
        if (!hasInteractionOverride)
        {
            ApplyDesiredStates();
        }
    }

    private void FlushAfterAnimationQueue()
    {
        if (isProcessingAfterAnimationQueue)
            return;

        ApplyDesiredStates();
        isProcessingAfterAnimationQueue = true;
        try
        {
            while (afterAnimationQueue.Count > 0)
            {
                var action = afterAnimationQueue.Dequeue();
                try
                {
                    action?.Invoke();
                    if (!isAnimationDone)
                    {
                        // 新动作触发了动画，等待下一次回调再继续执行剩余任务
                        break;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
        }
        finally
        {
            isProcessingAfterAnimationQueue = false;
        }
    }

    private IEnumerator CoInitialHandWithDrawAnim(List<string> codes)
    {
        int limit = Mathf.Min(codes.Count, handTiles?.Count ?? 0);
        if (limit < 13)
        {
            Debug.LogWarning("InitialHandWithDrawAnim: handTiles 数量不足以展示 13 张");
            yield break;
        }
        allShould = TileInteractable.InteractionState.Disabled;

        // 预设 code 并全部隐藏
        for (int i = 0; i < limit; i++)
        {
            var tileImage = handTiles[i];
            if (!tileImage) continue;
            tileImage.SetCode(codes[i]);
            tileImage.gameObject.SetActive(false);
        }

        actualTileCount = 0;
        UpdateTileActivation();
        InitializeGapFromTileWidth();
        SetActiveTilesTemporarilyDisabled();

        Vector2 basePos = GetFirstAnchoredPos();
        int[] batches = { 4, 4, 4, 1 };
        int revealCount = 0;

        foreach (int batchSize in batches)
        {
            int targetReveal = Mathf.Min(revealCount + batchSize, 13);
            if (targetReveal > limit) targetReveal = limit;

            actualTileCount = targetReveal;
            UpdateTileActivation();

            var targets = BuildLinearAnchoredPositions(basePos, actualTileCount);
            ApplyTargetsInstant(targets, actualTileCount);
            ReinitializeInteractables(actualTileCount);
            SetActiveTilesTemporarilyDisabled();

            revealCount = targetReveal;
            if (revealCount >= 13)
                break;

            yield return new WaitForSeconds(Mathf.Max(0f, initialDrawStepDelay));
        }
        yield return new WaitForSeconds(Mathf.Max(0f, initialDrawStepDelay));

        actualTileCount = Mathf.Min(13, limit);
        UpdateTileActivation();
        state = TehaiUIViewState.Normal;
        // 一帧都不行。难崩。
        // UpdateAllShouldFromState();
        ReinitializeInteractables(actualTileCount);

        // 稍作停顿再触发排序动画
        yield return null;

        // 应该放在这里
        UpdateAllShouldFromState();
        initialDrawRoutine = null;
        // 这里启用ConformLast会导致动画显示不完全。
        // ConformLast();
        // allShould = TileInteractable.InteractionState.HoverOnly;
        // ReinitializeInteractables(actualTileCount);
    }
}
