using System.Collections.Generic;
using UnityEngine;
using System;

// 牌放倒方向枚举
public enum LayDownDirection
{
    Forward,    // 向前放倒 (z轴-90度)
    Backward    // 向后放倒 (z轴+90度)
}

public class PlayerTehaiView : MonoBehaviour, IPlayerTehaiView
{
    // 存储14张手牌的列表
    [SerializeField] private List<TileView> handTiles = new List<TileView>();
    [SerializeField] private bool useLocalSpace = true;     // 用父物体的本地坐标做判定与位移更稳
    [SerializeField] private bool activateAllExceptLast = true; // true=只激活前13张；false=全部激活
    [SerializeField] private float orderEpsilon = 1e-4f;    // 顺序判定的容差
    [SerializeField] private Transform targetTransformObject;     // 目标Transform对象，用于牌放倒时的参考




    void Start()
    {
        if (handTiles == null || handTiles.Count != 14)
            throw new Exception($"手牌数量必须是14，当前是 {handTiles?.Count ?? 0}");

        EstimateAndConformLast();
    }

    void Update()
    {
        
    }

    private void EstimateAndConformLast()
    {
        // 1) 取坐标（本地或世界）
        var parent = transform;
        Vector3[] ps = new Vector3[handTiles.Count];
        for (int i = 0; i < handTiles.Count; i++)
        {
            ps[i] = useLocalSpace
                ? parent.InverseTransformPoint(handTiles[i].transform.position)
                : handTiles[i].transform.position;
        }

        // 2) 估计主方向（由相邻差分向量求和，再归一化；避免假定X/Y轴）
        Vector3 dir = EstimateMainDirection(ps);
        if (dir.sqrMagnitude < 1e-8f)
            throw new Exception("无法估计手牌排列方向（点过于重合或方向混乱）。");

        // 3) 投影并校验单调性
        float[] s = new float[ps.Length];
        for (int i = 0; i < ps.Length; i++) s[i] = Vector3.Dot(ps[i], dir);

        for (int i = 0; i < s.Length - 1; i++)
        {
            if (!(s[i + 1] > s[i] + orderEpsilon))
                throw new Exception($"手牌顺序错误：第 {i}->{i + 1} 张在主方向上未严格递增。");
        }

        // 4) 以相邻投影差分的“中位数”作为间距
        float[] gaps = new float[s.Length - 1];
        for (int i = 0; i < gaps.Length; i++) gaps[i] = Mathf.Max(0f, s[i + 1] - s[i]);
        float spacing = Median(gaps);
        if (spacing <= 0f)
            throw new Exception("无法计算有效的牌间距（投影间距非正）。");

        // 5) 将最后一张沿主方向再平移半个间距
        //    注意：若使用本地系，需要把方向向量变回世界位移向量
        Vector3 worldShift = useLocalSpace
            ? parent.TransformVector(dir * (spacing * 0.5f))
            : dir * (spacing * 0.5f);

        var last = handTiles[handTiles.Count - 1];
        last.transform.position += worldShift;

        // 6) 激活控制：除最后一张外全激活（按你之前的要求）
        if (activateAllExceptLast)
        {
            for (int i = 0; i < handTiles.Count - 1; i++) handTiles[i].gameObject.SetActive(true);
            handTiles[handTiles.Count - 1].gameObject.SetActive(false);
        }
        else
        {
            foreach (var t in handTiles) t.gameObject.SetActive(true);
        }
    }

    private static Vector3 EstimateMainDirection(Vector3[] ps)
    {
        Vector3 acc = Vector3.zero;
        for (int i = 0; i < ps.Length - 1; i++)
        {
            var d = ps[i + 1] - ps[i];
            // 忽略极小差分，避免噪声扰动方向
            if (d.sqrMagnitude > 1e-8f) acc += d.normalized;
        }
        if (acc.sqrMagnitude < 1e-8f) acc = (ps[^1] - ps[0]); // 退化：首尾向量
        return acc.normalized;
    }

    private static float Median(float[] a)
    {
        if (a.Length == 0) return 0f;
        var arr = (float[])a.Clone();
        Array.Sort(arr);
        int n = arr.Length;
        return (n % 2 == 1) ? arr[n / 2] : 0.5f * (arr[n / 2 - 1] + arr[n / 2]);
    }



    public void SetTehai(Tehai tehai)
    {

    }
    public  void SetFuuroNum(int num)
    {

    }

    public void SetTsumoTile(Tile tile)
    {

    }

    public void ClearAll()
    {

    }

    /// <summary>
    /// 将targetTransformObject放倒（手牌会跟随旋转）
    /// </summary>
    /// <param name="direction">放倒方向</param>
    public void LayDown(LayDownDirection direction)
    {
        if (targetTransformObject == null)
        {
            Debug.LogWarning("Target Transform Object 未设置，无法执行LayDown操作");
            return;
        }

        float zRotation = direction switch
        {
            LayDownDirection.Forward => -90f,
            LayDownDirection.Backward => 90f,
            _ => 0f
        };

        // 直接旋转targetTransformObject，手牌会自动跟随
        targetTransformObject.localRotation = Quaternion.Euler(0f, 0f, zRotation);

        Debug.Log($"Target Transform Object已放倒，方向: {direction}，Z轴旋转: {zRotation}度");
    }

    /// <summary>
    /// 将targetTransformObject立起（手牌会跟随恢复）
    /// </summary>
    public void StandUp()
    {
        if (targetTransformObject == null)
        {
            Debug.LogWarning("Target Transform Object 未设置，无法执行StandUp操作");
            return;
        }

        // 恢复targetTransformObject的旋转，手牌会自动跟随
        targetTransformObject.localRotation = Quaternion.Euler(0f, 0f, 0f);

        Debug.Log("Target Transform Object已立起");
    }

    /// <summary>
    /// 获取当前targetTransformObject
    /// </summary>
    public Transform GetTargetTransformObject()
    {
        return targetTransformObject;
    }

    /// <summary>
    /// 设置targetTransformObject
    /// </summary>
    public void SetTargetTransformObject(Transform newTarget)
    {
        targetTransformObject = newTarget;
        Debug.Log($"Target Transform Object 已设置为: {newTarget?.name ?? "null"}");
    }

}
