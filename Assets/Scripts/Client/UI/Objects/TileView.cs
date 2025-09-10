using UnityEngine;

public class TileView : MonoBehaviour
{
    public TileAtlasDB atlasDB;
    public TileFace frontFace;

    void Awake()
    {
        if (atlasDB && atlasDB.atlasTexture && frontFace)
            frontFace.SetAtlas(atlasDB.atlasTexture); // 可选
        // 可选是因为默认就是这个材质了。
    }

    /// code: "0m".."9m","0p".."9p","0s".."9s","1z".."7z"
    public void SetCode(string code)
    {
        if (atlasDB && atlasDB.TryGet(code, out var rect))
            frontFace.SetRect(rect);
        else
            Debug.LogWarning($"Unknown tile code: {code}");
    }

    public void SetActive(bool ac)
    {
        gameObject.SetActive(ac);
    }
}
