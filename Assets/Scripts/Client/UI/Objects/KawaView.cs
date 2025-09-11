using UnityEngine;
using System.Collections.Generic;
public class KawaView : MonoBehaviour, IKawaView
{
    [SerializeField] private List<TileView> kawaTiles = new List<TileView>();
    [SerializeField] private int idx = 0;

    public void ClearAll()
    {

    }

    public void AddTile(Tile tile, bool riichi)
    {

    }

    public void TakeLastTile()
    {

    }
}
