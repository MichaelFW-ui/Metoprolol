using UnityEngine;

public class TileMesh : MonoBehaviour
{
    public TileAtlasDB atlasDB;
    public TileFace frontFace;

    void Awake()
    {
        if (atlasDB && atlasDB.atlasTexture && frontFace)
            frontFace.SetAtlas(atlasDB.atlasTexture); // 可选
    }

    /// code: "0m".."9m","0p".."9p","0s".."9s","1z".."7z"
    public void SetCode(string code)
    {
        if (atlasDB && atlasDB.TryGet(code, out var rect))
            frontFace.SetRect(rect);
        else
            Debug.LogWarning($"Unknown tile code: {code}");
    }
}
