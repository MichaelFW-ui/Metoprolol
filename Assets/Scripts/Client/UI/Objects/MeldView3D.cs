using UnityEngine;
using System.Collections.Generic;
public  abstract class MeldView3D : MonoBehaviour
{
    [Tooltip("是否把整体包围盒在 Scene 里画出来（调试用）")]
    public bool drawBoundsGizmo = false;
    [SerializeField] public List<TileView> MeldTiles = new List<TileView>();

    /// <summary>
    /// 量本副露沿给定世界方向的宽度（自动汇总所有子 Renderer）。
    /// </summary>
    public float GetWidthAlongDir(Vector3 dirWorld)
        => WorldMeasureUtil.MeasureLengthAlongDir(transform, dirWorld);

    /// <summary>
    /// 取副露整体包围盒中心（世界）。
    /// </summary>
    public bool TryGetWorldBounds(out Bounds b) => WorldMeasureUtil.TryGetMergedBounds(transform, out b);

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (!drawBoundsGizmo) return;
        if (TryGetWorldBounds(out var b))
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(b.center, b.size);
        }
    }
#endif

    abstract public void InitFromString(string fuuro);
}
