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

    public void AddTile(Tile tile, bool riichi)
    {
        foreach (var ln in lines)
        {
            if (!ln) continue;
            if (ln.Count < ln.Capacity)
            {
                ln.AddTile(tile, riichi);
                return;
            }
        }
        Debug.LogWarning("[KawaView] Kawa is full (30).");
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
}
