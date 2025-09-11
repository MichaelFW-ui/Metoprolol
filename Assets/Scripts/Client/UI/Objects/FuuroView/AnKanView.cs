using UnityEngine;
using System.Collections.Generic;
public class AnKanView :MeldView3D
{
    public override void InitFromString(string fuuro)
    {
        // 解析输入字符串，每2个字符解析一个牌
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
            throw new System.Exception("AnKanView 需要4个 TileView");
        }
        
        // 设置每个 TileView 的显示
        if (tileCodes.Count == 1)
        {
            // 只有一个 tile 的情况，比如 "1m"，四个 MeldTiles 全设置成相同的 tile
            string tileCode = tileCodes[0];
            for (int i = 0; i < 4; i++)
            {
                // 如果是 AkaTileIdx 位置的牌且是5m/5s/5p，设置成红宝牌
                if (i == AkaTileIdx && (tileCode == "5m" || tileCode == "5s" || tileCode == "5p"))
                {
                    MeldTiles[i].SetCode($"0{tileCode[1]}");
                }
                else
                {
                    MeldTiles[i].SetCode(tileCode);
                }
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

    
    [SerializeField] private int AkaTileIdx = 1;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
