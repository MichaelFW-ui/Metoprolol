using UnityEngine;

public class TileView : MonoBehaviour
{
    [Header("纹理与正面贴图")]
    public TileAtlasDB atlasDB;
    public TileFace frontFace; // 只负责材质与贴图设置

    [SerializeField] private GameObject tileblock;

    [Header("可选：指定翻转枢轴（不指定则自动取 tile 的 MeshRenderer.bounds.center）")]
    [SerializeField] private Transform pivot;

    [Tooltip("当前是否处于翻面状态")]
    [SerializeField] private bool flipped = false;

    private MeshRenderer tileMeshRenderer; // 获取 tile 上的 MeshRenderer
    private string currentCode; // 当前牌面代码

    void Awake()
    {
        tileMeshRenderer = tileblock.GetComponentInChildren<MeshRenderer>();
        if (tileMeshRenderer != null)
        {
            // Debug.Log("[TileView] Found MeshRenderer in tile: " + tileMeshRenderer.gameObject.name);
        }
        else
        {
            Debug.LogError("[TileView] No MeshRenderer found in tile!");
        }


        
    }
    void Start()
    {
        // if (atlasDB && atlasDB.atlasTexture && frontFace)
        //     frontFace.SetAtlas(atlasDB.atlasTexture); // 可选：默认材质已设置则可不需要
    }

    /// <summary>
    /// code: "0m".."9m","0p".."9p","0s".."9s","1z".."7z"
    /// </summary>
    public void SetCode(string code)
    {
        if (atlasDB && atlasDB.TryGet(code, out var rect))
        {
            frontFace.SetRect(rect);
            currentCode = code; // 保存当前牌面代码
        }
        else
            Debug.LogWarning($"Unknown tile code: {code}");
    }

    /// <summary>
    /// 获取当前牌面代码
    /// </summary>
    /// <returns>当前牌面代码，如"1m"、"0p"、"5z"等</returns>
    public string GetCode()
    {
        return currentCode;
    }

    /// <summary>
    /// 切换翻面状态（围绕 tile 的几何中心旋转180°，不改变位置）
    /// </summary>
    public void SetFlip()
    {
        SetFlip(!flipped);
    }

    /// <summary>
    /// 显式设置翻面开/关（幂等），围绕 tile 的几何中心旋转180°
    /// </summary>
    /// <param name="on">true=翻面；false=恢复</param>
    private void SetFlip(bool on)
    {
        if (flipped == on) return; // 已是目标状态

        // 获取旋转中心
        Vector3 pivotWorld = GetTileWorldCenter();

        // 旋转轴：物体当前“Z轴”方向（世界坐标）
        Vector3 worldAxis = transform.forward;

        // 旋转前的原始位置
        Vector3 originalPosition = transform.position;

        // 围绕 pivotWorld 沿 worldAxis 旋转180°
        Quaternion delta = Quaternion.AngleAxis(180f, worldAxis);
        
        // 旋转：围绕 pivotWorld 进行旋转
        transform.RotateAround(pivotWorld, worldAxis, 180f);

        // 输出调试日志
        Debug.Log($"[TileView] Flipping tile. Pivot: {pivotWorld}, Rotation Axis: {worldAxis}, Original Position: {originalPosition}");

        flipped = on;
    }

    /// <summary>
    /// 获取 tile 子物体的几何中心（MeshRenderer.bounds.center）
    /// 1) 若指定 pivot，则用 pivot.position；
    /// 2) 否则默认用 tile MeshRenderer.bounds.center 作为几何中心；
    /// </summary>
    private Vector3 GetTileWorldCenter()
    {
        if (pivot != null) return pivot.position;

        // 获取 tile 子物体的 MeshRenderer，作为几何中心
        if (tileMeshRenderer != null)
        {
            Vector3 center = tileMeshRenderer.bounds.center;
            Debug.Log($"[TileView] Tile MeshRenderer center: {center}");
            return center; // 世界坐标中心
        }

        Debug.LogError("[TileView] Tile MeshRenderer is missing!");
        return transform.position; // 默认情况下用 TileView 物体的 transform.position
    }

    public void SetActive(bool ac)
    {
        // Debug.Log($"Set {ac}");
        gameObject.SetActive(ac);
    }

#if UNITY_EDITOR
    // —— Editor 快速测试（右键组件名字或三点菜单）——
    [ContextMenu("TEST/Flip 切换")]
    private void __TestFlipToggle() => SetFlip();

    [ContextMenu("TEST/Flip 设为 已翻")]
    private void __TestFlipOn() => SetFlip(true);

    [ContextMenu("TEST/Flip 设为 未翻")]
    private void __TestFlipOff() => SetFlip(false);
#endif
}
