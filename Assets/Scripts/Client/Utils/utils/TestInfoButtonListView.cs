using System.Collections.Generic;
using System.Linq;
using UnityEngine;

#if !UNITY_SERVER
/// <summary>
/// 测试脚本：为 InfoButtonListView 注入示例数据并监听点击事件。
/// </summary>
public sealed class TestInfoButtonListView : MonoBehaviour
{
    [Header("目标组件")]
    [SerializeField] private InfoButtonListView target;

    [Header("示例牌组（空格分隔，例如：\"1m 1m 1m\"）")]
    [SerializeField] private List<string> sampleGroups = new()
    {
        "1m 1m 1m 9m",
        "2p 3p 4p",
        "5s 0s",
    };

    private void Start()
    {
        if (target == null)
        {
            Debug.LogWarning("TestInfoButtonListView: target 未赋值");
            enabled = false;
            return;
        }

        target.OnInfoButtonClicked.AddListener(HandleButtonClicked);
        target.SetButtonGroups(BuildTileGroups());
    }

    private void OnDisable()
    {
        if (target != null)
            target.OnInfoButtonClicked.RemoveListener(HandleButtonClicked);
    }

    private List<List<Tile>> BuildTileGroups()
    {
        var result = new List<List<Tile>>();

        foreach (var encoded in sampleGroups)
        {
            if (string.IsNullOrWhiteSpace(encoded))
            {
                result.Add(new List<Tile>());
                continue;
            }

            var codes = encoded.Split(' ', '\t').Where(s => !string.IsNullOrWhiteSpace(s));
            var tiles = new List<Tile>();
            foreach (var code in codes)
            {
                try
                {
                    tiles.Add(new Tile(code.Trim()));
                }
                catch
                {
                    Debug.LogWarning($"TestInfoButtonListView: 无法解析牌码 {code}");
                }
            }
            result.Add(tiles);
        }

        return result;
    }

    private void HandleButtonClicked(int index, Tile[] tiles)
    {
        var codes = tiles != null
            ? string.Join(", ", tiles.Select(t => t?.ToString() ?? "??"))
            : "(空)";
        Debug.Log($"[InfoButtonTest] 点击第 {index} 个按钮 -> {codes}");
    }
}
#endif
