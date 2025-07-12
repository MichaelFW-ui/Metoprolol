#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using static TileDefs; // 使用静态类简化手牌调用

public static class TeihaiEditorTester
{
    [MenuItem("Tools/Mahjong/测试 Teihai 构造")]
    public static void TestTeihai()
    {
        Debug.Log("===== 🀄 Teihai 测试开始 =====");

        // 构建基础 Teihai
        var tiles = new List<Tile> { _1m, _2m, _3m, _5p, _0p, _7s, _5z };
        Teihai teihai = new(tiles);
        teihai += _4p;
        teihai -= _2m;

        Debug.Log("👉 Teihai: " + teihai);

        // Teihai_34 构造
        Teihai_34 t34 = new Teihai_34(teihai.GetTiles());
        Debug.Log("👉 Teihai_34: " + t34);
        Debug.Log($"    是否含红宝: man:{t34.isManAka}, pin:{t34.isPinAka}, sou:{t34.isSouAka}");

        // Teihai_136 构造
        Teihai_136 t136 = new Teihai_136(teihai.GetTiles());
        Debug.Log("👉 Teihai_136 索引: " + string.Join(", ", t136.TileIndices));

        // 反解析测试
        List<Tile> restored = t34.ToTiles();
        Debug.Log("👉 Teihai_34 反解析: " + string.Join(" ", restored));

        var t = new Teihai("3334m555p77s 7s");
        Debug.Log("🧪 字符串构建 Teihai: " + t);


        Debug.Log("===== ✅ Teihai 测试结束 =====");
    }
}

#endif
