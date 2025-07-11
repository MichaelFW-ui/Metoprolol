using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

public class TileTestEditor : EditorWindow
{
    [MenuItem("Tools/麻将Tile测试")]
    public static void ShowWindow()
    {
        GetWindow<TileTestEditor>("Tile 测试器");
    }

    private void OnGUI()
    {
        GUILayout.Label("点击按钮执行测试", EditorStyles.boldLabel);

        if (GUILayout.Button("测试 Tile 排序与编码转换"))
        {
            RunTileTests();
        }
    }

    private void RunTileTests()
    {
        Debug.Log("=== Tile 排序测试 ===");
        List<Tile> hand = new()
        {
            new Tile("1m"), new Tile("0m"), new Tile("2m"),
            new Tile("5m"), new Tile("4m"), new Tile("9s"),
            new Tile("1z"), new Tile("5p"), new Tile("0p")
        };

        hand.Sort();
        foreach (var tile in hand)
        {
            Debug.Log(tile.ToString());
        }

        Debug.Log("=== 136 编码测试 ===");
        var indices136 = TileConverter.To136Indices(hand);
        Debug.Log("136编码: " + string.Join(",", indices136));

        var restored = TileConverter.From136Indices(indices136);
        Debug.Log("还原后: " + string.Join(", ", restored));

        Debug.Log("=== 34 编码测试 ===");
        bool hasAkaM, hasAkaP, hasAkaS;
        var counts34 = TileConverter.To34Counts(hand, out hasAkaM, out hasAkaP, out hasAkaS);
        Debug.Log("34计数: " + string.Join(",", counts34));
        Debug.Log($"hasAka: m={hasAkaM}, p={hasAkaP}, s={hasAkaS}");

        var restored34 = TileConverter.From34Counts(counts34, hasAkaM, hasAkaP, hasAkaS);
        Debug.Log("还原自34: " + string.Join(", ", restored34));
    }
}
