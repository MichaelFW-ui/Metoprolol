using UnityEngine;
using System.Collections.Generic;

public class TestTehaiAnim : MonoBehaviour
{
    [Header("Refs")]
    public PlayerTehaiView tehaiView;
    public Transform endAnchor;        // 拖“终点锚点”(比如Kawa某格子的空节点)
    public DahaiAnimController anim;   // 拖 AnimCoordinator

    [Header("Initial Hand (3N+1)")]
    public string initialTehai = "123456789m123p1s";

    private List<Tile> _current;   // 永远维护 3N+1 的手牌
    private int step = 0;          // 0=SetTehai, 1=DahaiTehaiIdx, 2=ConformLast



    void Start()
    {
        ResetHand();
        if (tehaiView != null)
        {
            tehaiView.InitialHandWithDrawAnim();
            Debug.Log("[Init] PlayerTehaiView 执行 4-4-4-1 发牌动画");
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (tehaiView == null) { Debug.LogWarning("tehaiView 未赋值"); return; }
            StepOnce();
        }
    }

    private void StepOnce()
    {
        switch (step)
        {
            case 0: // 1. SetTehai → 构造 3N+2 下发
                {
                    var baseTehai = new Tehai(_current);
                    // 模拟摸牌 → 这里简单用最后一张复制一遍作为 tsumo
                    var tsumoTile = _current[_current.Count - 1];
                    var tehaiWithTsumo = baseTehai + tsumoTile;

                    tehaiView.SetTehai(TehaiUIViewState.HasTsumo, tehaiWithTsumo.GetTiles(), true);
                    Debug.Log("[Step0] SetTehai → 3N+2 状态下发");
                    step = 1;
                    break;
                }
            case 1: // 2. 随机打一张（不触发 ConformLast）
                {
                    int count = _current.Count + 1; // 3N+2
                    int maxIdx = Mathf.Min(14, count - 1);
                    int idx = Random.Range(1, maxIdx + 1);
                    var tv = tehaiView.GetTileViews()[idx];
                    TestOneShotAnim(tv);
                    tehaiView.DahaiTehaiIdx(idx);
                    
                    Debug.Log($"[Step1] 打出 idx={idx}，View 未归位");
                    step = 2;
                    break;
                }
            case 2: // 3. 调整间距动画
                {
                    tehaiView.ConformLast();
                    Debug.Log("[Step2] ConformLast → 手牌归位");
                    // 一轮结束，回到 step0，进入下一轮
                    step = 0;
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
        Debug.Log("[Reset] Hand 重置，等待 Step0");
    }
    
    public void TestOneShotAnim(TileView startTile)
    {
        // 1) 给起点牌设置一个面（可选）
        if (startTile != null && string.IsNullOrEmpty(startTile.GetCode()))
            startTile.SetCode("7p"); // 例：五万，按你自己的编码

        startTile.gameObject.SetActive(false);
        // 2) 开始动画
        anim.Play(startTile, endAnchor, onComplete: () =>
        {
            // 3) 回调里：目标显牌 or 恢复源牌（演示用其一）
            //   真实项目里：这里通常是叫 KawaView.RevealAt(...)
            // startTile.gameObject.SetActive(true);  // 演示：把源牌再亮起来
            Debug.Log("Dahai animation done.");
        });
    }
}
