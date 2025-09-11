using System.Collections.Generic;
using UnityEngine;
using System.Linq;
public enum FuuroType
{
    PonLeft, PonMiddle, PonRight,
    MinKanLeft, MinKanMiddle, MinKanRight,
    Ankan
}
public enum StripAlign3D { Start, Center, End }
public enum EdgeAnchor { Center, LeftEdge, RightEdge }

public enum AxisSource { LocalAxisOfSelf, LocalAxisOfTransform, WorldVector }
public enum LocalAxis { X, Y, Z }

[ExecuteAlways]
public sealed class MeldStripLayout3D : MonoBehaviour, IMeldStripLayout3D
{[Header("Fuuro Prefabs")]
    public GameObject fuuroPonLeftPrefab;
    public GameObject fuuroPonMiddlePrefab;
    public GameObject fuuroPonRightPrefab;
    public GameObject fuuroMinKanLeftPrefab;
    public GameObject fuuroMinKanMiddlePrefab;
    public GameObject fuuroMinKanRightPrefab;
    public GameObject fuuroAnkanPrefab;
    [Header("Axis Source")]
    public AxisSource axisSource = AxisSource.LocalAxisOfSelf;

    [Tooltip("当来源是本对象/参考对象的本地轴时，选哪个轴")]
    public LocalAxis localAxis = LocalAxis.X;

    [Tooltip("当来源是 LocalAxisOfTransform 时，从该 Transform 取本地轴")]
    public Transform axisFromTransform;

    [Tooltip("当来源是 WorldVector 时，使用此世界向量（会自动归一化）")]
    public Vector3 worldAxis = new Vector3(1, 0, 0);

    [Tooltip("反向（把轴取反）")]
    public bool reverse = false;

    [Header("Align & Spacing")]
    public StripAlign3D align = StripAlign3D.Start;    // 整行对齐
    public EdgeAnchor anchor = EdgeAnchor.Center;      // 单个副露对齐点
    public float meldSpacing = 0.02f;                  // 副露间距（世界单位）
    public float yOffset = 0f;                         // 沿父物体“本地上方向”的抬高

    [Header("Rebuild")]
    public bool autoRebuild = true;

     [Header("Runtime Control")]
    [Tooltip("进入 Play 时是否清空当前子物体（仅保留代码创建的副露）")]
    public bool clearChildrenOnPlay = true;


    readonly List<MeldView3D> _melds = new();

    void OnEnable() { if (autoRebuild) Rebuild(); }
#if UNITY_EDITOR
    void OnValidate() { if (autoRebuild) Rebuild(); }
#endif

void Start()
    {
        if (Application.isPlaying && clearChildrenOnPlay)
        {
            // 清空场景里手动摆的预览
            for (int i = transform.childCount - 1; i >= 0; --i)
            {
                var child = transform.GetChild(i);
                if (child) Destroy(child.gameObject);
            }
            Rebuild(); // 现在是空
        }
    }

    // ====== 对外 API：添加 / 插入 / 替换 / 移除 ======
    public MeldView3D AddFuuro(FuuroType type, string fuuro)
        => InsertFuuro(_melds.Count, type, fuuro);

    public MeldView3D InsertFuuro(int index, FuuroType type, string fuuro)
    {
        var prefab = ResolvePrefab(type);
        if (!prefab) { Debug.LogError($"[MeldStrip] 未设置 {type} 的 Prefab"); return null; }

        // 生成并挂到本节点
        var go = Instantiate(prefab, transform);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        // 取根脚本并初始化
        var mv = go.GetComponent<MeldView3D>();
        if (!mv)
        {
            Debug.LogError($"[MeldStrip] Prefab {prefab.name} 根上缺少 MeldView3D 派生类脚本");
            Destroy(go);
            return null;
        }
        mv.InitFromString(fuuro);

        // 维护本地顺序（把新对象移动到目标索引）
        index = Mathf.Clamp(index, 0, transform.childCount - 1);
        go.transform.SetSiblingIndex(index);

        Rebuild(); // 重新量宽并排布
        return mv;
    }

    public void ReplaceFuuro(int index, FuuroType type, string fuuro)
    {
        if (index < 0 || index >= transform.childCount) return;
        // 先在目标位置插入新的
        var mv = InsertFuuro(index, type, fuuro);
        if (!mv) return;
        // 再删掉原来的（注意：原来的被推到 index+1 了）
        var old = transform.GetChild(index + 1);
        if (old) Destroy(old.gameObject);
        Rebuild();
    }

    public void RemoveAt(int index)
    {
        if (index < 0 || index >= transform.childCount) return;
        Destroy(transform.GetChild(index).gameObject);
        Rebuild();
    }

    public void ClearAll()
    {
        for (int i = transform.childCount - 1; i >= 0; --i)
            Destroy(transform.GetChild(i).gameObject);
        Rebuild();
    }

    /// <summary>
    /// 在所有面子中找到类型是PonView的meld，并且它的类型是tile，调用它的addKan函数
    /// </summary>
    /// <param name="tile">要添加的牌</param>
    /// <returns>是否成功添加杠</returns>
    public bool AddKan(string tile)
    {
        foreach (Transform child in transform)
        {
            var ponView = child.GetComponent<PonView>();
            if (ponView != null)
            {
                // 检查这个ponView的牌型是否匹配要添加的牌
                if (MeldTilesMatchTile(ponView, tile))
                {
                    ponView.AddKan(tile);
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>
    /// 检查PonView的牌型是否匹配指定的牌
    /// </summary>
    private bool MeldTilesMatchTile(PonView ponView, string tile)
    {
        // 检查PonView的牌型是否匹配传入的tile
        if (string.IsNullOrEmpty(ponView.TileType)) return false;
        
        // 检查是否可以加杠：第4个牌位置应该是隐藏的
        if (ponView.MeldTiles.Count >= 4 && ponView.MeldTiles[3] != null && 
            !ponView.MeldTiles[3].gameObject.activeInHierarchy)
        {
            return ponView.TileType == tile;
        }
        
        return false;
    }

    // ====== 工厂：类型 -> Prefab ======
    GameObject ResolvePrefab(FuuroType type)
    {
        return type switch
        {
            FuuroType.PonLeft       => fuuroPonLeftPrefab,
            FuuroType.PonMiddle     => fuuroPonMiddlePrefab,
            FuuroType.PonRight      => fuuroPonRightPrefab,
            FuuroType.MinKanLeft    => fuuroMinKanLeftPrefab,
            FuuroType.MinKanMiddle  => fuuroMinKanMiddlePrefab,
            FuuroType.MinKanRight   => fuuroMinKanRightPrefab,
            FuuroType.Ankan         => fuuroAnkanPrefab,
            _ => null
        };
    }

    Vector3 GetAxisWorld()
    {
        Vector3 dir;
        switch (axisSource)
        {
            case AxisSource.LocalAxisOfSelf:
                dir = localAxis switch
                {
                    LocalAxis.X => transform.right,
                    LocalAxis.Y => transform.up,
                    _           => transform.forward
                };
                break;

            case AxisSource.LocalAxisOfTransform:
                if (axisFromTransform)
                {
                    dir = localAxis switch
                    {
                        LocalAxis.X => axisFromTransform.right,
                        LocalAxis.Y => axisFromTransform.up,
                        _           => axisFromTransform.forward
                    };
                }
                else dir = Vector3.right; // 兜底
                break;

            case AxisSource.WorldVector:
            default:
                dir = worldAxis;
                break;
        }
        if (reverse) dir = -dir;
        return dir.sqrMagnitude < 1e-8f ? Vector3.right : dir.normalized;
    }

    public void Rebuild()
    {
        // 收集
        _melds.Clear();
        foreach (Transform c in transform)
        {
            if (!c.gameObject.activeInHierarchy) continue;
            var mv = c.GetComponent<MeldView3D>();
            if (mv) _melds.Add(mv);
        }
        if (_melds.Count == 0) return;

        // 方向
        Vector3 axis = GetAxisWorld();      // ← 任意来源，随旋转变化
        Vector3 up = transform.up;          // yOffset 用父物体的“上”

        // 量宽
        int n = _melds.Count;
        var widths = new float[n];
        float totalWidth = 0f;
        for (int i = 0; i < n; i++)
        {
            widths[i] = Mathf.Max(0f, WorldMeasureUtil.MeasureLengthAlongDir(_melds[i].transform, axis));
            totalWidth += widths[i];
        }
        if (n > 1) totalWidth += (n - 1) * meldSpacing;

        // 整行起点
        float start = align switch
        {
            StripAlign3D.Start  => 0f,
            StripAlign3D.Center => -0.5f * totalWidth,
            StripAlign3D.End    => -totalWidth,
            _ => 0f
        };

        // 单个副露锚点
        System.Func<float, float> anchorOffset = w => anchor switch
        {
            EdgeAnchor.Center   => 0.5f * w,
            EdgeAnchor.LeftEdge => 0f,
            EdgeAnchor.RightEdge=> 1.0f * w,
            _ => 0.5f * w
        };

        // 逐个摆放（紧凑横排）
        float cursor = start;
        Vector3 basePos = transform.position;
        for (int i = 0; i < n; i++)
        {
            float w = widths[i];
            float along = cursor + anchorOffset(w);
            Vector3 target = basePos + along * axis + yOffset * up;
            _melds[i].transform.position = target;
            cursor += w + meldSpacing;
        }
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        // 可视化布局轴
        Vector3 a = GetAxisWorld();
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(transform.position, transform.position + a * 1.0f);
        Gizmos.DrawSphere(transform.position + a * 1.0f, 0.02f);
    }
#endif
}
