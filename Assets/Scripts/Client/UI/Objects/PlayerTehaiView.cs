using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

// 牌放倒方向枚举
public enum LayDownDirection
{
    Forward,    // 向前放倒 (z轴-90度)
    Backward    // 向后放倒 (z轴+90度)
}

public enum TehaiUIViewState
{
    Normal,    // 3N+1，最后一张牌不位移，应当确保间距正确
    HasTsumo,  // 3N+2，最后一张牌位移，应当确保间距正确
    HasFuuro,  // 3N+2，但最后一张不位移，应当确保间距正确
    AfterDahai // 3N+1，但间距可能不对，需要调整为正确间距后转为 Normal
}

public class PlayerTehaiView : MonoBehaviour, IPlayerTehaiView
{
    [Header("手牌引用")]
    [SerializeField] private List<TileView> handTiles = new List<TileView>();

    [Header("布局参数")]
    [SerializeField] private Vector3 tsumoOffset = new Vector3(0.0f, 0.0f, -0.02f);
    [SerializeField] private float gapOfTiles = 0.042f;
    [SerializeField] private TehaiUIViewState state = TehaiUIViewState.Normal;

    [SerializeField] private TehaiRotator tehaiRotator;

    [Header("动画参数")]
    [SerializeField] private float adjustDuration = 0.18f;      // 平移动画时长
    [SerializeField] private float spacingTolerance = 0.0015f;  // 容差
    [SerializeField]
    private AnimationCurve adjustEase =
        AnimationCurve.EaseInOut(0, 0, 1, 1);

    // 实际手牌长度（可能小于14张）
    public int actualTileCount { get; private set; } = 13;
    private bool snapshotCaptured = false;
    private Vector3 initialFirstTileLocalPos;
    private List<TileView> initialHandTileOrder;
    private Quaternion[] initialLocalRotations;
    private Vector3[] initialLocalScales;
    private Coroutine initialRevealRoutine;
    private int activeAdjustAnimations = 0;

    void Awake()
    {
        if (tehaiRotator == null)
            tehaiRotator = GetComponentInChildren<TehaiRotator>(true);
        if (tehaiRotator != null && tehaiRotator.tehaiView == null)
            tehaiRotator.tehaiView = this;

        CaptureInitialSnapshot();
    }


    public TehaiRotator GetRotator()
    {
        if (tehaiRotator == null)
            tehaiRotator = GetComponentInChildren<TehaiRotator>(true);
        if (tehaiRotator != null && tehaiRotator.tehaiView == null)
            tehaiRotator.tehaiView = this;
        return tehaiRotator;
    }

    private void CaptureInitialSnapshot()
    {
        if (snapshotCaptured) return;
        if (handTiles == null || handTiles.Count == 0) return;

        TileView anchor = null;
        for (int i = 0; i < handTiles.Count; i++)
        {
            if (handTiles[i]) { anchor = handTiles[i]; break; }
        }

        initialFirstTileLocalPos = anchor ? anchor.transform.localPosition : Vector3.zero;
        initialHandTileOrder = new List<TileView>(handTiles);

        initialLocalRotations = new Quaternion[handTiles.Count];
        initialLocalScales = new Vector3[handTiles.Count];
        for (int i = 0; i < handTiles.Count; i++)
        {
            var tv = handTiles[i];
            initialLocalRotations[i] = tv ? tv.transform.localRotation : Quaternion.identity;
            initialLocalScales[i] = tv ? tv.transform.localScale : Vector3.one;
        }

        snapshotCaptured = true;
    }

    private void ResetRotatorPivots()
    {
        var rotator = GetRotator();
        if (rotator == null) return;
        rotator.CancelAndRestore();
    }

    void Start()
    {
        if (handTiles == null || handTiles.Count < 2)
            throw new Exception($"手牌数量至少需要2张，当前是 {handTiles?.Count ?? 0}");

        ConformLast();
    }

    public  List<TileView> GetTileViews() { return handTiles; }

    /// <summary>
    /// 动画式校正布局
    /// - AfterDahai：检查间距 → 有误则所有牌平移动画到正确位置 → 状态转 Normal
    /// - 其他状态：只摆正 TsumoHai
    /// </summary>
    public void ConformLast()
    {
        if (handTiles == null || handTiles.Count == 0) return;

        int count = Mathf.Clamp(actualTileCount, 0, handTiles.Count);
        if (count == 0) { UpdateTileActivation(); return; }

        Vector3 baseLocal = initialFirstTileLocalPos;
        // Vector3 baseLocal = handTiles[0].transform.localPosition;
        var targetLocals = BuildTargetLocalPositions(baseLocal, count);

        if (state == TehaiUIViewState.AfterDahai || state == TehaiUIViewState.Normal)
        {
            bool needAdjust = NeedsAdjust(targetLocals, count, spacingTolerance);
            if (needAdjust)
            {
                StopAllCoroutines();
                activeAdjustAnimations = 0;
                StartCoroutine(CoAdjustAll(targetLocals, count, () =>
                {
                    state = TehaiUIViewState.Normal;
                    UpdateTileActivation();
                }));
                return;
            }
            else
            {
                state = TehaiUIViewState.Normal;
            }
        }

        // 其他状态：直接把最后一张对齐
        if (count > 0)
        {
            int last = count - 1;
            handTiles[last].transform.localPosition = targetLocals[last];
        }

        UpdateTileActivation();
    }

    /// <summary>
    /// 根据 gapOfTiles 计算目标位置（局部坐标），最左边为锚点
    /// </summary>
    private Vector3[] BuildTargetLocalPositions(Vector3 baseLocal, int count)
    {
        var targets = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            targets[i] = baseLocal + new Vector3(0f, 0f, -gapOfTiles * i);
        }

        if (state == TehaiUIViewState.HasTsumo && count > 0)
        {
            int last = count - 1;
            targets[last] += tsumoOffset;
        }

        return targets;
    }

    /// <summary>
    /// 判断当前牌位置是否与目标差距大于容差
    /// </summary>
    private bool NeedsAdjust(Vector3[] targets, int count, float tol)
    {
        for (int i = 0; i < count; i++)
        {
            var cur = handTiles[i].transform.localPosition;
            if ((cur - targets[i]).sqrMagnitude > tol * tol)
                return true;
        }
        return false;
    }

    /// <summary>
    /// 平移动画，把所有牌从当前位置插值到目标位置
    /// </summary>
    private IEnumerator CoAdjustAll(Vector3[] targets, int count, Action onDone)
    {
        var starts = new Vector3[count];
        for (int i = 0; i < count; i++)
            starts[i] = handTiles[i].transform.localPosition;

        float t = 0f, dur = Mathf.Max(0.0001f, adjustDuration);
        activeAdjustAnimations++;
        while (t < 1f)
        {
            t += Time.deltaTime / dur;
            float u = adjustEase.Evaluate(Mathf.Clamp01(t));

            for (int i = 0; i < count; i++)
            {
                Vector3 p = Vector3.Lerp(starts[i], targets[i], u);
                handTiles[i].transform.localPosition = p;
            }
            yield return null;
        }

        // 强制终点对齐
        for (int i = 0; i < count; i++)
            handTiles[i].transform.localPosition = targets[i];

        onDone?.Invoke();
        activeAdjustAnimations = Mathf.Max(0, activeAdjustAnimations - 1);
    }

    /// <summary>
    /// 更新手牌数量
    /// </summary>
    private void UpdateTileCount(int newTileCount)
    {
        if (newTileCount < 1 || newTileCount > handTiles.Count)
        {
            Debug.LogWarning($"实际手牌数量必须在1-{handTiles.Count}之间，当前值：{newTileCount}");
            return;
        }
        if (newTileCount == actualTileCount) return;

        actualTileCount = newTileCount;
        ConformLast();
    }

    /// <summary>
    /// 控制哪些牌显示
    /// </summary>
    private void UpdateTileActivation()
    {
        for (int i = 0; i < handTiles.Count; i++)
        {
            handTiles[i].gameObject.SetActive(i < actualTileCount);
        }
    }

    public bool IsAdjusting => activeAdjustAnimations > 0;

    public IEnumerator WaitForAdjustments()
    {
        while (IsAdjusting)
        {
            yield return null;
        }
    }

    // 接口方法
    public void ResetAll()
    {
        CaptureInitialSnapshot();
        StopAllCoroutines();
        initialRevealRoutine = null;
        activeAdjustAnimations = 0;
        state = TehaiUIViewState.Normal;
        ResetRotatorPivots();

        if (handTiles == null || handTiles.Count == 0)
        {
            actualTileCount = 0;
            return;
        }

        RestoreInitialTileOrder();
        actualTileCount = Mathf.Min(13, handTiles.Count);

        Vector3 baseLocal = initialFirstTileLocalPos;
        if (!snapshotCaptured)
        {
            var anchor = handTiles[0];
            baseLocal = anchor ? anchor.transform.localPosition : Vector3.zero;
        }

        var targets = BuildTargetLocalPositions(baseLocal, handTiles.Count);

        for (int i = 0; i < handTiles.Count; i++)
        {
            var tv = handTiles[i];
            if (!tv) continue;
            tv.transform.localPosition = targets[i];
            if (initialLocalRotations != null && i < initialLocalRotations.Length)
                tv.transform.localRotation = initialLocalRotations[i];
            if (initialLocalScales != null && i < initialLocalScales.Length)
                tv.transform.localScale = initialLocalScales[i];
            tv.gameObject.SetActive(true);
        }

        UpdateTileActivation();
    }

    private void RestoreInitialTileOrder()
    {
        if (initialHandTileOrder == null || initialHandTileOrder.Count == 0)
        {
            return;
        }

        handTiles.Clear();
        for (int i = 0; i < initialHandTileOrder.Count; i++)
        {
            var tile = initialHandTileOrder[i];
            if (tile == null)
            {
                continue;
            }

            tile.transform.SetParent(transform, false);
            handTiles.Add(tile);
        }
    }

    public void RemoveTileForFuuro(TileView tile)
    {
        if (tile == null || handTiles == null || handTiles.Count == 0)
            return;

        int idx = handTiles.IndexOf(tile);
        if (idx < 0)
            return;

        int count = Mathf.Clamp(actualTileCount, 0, handTiles.Count);
        if (idx >= count)
            return;

        handTiles.RemoveAt(idx);
        handTiles.Insert(handTiles.Count, tile);

        actualTileCount = Mathf.Max(0, count - 1);
        tile.SetActive(false);
        UpdateTileActivation();
        state = TehaiUIViewState.AfterDahai;
    }

    public void SetTehai(TehaiUIViewState curState, List<Tile> tehai, bool lastTsumo)
    {
        state = curState;
        if (lastTsumo)
        {
            var tsumoHai = tehai[tehai.Count - 1];
            var lis = tehai.GetRange(0, tehai.Count - 1);
            if (lis.Count % 3 != 1)
                throw new Exception($"手牌长度必须为模3余1，当前长度：{lis.Count}");

            for (int i = 0; i < lis.Count; ++i)
                handTiles[i].SetCode(lis[i].ToString());

            UpdateTileCount(lis.Count + 1);
            handTiles[lis.Count].SetCode(tsumoHai.ToString());
        }
        else
        {
            for (int i = 0; i < tehai.Count; ++i)
                handTiles[i].SetCode(tehai[i].ToString());
            UpdateTileCount(tehai.Count);
        }
    }
    /// <summary>
    /// 打出手牌（按索引）:
    /// - 直接把 idx 对应的 TileView 移动到第15张位置（超出手牌范围）
    /// - handTiles 顺序调整，把这张放到末尾
    /// - actualTileCount -= 1
    /// - 不触发 ConformLast，由外部在合适时机统一调用
    /// </summary>
    public void DahaiTehaiIdx(int idx)
    {
        // 边界检查
        if (handTiles == null || handTiles.Count == 0) return;

        int count = Mathf.Clamp(actualTileCount, 0, handTiles.Count);
        if (count <= 0) return;

        if (idx < 0 || idx >= count)
        {
            Debug.LogWarning($"DahaiTehaiIdx: idx 越界 (idx={idx}, count={count})");
            return;
        }

        // 1) 取出要打出的牌
        TileView target = handTiles[idx];

        // 2) 把这张牌移到末尾（逻辑顺序上挪出去）
        handTiles.RemoveAt(idx);
        handTiles.Insert(handTiles.Count, target); // 放在列表最后（第15张位置）
        target.SetActive(false);

        // 3) 计算第15张位置并移动
        Vector3 baseLocal = handTiles[0].transform.localPosition;
        Vector3 outPos = baseLocal + new Vector3(0f, 0f, -gapOfTiles * count);
        target.transform.localPosition = outPos;

        // 4) 更新实际数量（少一张）
        actualTileCount = count - 1;

        // 5) 更新激活状态（前 actualTileCount 张仍然可见）
        UpdateTileActivation();

        // 状态切换为 AfterDahai（等外部 ConformLast）
        state = TehaiUIViewState.AfterDahai;
    }

    void IPlayerTehaiView.DahaiTehai(TehaiUIViewState curState, bool tsumoGiri)
    {
        throw new NotImplementedException();
    }

    public void InitialHandWithDrawAnim()
    {
        if (initialRevealRoutine != null)
        {
            StopCoroutine(initialRevealRoutine);
            initialRevealRoutine = null;
        }

        initialRevealRoutine = StartCoroutine(CoInitialHandReveal());
    }

    private IEnumerator CoInitialHandReveal()
    {
        if (handTiles == null || handTiles.Count == 0)
            yield break;

        int maxReveal = Mathf.Min(handTiles.Count, 13);

        for (int i = 0; i < maxReveal; i++)
        {
            if (handTiles[i])
                handTiles[i].gameObject.SetActive(false);
        }

        actualTileCount = 0;
        UpdateTileActivation();

        int[] batches = { 4, 4, 4, 1 };
        int revealIndex = 0;

        foreach (var batch in batches)
        {
            for (int i = 0; i < batch && revealIndex < maxReveal; i++)
            {
                var tile = handTiles[revealIndex++];
                if (tile)
                    tile.gameObject.SetActive(true);
            }

            actualTileCount = Mathf.Min(revealIndex, maxReveal);
            UpdateTileActivation();

            if (revealIndex >= maxReveal)
                break;

            yield return new WaitForSeconds(0.25f);
        }

        initialRevealRoutine = null;
    }

}
