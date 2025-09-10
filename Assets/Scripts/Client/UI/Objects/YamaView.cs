using System.Collections.Generic;
using UnityEngine;
using System;

class YamaView : MonoBehaviour, IYamaView
{
    [SerializeField] private List<TileView> yamaTiles = new List<TileView>();
    [SerializeField] private int simulateDice = 7;
    [SerializeField] private bool gameStart = false;

    // 座位编号（逆时针）：0=自己, 1=下家, 2=对家, 3=上家
    [SerializeField] private int oyaFrom = 0;

    private const int TilesTotal = 136;
    private const int StacksPerSide = 17;
    private const int Sides = 4;
    private const int StacksTotal = StacksPerSide * Sides; // 68
    private const int TilesPerStack = 2;
    private const int DoraStacks = 7;   // 王牌7墩=14张
    private const int DoraTiles = DoraStacks * TilesPerStack;

    private bool initialized = false;
    private int diceX = 0;

    // === 关键：每个座位“面前那一侧”的右端，对应 68-环上的起始堆索引 ===
    // yama 的线性顺序是“从自己侧右端开始，沿桌顺时针推进”；因此：
    // seat 0(自己)→0, seat 3(上家)→17, seat 2(对家)→34, seat 1(下家)→51
    private static readonly int[] SeatRightEdgeStack = new int[4] { 0, 51, 34, 17 };

    // 活墙 / 王牌区 指针
    private int liveStartStack, liveStackPtr, liveIntraPtr; // 0=上,1=下
    private int deadStartStack, deadEndStack, deadStackPtr, deadIntraPtr;

    void Awake()
    {
        if (yamaTiles == null || yamaTiles.Count != TilesTotal)
            throw new Exception($"游戏开始前应当有136张山牌。 实际: {yamaTiles?.Count ?? 0}");

        // if (!gameStart && simulateDice >= 2 && simulateDice <= 12)
        //     SimulateDiceAt(simulateDice);
    }

    public void SimulateDiceAt(int num)
    {
        throw new Exception("代码没有经过测试");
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

        // 4) 王牌区：断口“右侧”的 7 墩（向右回去）
        deadEndStack   = breakAfterStack;
        deadStartStack = AddStacks(breakAfterStack, -(DoraStacks - 1));

        // 5) 初始化两套指针
        liveStackPtr = liveStartStack; liveIntraPtr = 0;
        deadStackPtr = deadStartStack; deadIntraPtr = 0;

        initialized = true;
        gameStart = true;
    }

    // idx=0..13：从 deadStartStack 的“上”开始数
    public void SetDoraIndicator(int idx, Tile tile)
    {
        if (!initialized) throw new InvalidOperationException("请先掷骰初始化。");
        if (idx < 0 || idx >= DoraTiles) throw new ArgumentOutOfRangeException(nameof(idx));
        if (tile == null) throw new ArgumentNullException(nameof(tile));

        int stack = AddStacks(deadStartStack, idx / TilesPerStack);
        int intra = idx % TilesPerStack;
        int yidx  = StackIntraToYamaIndex(stack, intra);

        // yamaTiles[yidx].SetTile(tile);
        // yamaTiles[yidx].RevealAsDoraIndicator?.Invoke();
    }

    public void DrawFromRinnshan()
    {
        if (!initialized) throw new InvalidOperationException("请先掷骰初始化。");
        if (IsDeadWallExhausted()) throw new InvalidOperationException("王牌（岭上）已取尽。");

        int yidx = StackIntraToYamaIndex(deadStackPtr, deadIntraPtr);
        TakeTileAtYamaIndex(yidx);
        AdvanceDeadPtr();
    }

    public void DrawNormal()
    {
        if (!initialized) throw new InvalidOperationException("请先掷骰初始化。");

        EnsureLivePtrNotInDeadWall();
        int yidx = StackIntraToYamaIndex(liveStackPtr, liveIntraPtr);
        TakeTileAtYamaIndex(yidx);
        AdvanceLivePtrSkippingDeadWall();
    }

    // ===== 指针推进 & 区间判断 =====
    private void AdvanceLivePtrSkippingDeadWall()
    {
        if (liveIntraPtr == 0) liveIntraPtr = 1;
        else { liveIntraPtr = 0; liveStackPtr = AddStacks(liveStackPtr, 1); }

        if (IsStackWithinDeadWall(liveStackPtr))
        {
            liveStackPtr = AddStacks(deadEndStack, 1);
            liveIntraPtr = 0;
        }
    }

    private void AdvanceDeadPtr()
    {
        if (deadIntraPtr == 0) deadIntraPtr = 1;
        else
        {
            if (deadStackPtr == deadEndStack) { deadStackPtr = deadEndStack; deadIntraPtr = 1; }
            else { deadStackPtr = AddStacks(deadStackPtr, 1); deadIntraPtr = 0; }
        }
    }

    private bool IsDeadWallExhausted()
    {
        if (deadStackPtr == deadEndStack && deadIntraPtr == 1)
        {
            int lastIdx = StackIntraToYamaIndex(deadStackPtr, deadIntraPtr);
            // return yamaTiles[lastIdx].IsTaken;
            return true;
        }
        return false;
    }

    private void EnsureLivePtrNotInDeadWall()
    {
        if (IsStackWithinDeadWall(liveStackPtr))
        {
            liveStackPtr = AddStacks(deadEndStack, 1);
            liveIntraPtr = 0;
        }
    }

    private bool IsStackWithinDeadWall(int stack)
    {
        if (deadStartStack <= deadEndStack)
            return stack >= deadStartStack && stack <= deadEndStack;
        else
            return (stack >= deadStartStack && stack < StacksTotal) || (stack >= 0 && stack <= deadEndStack);
    }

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
        // var tv = yamaTiles[yidx];
        // if (tv.IsTaken) throw new InvalidOperationException($"该位置的牌已被取走：yama[{yidx}]。");
        // tv.Take();
    }
}
