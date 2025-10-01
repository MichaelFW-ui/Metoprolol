using System.Collections.Generic;
using UnityEngine;

public class TestTableFuuro : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private TableView tableView;

    [Header("Config")]
    [SerializeField] private int playerId = 0;

    private MeldStripLayout3D targetStrip;

    void Awake()
    {
        ResolveStrip();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (!Application.isPlaying)
            ResolveStrip();
    }
#endif

    void Update()
    {
        if (!tableView) return;

        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            AddPonFuuro(GetRelativeFromPlayer(1));
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            AddPonFuuro(GetRelativeFromPlayer(2));
        }
        else if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            AddPonFuuro(GetRelativeFromPlayer(3));
        }
        else if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            AddKanFuuro(GetRelativeFromPlayer(1));
        }
        else if (Input.GetKeyDown(KeyCode.Alpha5))
        {
            AddKanFuuro(GetRelativeFromPlayer(2));
        }
        else if (Input.GetKeyDown(KeyCode.Alpha6))
        {
            AddKanFuuro(GetRelativeFromPlayer(3));
        }
        else if (Input.GetKeyDown(KeyCode.Alpha7))
        {
            AddAnkanFuuro();
        }
        else if (Input.GetKeyDown(KeyCode.Alpha8))
        {
            ClearMelds();
        }
    }

    private void AddPonFuuro(int fromPlayerId)
    {
        var called = new Tile("5p");
        var fuuro = new FuuroPon(called, new Tile("0p"), new Tile("5p"), fromPlayerId);
        tableView.AddFuuro(playerId, fuuro);
        if (playerId != 0)
        {

        tableView.AddFuuro(0, fuuro);
        }
    }

    private void AddKanFuuro(int fromPlayerId)
    {
        var called = new Tile("7s");
        var others = new List<Tile> { new Tile("7s"), new Tile("7s"), new Tile("7s") };
        var fuuro = new FuuroKan(called, others, fromPlayerId, false);
        tableView.AddFuuro(playerId, fuuro);
    }

    private void AddAnkanFuuro()
    {
        var fuuro = new FuuroAnkan(new Tile("9m"), new Tile("9m"), new Tile("9m"), new Tile("9m"));
        tableView.AddFuuro(playerId, fuuro);
    }

    private int GetRelativeFromPlayer(int delta)
    {
        int value = (playerId + delta) % 4;
        if (value < 0) value += 4;
        return value;
    }

    private void ClearMelds()
    {
        if (!tableView)
        {
            Debug.LogWarning("[TestTableFuuro] TableView 未设置", this);
            return;
        }
        ResolveStrip();
        tableView.ClearMelds(playerId);
        if (playerId != 0)
            tableView.ClearMelds(0);
    }

    private bool ResolveStrip()
    {
        if (targetStrip) return true;
        if (!tableView) return false;

        targetStrip = tableView.GetMeldStrip(playerId);
        return targetStrip != null;
    }
}
