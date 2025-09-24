using System.Collections.Generic;
using UnityEngine;
using System;
using System.Numerics;
using Vector3 = UnityEngine.Vector3;

// 牌放倒方向枚举
public enum LayDownDirection
{
    Forward,    // 向前放倒 (z轴-90度)
    Backward    // 向后放倒 (z轴+90度)
}

public enum TehaiUIViewState
{
    Normal, //3N+1，最后一张牌不位移。应当确保当前牌间距正确。
    HasTsumo, // 3N+2，最后一张牌位移。应当确保当前牌间距正确。
    HasFuuro, // 3N+2，但是最后一张牌不位移。应当确保当前牌间距正确。
    AfterDahai // 3N+1，但是牌的间距可能不对。需要调整为正确间距之后转为Normal
}
// [ExecuteAlways]
public class PlayerTehaiView : MonoBehaviour, IPlayerTehaiView
{
    // 存储14张手牌的列表
    [SerializeField] private List<TileView> handTiles = new List<TileView>();

    [SerializeField] private UnityEngine.Vector3 tsumoOffset = new UnityEngine.Vector3(0.0f, 0.0f, -0.03f);

    [SerializeField] private TehaiUIViewState state = TehaiUIViewState.Normal;

    [SerializeField] private float gapOfTiles = 0.06f;

    // 保存摸牌的原始位置，避免重复偏移
    private Vector3? originalTsumoPosition = null;
    // 实际手牌长度（可能小于14张）
    private int actualTileCount = 14;

    private TileView GetTsumoHai()
    {
        if (actualTileCount % 3 != 2)
            throw new Exception("没有TsumoHai的可能性");
        return handTiles[actualTileCount - 1];
    }



    void Start()
    {
        if (handTiles == null || handTiles.Count < 2)
            throw new Exception($"手牌数量至少需要2张，当前是 {handTiles?.Count ?? 0}");

        // 初始化时调整最后一张牌的位置
        ConformLast();
    }

    void Update()
    {
        // ConformLast();
    }


    /// <summary>
    /// 调整实际手牌中最后一张牌的位置
    /// 根据shouldOffsetLastTile决定是否位移
    /// true: 应用tsumoOffset偏移
    /// false: 恢复到原始位置
    /// </summary>
    public void ConformLast()
    {
        if (actualTileCount < 1)
        {
            Debug.LogWarning("实际手牌数量为0，无需调整");
            return;
        }

        var lastActualTile = handTiles[actualTileCount - 1];

        // 第一次调用时保存原始位置
        if (!originalTsumoPosition.HasValue)
        {
            originalTsumoPosition = lastActualTile.transform.position;
        }

        // 根据shouldOffsetLastTile决定位置
        if (state == TehaiUIViewState.HasTsumo)
        {
            // 应用偏移
            lastActualTile.transform.position = originalTsumoPosition.Value + tsumoOffset;
        }
        else
        {
            // 恢复到原始位置
            lastActualTile.transform.position = originalTsumoPosition.Value;
        }

        // 激活控制：根据实际手牌长度和设置来决定
        UpdateTileActivation();
    }

    /// <summary>
    /// 更新牌的激活状态
    /// 基于actualTileCount来隐藏多余的牌
    /// </summary>
    private void UpdateTileActivation()
    {
        for (int i = 0; i < handTiles.Count; i++)
        {
            handTiles[i].gameObject.SetActive(i < actualTileCount);
        }
    }

    /// <summary>
    /// 更新实际手牌数量
    /// </summary>
    /// <param name="newTileCount">新的实际手牌数量（1-14）</param>
    public void UpdateTileCount(int newTileCount)
    {
        if (newTileCount < 1 || newTileCount > handTiles.Count)
        {
            Debug.LogWarning($"实际手牌数量必须在1-{handTiles.Count}之间，当前值：{newTileCount}");
            return;
        }

        if (newTileCount == actualTileCount)
        {
            return; // 没有变化
        }

        // 手牌数量变化后，需要重置原始位置
        originalTsumoPosition = null;
        actualTileCount = newTileCount;

        // 手牌数量变化后，需要重新调整最后一张牌的位置
        ConformLast();
    }






    public void ResetAll()
    {

    }

    public void SetTehai(TehaiUIViewState curState, Tehai tehai, bool lastTsumo)
    {
        state = curState;
        if (lastTsumo)
        {
            var tsumoHai = tehai.GetTiles()[-1];
            var restTehai = tehai - tsumoHai;
            var lis = restTehai.GetTiles();
            if (lis.Count % 3 != 1)
            {
                throw new Exception($"手牌长度必须为模3余1（1,4,7,10,13），当前长度：{lis.Count}");
            }
            for (int i = 0; i < lis.Count; ++i)
            {
                handTiles[i].SetCode(lis[i].ToString());
            }
            UpdateTileCount(lis.Count + 1);
            handTiles[lis.Count].SetCode(tsumoHai.ToString());
        }
        else
        {
            var lis = tehai.GetTiles();
            for (int i = 0; i < lis.Count; ++i)
            {
                handTiles[i].SetCode(lis[i].ToString());
            }
             UpdateTileCount(lis.Count);
        }
    }

    void DahaiTehaiIdx(int idx)
    {

        throw new NotImplementedException();
    }

    void IPlayerTehaiView.DahaiTehai(TehaiUIViewState curState, bool tsumoGiri)
    {
        throw new NotImplementedException();
    }
}
