using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public class PrefabReplacerWindow : EditorWindow
{
    private GameObject _prefabAsset;
    private bool _preserveWorldTransform = true;
    private bool _preserveName = false;
    private bool _preserveLayerAndTag = true;
    private bool _preserveStaticFlags = true;
    private bool _reparentChildren = false;

    [MenuItem("Tools/Prefab Replacer")] 
    private static void ShowWindow()
    {
        var window = GetWindow<PrefabReplacerWindow>(utility: false, title: "Prefab Replacer");
        window.minSize = new Vector2(360, 220);
        window.Show();
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Replace selected GameObjects with a prefab", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);

        using (new EditorGUI.DisabledScope(EditorApplication.isCompiling))
        {
            _prefabAsset = (GameObject)EditorGUILayout.ObjectField("Prefab", _prefabAsset, typeof(GameObject), false);

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Options", EditorStyles.boldLabel);
            _preserveWorldTransform = EditorGUILayout.ToggleLeft("Preserve World Transform", _preserveWorldTransform);
            _preserveName = EditorGUILayout.ToggleLeft("Preserve Name", _preserveName);
            _preserveLayerAndTag = EditorGUILayout.ToggleLeft("Preserve Layer & Tag", _preserveLayerAndTag);
            _preserveStaticFlags = EditorGUILayout.ToggleLeft("Preserve Static Flags", _preserveStaticFlags);
            _reparentChildren = EditorGUILayout.ToggleLeft("Keep Children (reparent to new)", _reparentChildren);

            EditorGUILayout.Space(8);
            DrawSelectionSummary();

            EditorGUILayout.Space(8);
            using (new EditorGUI.DisabledScope(!CanReplace()))
            {
                if (GUILayout.Button("Replace Selected"))
                {
                    ReplaceSelection();
                }
            }
        }
    }

    private void DrawSelectionSummary()
    {
        var selected = Selection.gameObjects;
        var topLevel = GetTopLevelSelection(selected);
        EditorGUILayout.HelpBox(
            $"Selected: {selected.Length} | Top-level to replace: {topLevel.Count}",
            MessageType.Info);

        if (_prefabAsset != null && !IsPrefabAsset(_prefabAsset))
        {
            EditorGUILayout.HelpBox("The object is not a prefab asset.", MessageType.Warning);
        }

        if (topLevel.Count == 0)
        {
            EditorGUILayout.HelpBox("Select one or more scene objects in the Hierarchy.", MessageType.None);
        }
    }

    private bool CanReplace()
    {
        if (_prefabAsset == null) return false;
        if (!IsPrefabAsset(_prefabAsset)) return false;
        var topLevel = GetTopLevelSelection(Selection.gameObjects);
        return topLevel.Count > 0;
    }

    private static bool IsPrefabAsset(GameObject go)
    {
        var type = PrefabUtility.GetPrefabAssetType(go);
        return type != PrefabAssetType.NotAPrefab && type != PrefabAssetType.MissingAsset;
    }

    private void ReplaceSelection()
    {
        var selected = Selection.gameObjects;
        var targets = GetTopLevelSelection(selected);
        if (targets.Count == 0)
        {
            ShowNotification(new GUIContent("No valid selection."));
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Replace With Prefab");

        var newSelection = new List<GameObject>(targets.Count);

        foreach (var original in targets)
        {
            if (original == null) continue;

            var parent = original.transform.parent;
            int siblingIndex = original.transform.GetSiblingIndex();

            // Capture transforms
            Vector3 localPos = original.transform.localPosition;
            Quaternion localRot = original.transform.localRotation;
            Vector3 localScale = original.transform.localScale;

            Vector3 worldPos = original.transform.position;
            Quaternion worldRot = original.transform.rotation;
            Vector3 worldScale = original.transform.lossyScale;

            string name = original.name;
            int layer = original.layer;
            string tag = original.tag;
            var staticFlags = GameObjectUtility.GetStaticEditorFlags(original);

            // Instantiate prefab maintaining prefab link
            GameObject instantiated;
            if (parent != null)
            {
                instantiated = (GameObject)PrefabUtility.InstantiatePrefab(_prefabAsset, parent);
            }
            else
            {
                instantiated = (GameObject)PrefabUtility.InstantiatePrefab(_prefabAsset);
            }

            if (instantiated == null)
            {
                Debug.LogError("Failed to instantiate prefab: " + _prefabAsset);
                continue;
            }

            Undo.RegisterCreatedObjectUndo(instantiated, "Instantiate Prefab");

            // Set transform to match original
            if (_preserveWorldTransform)
            {
                // Parent first, then set world transform
                instantiated.transform.SetSiblingIndex(siblingIndex);
                instantiated.transform.SetPositionAndRotation(worldPos, worldRot);
                instantiated.transform.localScale = ComputeLocalScaleForWorld(worldScale, parent);
            }
            else
            {
                // Parent and set local transform snapshot
                instantiated.transform.SetSiblingIndex(siblingIndex);
                instantiated.transform.localPosition = localPos;
                instantiated.transform.localRotation = localRot;
                instantiated.transform.localScale = localScale;
            }

            // Optional metadata preservation
            if (_preserveName) instantiated.name = name;
            if (_preserveLayerAndTag)
            {
                instantiated.layer = layer;
                TrySetTag(instantiated, tag);
            }
            if (_preserveStaticFlags)
            {
                GameObjectUtility.SetStaticEditorFlags(instantiated, staticFlags);
            }

            // Optionally keep children from original
            if (_reparentChildren)
            {
                var children = new List<Transform>();
                for (int i = 0; i < original.transform.childCount; i++)
                {
                    children.Add(original.transform.GetChild(i));
                }

                foreach (var child in children)
                {
                    Undo.SetTransformParent(child, instantiated.transform, "Reparent Child");
                    // Keep world transform when reparenting to minimize layout shift
                    child.SetParent(instantiated.transform, true);
                }
            }

            // Destroy original
            Undo.DestroyObjectImmediate(original);

            newSelection.Add(instantiated);
        }

        Undo.CollapseUndoOperations(undoGroup);
        if (newSelection.Count > 0)
        {
            Selection.objects = newSelection.ToArray();
        }

        ShowNotification(new GUIContent($"Replaced {newSelection.Count} object(s)."));
    }

    private static Vector3 ComputeLocalScaleForWorld(Vector3 desiredWorldScale, Transform parent)
    {
        if (parent == null)
            return desiredWorldScale;

        var p = parent.lossyScale;
        return new Vector3(
            p.x != 0 ? desiredWorldScale.x / p.x : desiredWorldScale.x,
            p.y != 0 ? desiredWorldScale.y / p.y : desiredWorldScale.y,
            p.z != 0 ? desiredWorldScale.z / p.z : desiredWorldScale.z
        );
    }

    private static void TrySetTag(GameObject go, string tag)
    {
        try
        {
            go.tag = tag;
        }
        catch
        {
            // Tag might not exist in the project; ignore
        }
    }

    private static List<GameObject> GetTopLevelSelection(GameObject[] selection)
    {
        if (selection == null || selection.Length == 0) return new List<GameObject>();

        // Only scene objects
        var sceneObjects = selection
            .Where(go => go != null && go.scene.IsValid())
            .ToArray();

        var selectedSet = new HashSet<Transform>(sceneObjects.Select(s => s.transform));
        var topLevel = new List<GameObject>();

        foreach (var go in sceneObjects)
        {
            var t = go.transform.parent;
            bool parentSelected = false;
            while (t != null)
            {
                if (selectedSet.Contains(t))
                {
                    parentSelected = true;
                    break;
                }
                t = t.parent;
            }
            if (!parentSelected)
                topLevel.Add(go);
        }

        // Keep a stable order by hierarchy index to reduce sibling shuffling
        topLevel.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
        return topLevel;
    }
}

