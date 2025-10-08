using UnityEngine;
using System.Collections.Generic;

public class TestTehaiLayDownAnim : MonoBehaviour
{
    [Header("Refs")]
    public PlayerTehaiView tehaiView;   // 手牌视图
    public TehaiRotator rotator;        // 挂在 Tehai 节点上的 TehaiRotator

    [Header("Initial Hand (3N+1)")]
    public string initialTehai = "123456789m123p1s";

    [Header("Rotate Range (inclusive)")]
    public int rangeStart = 0;
    public int rangeEnd = 3;

    // 内部维护 3N+1 作为基线
    private List<Tile> _current;
    // 0=摸牌 → 1=向前放倒 → 2=翻回来 → 3=向后放倒
    private int step = 0;

    void Start() { ResetHand(); }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (!tehaiView || !rotator)
            {
                Debug.LogWarning("请拖齐 tehaiView / rotator。");
                return;
            }
            StepOnce();
        }
    }

    private void StepOnce()
    {
        switch (step)
        {
            case 0: // 1) 摸牌
                {
                    Ensure3NPlus1OrReset();
                    var baseTehai = new Tehai(_current);
                    var tsumoTile = _current[_current.Count - 1];   // 简单用最后一张当摸牌
                    var withTsumo = baseTehai + tsumoTile;          // 3N+2

                    tehaiView.SetTehai(TehaiUIViewState.HasTsumo, withTsumo.GetTiles(), true);
                    tehaiView.ConformLast();
                    Debug.Log("[Step0] 摸牌 → SetTehai 3N+2");
                    step = 1;
                    break;
                }
            case 1: // 2) 向前放倒
                {
                    rotator.RotateRange(rangeStart, rangeEnd, LayDownDirection.Forward);
                    Debug.Log("[Step1] 向前放倒 (Front -90°)");
                    step = 2;
                    break;
                }
            case 2: // 3) 翻回来
                {
                    rotator.RotateRange(rangeStart, rangeEnd, LayDownDirection.Backward, LayDownDirection.Forward);
                    Debug.Log("[Step2] 翻回来 (Front +90°)");
                    step = 3;
                    break;
                }
            case 3: // 4) 向后放倒
                {
                    rotator.RotateRange(rangeStart, rangeEnd, LayDownDirection.Backward);
                    Debug.Log("[Step3] 向后放倒 (Back +90°)");
                    step = 4; // 回到摸牌
                    break;
                }
            case 4: // 4) 返回来
                {
                    rotator.RotateRange(rangeStart, rangeEnd, LayDownDirection.Forward, LayDownDirection.Backward);
                    Debug.Log("[Step4] 返回来");
                    step = 0; // 回到摸牌
                    break;
                }
        }
    }

    [ContextMenu("Reset Hand")]
    private void ResetHand()
    {
        var t = new Tehai(initialTehai);
        _current = new List<Tile>(t.GetTiles());
        if (_current.Count % 3 != 1)
            Debug.LogWarning($"初始牌应为 3N+1，当前 {_current.Count}");
        step = 0;
        Debug.Log("[Reset] Hand 重置，等待 Step0（摸牌）");
    }

    private void Ensure3NPlus1OrReset()
    {
        int n = _current?.Count ?? 0;
        if (n <= 0) { ResetHand(); return; }
        if (n % 3 == 1) return;

        int target = n - ((n - 1) % 3);
        if (target < 1) ResetHand();
        else if (target != n) _current = _current.GetRange(0, target);
    }
}
