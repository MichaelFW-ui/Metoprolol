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

    /// <summary>
    /// 设置听牌信息。
    /// </summary>
    public void SetData(Tile tile, int remainCount)
    {
        if (tileImage != null)
        {
            if (tile != null)
            {
                tileImage.gameObject.SetActive(true);
                tileImage.SetCode(tile.ToString());
            }
            else
            {
                tileImage.gameObject.SetActive(false);
            }
        }

        if (countLabel != null)
        {
            countLabel.text = remainCount.ToString();
        }
    }
}
#endif
