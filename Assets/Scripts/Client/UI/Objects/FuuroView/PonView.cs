using UnityEngine;
using System.Collections.Generic;
public class PonView : MeldView3D
{
    /// <summary>
    /// 当前碰的牌型（如 "1m", "5p" 等）
    /// </summary>
    public string TileType { get; private set; }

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
            throw new System.Exception("PonView 需要4个 TileView");
        }

        // 设置每个 TileView 的显示
        if (tileCodes.Count == 1)
        {
            var tileCode = tileCodes[0];
            TileType = tileCode; // 存储牌型
            for (int i = 0; i < 4; i++)
            {
                MeldTiles[i].SetCode(tileCode);
            }
        }
        else if (tileCodes.Count == 3)
        {
            // 使用第一个牌作为类型
            TileType = tileCodes[0];
            for (int i = 0; i < 3; i++)
            {
                MeldTiles[i].SetCode(tileCodes[i]);
            }
            MeldTiles[3].SetActive(false);
        }
    }

    public void AddKan(string tile)
    {
        MeldTiles[3].SetCode(tile);
        MeldTiles[3].SetActive(true);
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
