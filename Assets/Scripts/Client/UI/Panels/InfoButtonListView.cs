using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

#if !UNITY_SERVER
/// <summary>
/// InfoButtonListView 负责按组创建按钮，每个按钮展示至多四张信息牌。
/// </summary>
public sealed class InfoButtonListView : MonoBehaviour
{
    [Header("按钮预制体（需包含 InfoTileListView + Button）")]
    [SerializeField] private InfoTileListView tileListPrefab;

    [Header("实例化父节点（为空则使用当前 Transform)")]
    [SerializeField] private Transform contentRoot;

    [Serializable]
    public sealed class InfoButtonClickEvent : UnityEvent<int, Tile[]> { }

    [Header("按钮点击事件")]
    [SerializeField] private InfoButtonClickEvent infoButtonClicked = new InfoButtonClickEvent();

    private readonly List<Entry> activeEntries = new();

    private Transform SpawnParent => contentRoot != null ? contentRoot : transform;

    /// <summary>对外暴露的 UnityEvent（脚本可通过代码订阅）。</summary>
    public InfoButtonClickEvent OnInfoButtonClicked => infoButtonClicked;

    /// <summary>
    /// 依据牌组配置按钮，旧实例将被销毁。
    /// </summary>
    public void SetButtonGroups(List<List<Tile>> tileGroups)
    {
        ClearInternal();
        if (!tileListPrefab || tileGroups == null || tileGroups.Count == 0)
            return;

        for (int i = 0; i < tileGroups.Count; i++)
        {
            var snapshot = tileGroups[i] != null
                ? new List<Tile>(tileGroups[i])
                : new List<Tile>();

            var instance = Instantiate(tileListPrefab, SpawnParent);
            instance.SetTiles(snapshot);

            var button = instance.GetComponent<Button>();
            if (!button)
            {
                Debug.LogWarning("InfoButtonListView: 预制体缺少 Button 组件。");
                Destroy(instance.gameObject);
                continue;
            }

            // 捕获索引和牌面快照
            int index = i;
            var payload = snapshot.ToArray();
            UnityAction handler = () => HandleButtonClicked(index, payload);

            button.onClick.AddListener(handler);

            activeEntries.Add(new Entry
            {
                View = instance,
                Button = button,
                ClickHandler = handler
            });
        }
    }

    /// <summary>
    /// 手动清空所有按钮。
    /// </summary>
    public void Clear()
    {
        ClearInternal();
    }

    private void HandleButtonClicked(int index, Tile[] tiles)
    {
        if (infoButtonClicked != null)
            infoButtonClicked.Invoke(index, tiles);
    }

    private void ClearInternal()
    {
        for (int i = 0; i < activeEntries.Count; i++)
        {
            var entry = activeEntries[i];
            if (entry.Button != null && entry.ClickHandler != null)
                entry.Button.onClick.RemoveListener(entry.ClickHandler);
            if (entry.View != null)
                Destroy(entry.View.gameObject);
        }
        activeEntries.Clear();
    }

    private sealed class Entry
    {
        public InfoTileListView View;
        public Button Button;
        public UnityAction ClickHandler;
    }
}
#endif
