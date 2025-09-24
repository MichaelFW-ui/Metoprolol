using System.Collections.Generic;
using UnityEngine;

public static class WorldMeasureUtil
{
    /// <summary>
    /// 量一个 Transform（含子层级）里所有 Renderer 的包围盒，沿给定世界方向的长度。
    /// 若没有 Renderer，返回 0。
    /// </summary>
    public static float MeasureLengthAlongDir(Transform root, Vector3 dirWorld)
    {
        if (root == null) return 0f;
        if (dirWorld.sqrMagnitude < 1e-8f) return 0f;
        dirWorld.Normalize();

        // 汇总所有 Renderer.bounds，做整体包围盒
        bool any = false;
        Bounds merged = new Bounds();
        var rs = root.GetComponentsInChildren<Renderer>(includeInactive: false);
        foreach (var r in rs)
        {
            if (!any)
            {
                merged = r.bounds;
                any = true;
            }
            else
            {
                merged.Encapsulate(r.bounds);
            }
        }
        if (!any) return 0f;

        // AABB 在世界轴上的半长 extents
        Vector3 e = merged.extents;
        Vector3 ad = new Vector3(Mathf.Abs(dirWorld.x), Mathf.Abs(dirWorld.y), Mathf.Abs(dirWorld.z));
        // 沿任意单位向量的长度：2 * dot(|dir|, extents)
        float length = 2f * Vector3.Dot(ad, e);
        return length;
    }

    public static float ProjectBoundsLength(Bounds bounds, Vector3 dirWorld)
    {
        if (dirWorld.sqrMagnitude < 1e-8f) return 0f;
        dirWorld.Normalize();
        Vector3 ad = new Vector3(Mathf.Abs(dirWorld.x), Mathf.Abs(dirWorld.y), Mathf.Abs(dirWorld.z));
        return 2f * Vector3.Dot(ad, bounds.extents);
    }

    /// <summary>
    /// 取整体包围盒中心（世界坐标），便于调试/对齐。
    /// </summary>
    public static bool TryGetMergedBounds(Transform root, out Bounds merged)
    {
        merged = default;
        if (root == null) return false;
        var rs = root.GetComponentsInChildren<Renderer>(includeInactive: false);
        bool any = false;
        foreach (var r in rs)
        {
            if (!any)
            {
                merged = r.bounds;
                any = true;
            }
            else merged.Encapsulate(r.bounds);
        }
        return any;
    }
}
