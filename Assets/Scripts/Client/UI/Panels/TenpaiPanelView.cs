
using System.Collections.Generic;
using TMPro;
using UnityEngine;

#if !UNITY_SERVER
/// <summary>
/// 展示单个听牌信息，包含牌面与剩余枚数。
/// </summary>
public sealed class TenpaiPanelView : MonoBehaviour
{
    [Header("TenpaiListViewOnlyPais")]
    [SerializeField] private List<TenpaiListViewOnlyPais> tenpaiListViewsOnlyPais;

    void SetPlayerTenpaiInfo(int playerIdUIDomain, List<Tile> tenpais)
    {
        if (tenpais.Count > 0)
        {

            tenpaiListViewsOnlyPais[playerIdUIDomain].SetData(tenpais);
        }
        else
        {
            tenpaiListViewsOnlyPais[playerIdUIDomain].gameObject.SetActive(false);
        }
    }
}
#endif
