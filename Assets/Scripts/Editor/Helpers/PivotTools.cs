// Assets/Editor/PivotTools.cs
using System.Linq;
using UnityEngine;
using UnityEditor;

public static class PivotTools
{
    [MenuItem("Tools/Pivot/Wrap With Pivot At Geometry Center  (Batch)")]
    // [MenuItem("Tools/Pivot/Wrap With Pivot At Geometry Center  (Batch) %#p")]
    public static void WrapWithPivotAtCenter()
    {
        var selection = Selection.gameObjects;
        if (selection == null || selection.Length == 0)
        {
            Debug.LogWarning("No GameObject selected.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();

        foreach (var go in selection)
        {
            if (!go.scene.IsValid()) continue; // 忽略Project里的Prefab资产本体

            // 1) 计算几何包围盒（优先 Renderer；没有则尝试 Collider；再不行给提示）
            if (!CalculateWorldBounds(go, out Bounds bounds))
            {
                Debug.LogWarning($"[{go.name}] No Renderer/Collider found, skip.");
                continue;
            }

            // 2) 创建新的父物体作为Pivot，放在bounds.center
            var pivotGO = new GameObject(go.name + "_Pivot");
            Undo.RegisterCreatedObjectUndo(pivotGO, "Create Pivot");
            pivotGO.transform.SetPositionAndRotation(bounds.center, go.transform.rotation);
            pivotGO.transform.localScale = Vector3.one;

            // 3) 将pivot放到原父节点/原层级索引
            var oldParent = go.transform.parent;
            int sibling = go.transform.GetSiblingIndex();
            Undo.SetTransformParent(pivotGO.transform, oldParent, "WrapWithPivot");
            pivotGO.transform.SetSiblingIndex(sibling);

            // 4) 把原对象设为pivot的子物体，并保持外观不变
            Undo.SetTransformParent(go.transform, pivotGO.transform, "WrapWithPivot");

            // 5) 可选：把pivot标到与子物体同层（Tag/Layer）
            pivotGO.tag = go.tag;
            pivotGO.layer = go.layer;

            // 6) 选中新pivot以便继续操作
            Selection.activeGameObject = pivotGO;
        }

        Undo.CollapseUndoOperations(group);
    }

    /// <summary>
    /// 计算选中物体（含子层级）的世界空间包围盒。
    /// 优先使用 Renderer；若无 Renderer 则尝试 Collider。
    /// </summary>
    private static bool CalculateWorldBounds(GameObject root, out Bounds bounds)
    {
        bounds = new Bounds();
        // 先找 Renderer
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            bounds = new Bounds(renderers[0].bounds.center, renderers[0].bounds.size);
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            return true;
        }

        // 再尝试 Collider
        var colliders = root.GetComponentsInChildren<Collider>(true);
        if (colliders.Length > 0)
        {
            bounds = new Bounds(colliders[0].bounds.center, colliders[0].bounds.size);
            foreach (var c in colliders) bounds.Encapsulate(c.bounds);
            return true;
        }

        return false;
    }
}
