using TMPro;
using UnityEngine;

#if !UNITY_SERVER
/// <summary>
/// 展示单个听牌信息，包含牌面与剩余枚数。
/// </summary>
public sealed class TenpaiUnitView : MonoBehaviour
{
    [Header("牌面展示")]
    [SerializeField] private TileImage tileImage;

    [Header("剩余枚数文本")]
    [SerializeField] private TMP_Text countLabel;

    [Header("颜色控制（可选）")]
    [SerializeField] private TileColorTint colorTint;

    private void Awake()
    {
        if (!colorTint && tileImage)
            colorTint = tileImage.GetComponent<TileColorTint>();
        if (!colorTint)
            colorTint = GetComponentInChildren<TileColorTint>();
    }

    /// <summary>
    /// 设置听牌信息。
    /// </summary>
    public void SetData(Tile tile, int remainCount, bool isFuriten, bool hasYaku, bool disdplayCount = true)
    {
        if (tileImage != null)
        {
            if (tile != null)
            {
                tileImage.gameObject.SetActive(true);
                tileImage.SetCode(tile.ToString());
                if (colorTint != null)
                {
                    if (isFuriten || !hasYaku)
                        colorTint.SetDisabled();
                    else
                        colorTint.ResetColor();
                }
            }
            else
            {
                tileImage.gameObject.SetActive(false);
                if (colorTint != null)
                    colorTint.ResetColor();
            }
        }

        if (countLabel != null)
        {
            if (disdplayCount)
            {
                if (hasYaku) countLabel.text = remainCount.ToString();
                else
                {
                    countLabel.text = "无役";
                }

            }
            else
            {
                countLabel.text = "";
            }
        }
    }

    public void ResetVisual()
    {
        if (colorTint != null)
            colorTint.ResetColor();
    }
}
#endif
