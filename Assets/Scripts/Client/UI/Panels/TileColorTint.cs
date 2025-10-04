using UnityEngine;
using UnityEngine.UI;

#if !UNITY_SERVER
/// <summary>
/// 轻量颜色控制器：依赖 TileImage/RawImage，便于外部按需调整牌面色调。
/// </summary>
[RequireComponent(typeof(TileImage))]
[RequireComponent(typeof(RawImage))]
public sealed class TileColorTint : MonoBehaviour
{
    [SerializeField] private RawImage rawImage;
    private Color originalColor;
    [SerializeField] private Color disabledColor = new Color(0.65f, 0.65f, 0.65f, 1f);
    private bool initialized;

    private void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (initialized)
            return;

        if (!rawImage)
            rawImage = GetComponent<RawImage>();

        if (rawImage)
            originalColor = rawImage.color;

        initialized = rawImage != null;
    }

    /// <summary>
    /// 设置当前牌面的颜色（含 Alpha）。
    /// </summary>
    public void SetColor(Color color)
    {
        Initialize();
        if (rawImage)
            rawImage.color = color;
    }

    /// <summary>
    /// 恢复 Awake 时记录的颜色。
    /// </summary>
    public void ResetColor()
    {
        Initialize();
        if (rawImage)
            rawImage.color = originalColor;
    }

    /// <summary>
    /// 设置为禁用/灰显颜色。
    /// </summary>
    public void SetDisabled()
    {
        SetColor(disabledColor);
    }
}
#endif
