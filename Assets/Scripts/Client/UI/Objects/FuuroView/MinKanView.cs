using UnityEngine;
using System.Collections.Generic;
public class MinKanView : MeldView3D
{
    public override void InitFromString(string fuuro)
    {
        var tileCodes = new List<string>();
        for (int i = 0; i < fuuro.Length; i += 2)
        {
            if (i + 2 <= fuuro.Length)
            {
                tileCodes.Add(fuuro.Substring(i, 2));
            }
        }

        // 确保 MeldTiles 有 4 个元素
        if (MeldTiles.Count != 4)
        {
            throw new System.Exception("MinKanView 需要4个 TileView");
        }

        // 设置每个 TileView 的显示
        if (tileCodes.Count == 1)
        {
            // 只有一个 tile 的情况，比如 "1m"，四个 MeldTiles 全设置成相同的 tile
            string tileCode = tileCodes[0];
            if (tileCode[0] == 5)
            {
                Debug.LogError("应当明确哪一个是红五");
            }
            for (int i = 0; i < 4; i++)
            {
                MeldTiles[i].SetCode(tileCode);
            }
        }
        else if (tileCodes.Count == 4)
        {
            // 四个 tile 的情况，比如 "1m1m1m1m"，分别设置
            for (int i = 0; i < 4; i++)
            {
                MeldTiles[i].SetCode(tileCodes[i]);
            }
        }
        else
        {
            throw new System.ArgumentException($"不支持的暗杠格式: {fuuro}");
        }
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
