using System.Collections.Generic;
using UnityEngine;

#if !UNITY_SERVER
/// <summary>
/// InfoTileListView 负责展示最多四张信息牌，缺失的项会被隐藏。
/// </summary>
public sealed class InfoTileListView : MonoBehaviour
{
    [Header("展示用手牌槽位（从左到右）")]
    [SerializeField] private List<TileImage> tileSlots = new List<TileImage>(4);

    /// <summary>
    /// 传入牌面信息，依次更新槽位，未提供的槽位隐藏。
    /// </summary>
    public void SetTiles(List<Tile> tiles)
    {
        if (tileSlots == null || tileSlots.Count == 0)
            return;

        int providedCount = tiles != null ? tiles.Count : 0;

        for (int i = 0; i < tileSlots.Count; i++)
        {
            var slot = tileSlots[i];
            if (!slot)
                continue;

            if (i < providedCount && tiles[i] != null)
            {
                slot.gameObject.SetActive(true);
                slot.SetCode(tiles[i].ToString());
            }
            else
            {
                slot.gameObject.SetActive(false);
            }
        }
    }
}
#endif
