#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using static TileDefs; // 使用静态类简化手牌调用

public static class TehaiEditorTester
{
    [MenuItem("Tools/Mahjong/测试 Tehai 构造")]
    public static void TestTehai()
    {
        Debug.Log("===== 🀄 Tehai 测试开始 =====");

        // 构建基础 Tehai
        var tiles = new List<Tile> { _1m, _2m, _3m, _5p, _0p, _7s, _5z };
        Tehai tehai = new(tiles);
        tehai += _4p;
        tehai -= _2m;

        Debug.Log("👉 Tehai: " + tehai);

        // Tehai_34 构造
        Tehai_34 t34 = new Tehai_34(tehai.GetTiles());
        Debug.Log("👉 Tehai_34: " + t34);
        Debug.Log($"    是否含红宝: man:{t34.ManAkaCount}, pin:{t34.PinAkaCount}, sou:{t34.SouAkaCount}");

        // Tehai_136 构造
        Tehai_136 t136 = new Tehai_136(tehai.GetTiles());
        Debug.Log("👉 Tehai_136 索引: " + string.Join(", ", t136.TileIndices));

        // 反解析测试
        List<Tile> restored = t34.ToTiles();
        Debug.Log("👉 Tehai_34 反解析: " + string.Join(" ", restored));

        var t = new Tehai("3334m555p77s 7s");
        Debug.Log("🧪 字符串构建 Tehai: " + t);


        Debug.Log("===== ✅ Tehai 测试结束 =====");
    }
}

#endif
