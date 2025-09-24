using UnityEngine;
using System.Collections;

public class DahaiAnimController : MonoBehaviour
{
    [Header("FX Root & Prefab")]
    [SerializeField] private Transform fxRoot;               // 世界空间父节点
    [SerializeField] private TileView flyingTilePrefab;    // 飞行牌预制体

    [Header("Animation Params")]
    [SerializeField] private float flyDuration = 0.30f;      // 飞行时长
    [SerializeField] private float arcHeight   = 0.10f;      // 上拱高度（0=直线）
    [SerializeField] private AnimationCurve ease =           // 缓动
        AnimationCurve.EaseInOut(0, 0, 1, 1);

    // —— 对外 1：给终点锚点 —— //
    public void Play(TileView startTile, Transform endAnchor, System.Action onComplete = null)
    {
        var (_, endRot) = (endAnchor.position, endAnchor.rotation);
        Play(startTile, endAnchor.position, endRot, onComplete);
    }

    // —— 对外 2：给终点世界位姿 —— //
    public void Play(TileView startTile, Vector3 endPos, Quaternion endRot, System.Action onComplete = null)
    {
        var startPos = startTile.transform.position;
        var startRot = startTile.transform.rotation;

        // 隐藏真牌，避免一张牌出现两个
        startTile.SetActive(false);

        StartCoroutine(CoFly(startPos, startRot, endPos, endRot, startTile.GetCode(), () =>
        {
            // 动画结束后可在外部决定：显示目标、或回收、或保持隐藏
            onComplete?.Invoke();
            // 起点真牌通常此时已被移出手牌，不再显示；如果需要复原可在回调里处理
        }));
    }

    private IEnumerator CoFly(Vector3 p0, Quaternion r0, Vector3 p2, Quaternion r2,
                              string tileCode, System.Action onDone)
    {
        // 1) 生成飞行代理
        var go = Instantiate(flyingTilePrefab, fxRoot);
        go.SetCode(tileCode);
        go.transform.SetPositionAndRotation(p0, r0);

        // 2) 计算弧线中点
        Vector3 p1 = (p0 + p2) * 0.5f + Vector3.up * arcHeight;

        // 3) 插值
        float t = 0f, dur = Mathf.Max(0.0001f, flyDuration);
        while (t < 1f)
        {
            t += Time.deltaTime / dur;
            float u = ease.Evaluate(Mathf.Clamp01(t));

            // 二次贝塞尔：p(u) = lerp(lerp(p0,p1,u), lerp(p1,p2,u), u)
            Vector3 a = Vector3.Lerp(p0, p1, u);
            Vector3 b = Vector3.Lerp(p1, p2, u);
            Vector3 p = Vector3.Lerp(a, b, u);

            Quaternion r = Quaternion.Slerp(r0, r2, u);

            go.transform.SetPositionAndRotation(p, r);
            yield return null;
        }

        Destroy(go.gameObject);
        onDone?.Invoke();
    }
}
