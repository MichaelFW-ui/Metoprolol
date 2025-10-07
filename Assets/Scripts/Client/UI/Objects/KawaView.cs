using UnityEngine;
using System.Collections.Generic;

public class KawaView : MonoBehaviour, IKawaView
{
    [Header("Lines of the river (Inspector 拖 4 行: 6 / 6 / 6 / 12)")]
    [SerializeField] private List<KawaLineView> lines = new List<KawaLineView>();

    void Reset()
    {
        // 自动抓取子节点里的 KawaLineView
        lines = new List<KawaLineView>(GetComponentsInChildren<KawaLineView>(true));
    }

    public void ClearAll()
    {
        foreach (var ln in lines)
            if (ln) ln.ClearAll();
    }

    public TileView AddTile(Tile tile, bool riichi)
    {
        foreach (var ln in lines)
        {
            if (!ln) continue;
            if (ln.Count < ln.Capacity)
            {
                var tileView = ln.AddTile(tile, riichi);
                if (tileView != null) return tileView;
            }
        }
        Debug.LogWarning("[KawaView] Kawa is full (30).");
        return null;
    }

    public void TakeLastTile()
    {
        for (int i = lines.Count - 1; i >= 0; i--)
        {
            var ln = lines[i];
            if (ln && ln.Count > 0)
            {
                ln.TakeLastTile();
                return;
            }
        }
    }

    public TileView PeekLastTile()
    {
        for (int i = lines.Count - 1; i >= 0; i--)
        {
            var ln = lines[i];
            if (ln == null) continue;
            if (ln.Count <= 0) continue;
            var tv = ln.PeekLastTile();
            if (tv != null)
                return tv;
        }
        return null;
    }
}
