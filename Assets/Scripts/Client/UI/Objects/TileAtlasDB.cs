using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

[System.Serializable]
public class TileRect { public float u, v, su, sv; } // 归一化

[CreateAssetMenu(fileName = "TileAtlasDB", menuName = "Mahjong/TileAtlasDB")]
public class TileAtlasDB : ScriptableObject
{
    public Texture2D atlasTexture;
    public TextAsset jsonMeta;

    Dictionary<string, TileRect> map;

    public void Init()
    {
        if (map != null) return;
        map = JsonConvert.DeserializeObject<Dictionary<string, TileRect>>(jsonMeta.text);
    }
    public bool TryGet(string code, out TileRect rect)
    {
        Init();
        return map.TryGetValue(code, out rect);
    }
    
    public bool TryGetUVRect(string code, out Rect uvRect)
{
    if (TryGet(code, out TileRect r))
    {
        // 关键：翻转 v —— Unity 的 (0,0) 在左下
        float u = r.u;
        float v = 1f - (r.v + r.sv);
        uvRect = new Rect(u, v, r.su, r.sv);
        return true;
    }
    uvRect = default;
    return false;
}
}
