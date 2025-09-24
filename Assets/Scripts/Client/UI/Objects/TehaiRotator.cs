using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TehaiRotator : MonoBehaviour
{
    [Header("Refs")]
    public PlayerTehaiView tehaiView;
    public Transform rotBack;   // RotBack 节点
    public Transform rotFront;  // RotFront 节点

    [Header("Params")]
    public float rotateDuration = 0.3f;
    public AnimationCurve ease = AnimationCurve.EaseInOut(0, 0, 1, 1);

    public void RotateRange(int startIdx, int endIdx, LayDownDirection dir)
    {
        StartCoroutine(CoRotateRange(startIdx, endIdx, dir));
    }

    public void RotateRange(int startIdx, int endIdx, LayDownDirection dir, LayDownDirection forceUsePivotDir)
    {
        StartCoroutine(CoRotateRange(startIdx, endIdx, dir, forceUsePivotDir));
    }

    private IEnumerator CoRotateRange(int start, int end, LayDownDirection dir, LayDownDirection forceUsePivotDir)
    {
        var tiles = tehaiView.GetTileViews();
        if (start < 0 || end >= tiles.Count || start > end) yield break;

        // 选定旋转中心
        Transform pivot = (forceUsePivotDir == LayDownDirection.Backward) ? rotBack : rotFront;

        // 把选中的牌挂到 pivot 下，保持世界坐标
        for (int i = start; i <= end; i++)
            tiles[i].transform.SetParent(pivot, true);

        Quaternion r0 = pivot.localRotation;
        Quaternion r1 = r0 * Quaternion.Euler(0, 0, (dir == LayDownDirection.Backward ? +90f : -90f));

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / rotateDuration;
            float u = ease.Evaluate(Mathf.Clamp01(t));
            pivot.localRotation = Quaternion.Slerp(r0, r1, u);
            yield return null;
        }
        pivot.localRotation = r1;

        // 还原父节点（TehaiView），保持世界坐标
        for (int i = start; i <= end; i++)
            tiles[i].transform.SetParent(tehaiView.transform, true);
    }

    private IEnumerator CoRotateRange(int start, int end, LayDownDirection dir)
    {
        var tiles = tehaiView.GetTileViews();
        if (start < 0 || end >= tiles.Count || start > end) yield break;

        // 选定旋转中心
        Transform pivot = (dir == LayDownDirection.Backward) ? rotBack : rotFront;

        // 把选中的牌挂到 pivot 下，保持世界坐标
        for (int i = start; i <= end; i++)
            tiles[i].transform.SetParent(pivot, true);

        Quaternion r0 = pivot.localRotation;
        Quaternion r1 = r0 * Quaternion.Euler(0, 0, (dir == LayDownDirection.Backward ? +90f : -90f));

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / rotateDuration;
            float u = ease.Evaluate(Mathf.Clamp01(t));
            pivot.localRotation = Quaternion.Slerp(r0, r1, u);
            yield return null;
        }
        pivot.localRotation = r1;

        // 还原父节点（TehaiView），保持世界坐标
        for (int i = start; i <= end; i++)
            tiles[i].transform.SetParent(tehaiView.transform, true);
    }
}
