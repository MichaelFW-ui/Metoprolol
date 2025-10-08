using System.Collections.Generic;
using UnityEngine;
using System;

class YamaView : MonoBehaviour, IYamaView
{
    [SerializeField] private List<TileView> yamaTiles = new List<TileView>();
    [SerializeField] private int simulateDice = 7;
    [SerializeField] private bool gameStart = false;

    // 座位编号（逆时针）：0=自己, 1=下家, 2=对家, 3=上家
    [SerializeField] public int oyaFrom = 0;

    private const int TilesTotal = 136;
    private const int StacksPerSide = 17;
    private const int Sides = 4;
    private const int StacksTotal = StacksPerSide * Sides; // 68
    private const int TilesPerStack = 2;
    private const int DoraStacks = 7;   // 王牌7墩=14张
    private const int DoraTiles = DoraStacks * TilesPerStack;
    private const int LiveTilesTotal = TilesTotal - DoraTiles; // 122

    private bool initialized = false;
    private int diceX = 0;
    private readonly HashSet<int> flippedIndices = new HashSet<int>();

    // yama 的线性顺序：“从自己侧右端开始，沿桌顺时针”；因此：
    // 0=自己侧右端，17=上家侧右端，34=对家侧右端，51=下家侧右端
    private static readonly int[] SeatRightEdgeStack = new int[4] { 0, 51, 34, 17 };

    // 活墙 / 王牌区 指针（墩 + 墩内上/下(0/1)）
    private int liveStartStack, liveStackPtr, liveIntraPtr;
    private int deadStartStack, deadEndStack, deadStackPtr, deadIntraPtr;

    // 统计活墙摸了多少张（用于“活墙取尽”的提示）
    private int liveDrawCount = 0;

    void Awake()
    {
        if (yamaTiles == null || yamaTiles.Count != TilesTotal)
            throw new Exception($"游戏开始前应当有136张山牌。 实际: {yamaTiles?.Count ?? 0}");

        // 不自动开局，交给 Inspector 上的按钮
    }

    /// <summary>
    /// 掷骰并布局断口/王牌/活墙起点。
    /// </summary>
    public void SimulateDiceAt(int num)
    {
        if (num < 2 || num > 12) throw new ArgumentOutOfRangeException(nameof(num));
        if (oyaFrom < 0 || oyaFrom > 3) throw new ArgumentOutOfRangeException(nameof(oyaFrom));

        diceX = num;

        // 1) 被切的列：从庄家出发逆时针数 X
        int cutSeat = (oyaFrom + (num - 1)) & 3;

        // 2) 该列右端（从右往左数的起点）
        int rightEdge = SeatRightEdgeStack[cutSeat];

        // 3) 断口：从右往左数第 X 墩；断口在该墩之后
        int breakAfterStack = AddStacks(rightEdge, num - 1);
        liveStartStack = AddStacks(breakAfterStack, 1);

        // 4) 王牌区：断口“右侧”的 7 墩（向右回去=索引递减方向）
        deadEndStack   = breakAfterStack;
        deadStartStack = AddStacks(breakAfterStack, -(DoraStacks - 1));

        // 5) 初始化两套指针
        liveStackPtr = liveStartStack; liveIntraPtr = 0;
        deadStackPtr = breakAfterStack; deadIntraPtr = 0;

        liveDrawCount = 0;
        initialized = true;
        gameStart = true;

        // —— 自检（开发期安全网）——
        if (IsStackWithinDeadWall(liveStartStack))
            throw new Exception("初始化错误：活墙起点落在王牌区。");

        for (int i = 0; i < 53; ++i)
        {
            DrawNormal();
        }

#if UNITY_EDITOR
        UnityEngine.Debug.Log($"[Yama] oya={oyaFrom}, dice={num}, cutSeat={cutSeat}, rightEdge={rightEdge}, " +
                              $"breakAfter={breakAfterStack}, liveStart={liveStartStack}, dead=[{deadStartStack}..{deadEndStack}]");
#endif
    }

    /// <summary>
    /// 设置第 idx 张宝牌指示（Editor 调试入口用）。idx 取 0..4（初始+最多4次杠）。
    /// </summary>
    public void SetDoraIndicator(int idx, Tile tile)
    {
        if (!initialized) throw new InvalidOperationException("请先掷骰初始化。");
        if (idx < 0 || idx >= DoraStacks - 2) throw new ArgumentOutOfRangeException(nameof(idx)); // 0..4
        if (tile == null) throw new ArgumentNullException(nameof(tile));

        // deadStartStack 是“最右端”的那一墩（靠近断口一侧）；常见摆法：第1张指示翻“远端第5墩的上张”
        // 你的逻辑：从 far 到 near：idx=0 对应 far(5th)，idx=4 对应 near(1st)
        int stack = AddStacks(deadStartStack, DoraStacks - 2 - idx - 1); // 4..0
        int yidx  = StackIntraToYamaIndex(stack, 0); // 上张

        yamaTiles[yidx].SetCode(tile.ToString());
        yamaTiles[yidx].SetFlip();
        flippedIndices.Add(yidx);
#if UNITY_EDITOR
        UnityEngine.Debug.Log($"[Yama] Set Dora idx={idx} at stack={stack} (yidx={yidx}).");
#endif
    }

    /// <summary>
    /// 岭上摸牌（从王牌区取）：堆内 上->下，取完下后“向右”递减一墩。
    /// </summary>
    public void DrawFromRinnshan()
    {
        if (!initialized) throw new InvalidOperationException("请先掷骰初始化。");
        if (IsDeadWallExhausted()) throw new InvalidOperationException("王牌（岭上）已取尽。");

        int yidx = StackIntraToYamaIndex(deadStackPtr, deadIntraPtr);
        TakeTileAtYamaIndex(yidx);
        AdvanceDeadPtr();
    }

    /// <summary>
    /// 普通摸牌：沿活墙顺序取，不跨入王牌区。
    /// </summary>
    public void DrawNormal()
    {
        if (!initialized) throw new InvalidOperationException("请先掷骰初始化。");
        if (IsLiveWallExhausted()) throw new InvalidOperationException("活墙已取尽。");

        if (IsStackWithinDeadWall(liveStackPtr))
            throw new InvalidOperationException("活墙指针进入了王牌区，请检查指针推进或对局流程。");

        int yidx = StackIntraToYamaIndex(liveStackPtr, liveIntraPtr);
        TakeTileAtYamaIndex(yidx);
        liveDrawCount++;
        AdvanceLivePtr();

        if (IsStackWithinDeadWall(liveStackPtr))
            throw new InvalidOperationException("活墙推进后进入王牌区，请在上层逻辑终止摸牌。");
    }

    // ===== 指针推进 =====
    private void AdvanceLivePtr()
    {
        if (liveIntraPtr == 0) liveIntraPtr = 1;
        else { liveIntraPtr = 0; liveStackPtr = AddStacks(liveStackPtr, 1); }
    }

    private void AdvanceDeadPtr()
    {
        if (deadIntraPtr == 0) deadIntraPtr = 1;
        else
        {
            if (deadStackPtr == deadStartStack) // 到了最右端再 -1 就越过王牌区：钉死在起点的下
            {
                deadStackPtr = deadStartStack;
                deadIntraPtr = 1;
            }
            else
            {
                deadStackPtr = AddStacks(deadStackPtr, -1);
                deadIntraPtr = 0;
            }
        }
    }

    // ===== 判定辅助 =====
    private bool IsStackWithinDeadWall(int stack)
    {
        if (deadStartStack <= deadEndStack)
            return stack >= deadStartStack && stack <= deadEndStack;
        return (stack >= deadStartStack && stack < StacksTotal) || (stack >= 0 && stack <= deadEndStack);
    }

    private bool IsDeadWallExhausted()
    {
        // 王牌 14 张全部被取走：检查 deadStart..deadEnd 区间是否全不可见（或你自己的Taken标记）
        int taken = 0;
        for (int i = 0; i < DoraTiles; i++)
        {
            int s = AddStacks(deadStartStack, i / 2);
            int intra = i % 2;
            int y = StackIntraToYamaIndex(s, intra);
            if (!yamaTiles[y].gameObject.activeSelf) taken++;
        }
        return taken >= DoraTiles;
    }

    private bool IsLiveWallExhausted() => liveDrawCount >= LiveTilesTotal;

    // ===== 索引换算 =====
    private static int AddStacks(int baseStack, int delta)
    {
        int x = (baseStack + delta) % StacksTotal;
        return x < 0 ? x + StacksTotal : x;
    }

    private static int StackIntraToLinear(int stack, int intra) => stack * TilesPerStack + intra;

    private int StackIntraToYamaIndex(int stack, int intra)
    {
        int linear = StackIntraToLinear(stack, intra);
        return linear; // yamaTiles 线性顺序即为此
    }

    // ===== 可视化/取牌动作（按你的 TileView 实现改） =====
    private void TakeTileAtYamaIndex(int yidx)
    {
        // 你的实现：直接隐藏 GameObject 代表已取走
        yamaTiles[yidx].SetActive(false);
    }

    public void ResetAll()
    {
        if (yamaTiles != null)
        {
            foreach (var tileView in yamaTiles)
            {
                tileView?.SetActive(true);
            }
        }

        if (flippedIndices.Count > 0)
        {
            foreach (var idx in new List<int>(flippedIndices))
            {
                if (idx >= 0 && idx < yamaTiles.Count && yamaTiles[idx] != null)
                {
                    yamaTiles[idx].SetFlip();
                }
            }
            flippedIndices.Clear();
        }

        initialized = false;
        gameStart = false;
        diceX = 0;
        liveStartStack = liveStackPtr = liveIntraPtr = 0;
        deadStartStack = deadEndStack = deadStackPtr = deadIntraPtr = 0;
        liveDrawCount = 0;
    }

    // —— 以下是 Editor-only 的快速测试入口（非运行时逻辑）——
#if UNITY_EDITOR
    [ContextMenu("TEST/掷骰并初始化（simulateDice）")]
    private void __Test_SimulateDice()
    {
        SimulateDiceAt(simulateDice);
    }

    [ContextMenu("TEST/摸一张（普通）")]
    private void __Test_DrawNormalOnce()
    {
        DrawNormal();
    }

    [ContextMenu("TEST/摸一张（岭上）")]
    private void __Test_DrawRinshanOnce()
    {
        DrawFromRinnshan();
    }

    [ContextMenu("TEST/翻起初始宝牌指示（idx=0）")]
    private void __Test_SetDora0()
    {
        // 这里随便造一个 Tile；你项目中可替换成真实 Tile
        var t = new Tile("1m");
        SetDoraIndicator(0, t);
    }
#endif
}
