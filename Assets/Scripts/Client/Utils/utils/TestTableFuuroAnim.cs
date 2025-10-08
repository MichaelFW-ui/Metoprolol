using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TestTableFuuroAnim : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private TableView tableView;

    [Header("Config")]
    [SerializeField] private int selfSeat = 0;
    [SerializeField] private int consumedSeat = 3; // 上家
    [SerializeField] private string baseTehaiString = "1m2m3m4m5m6m7m8m9m2p2p3p3p";
    [SerializeField] private string consumedTileCode = "4p";
    [SerializeField] private List<string> fuuroHandCodes = new() { "2p", "3p" };
    [SerializeField] private FuuroType fuuroType = FuuroType.PonRight;

    private bool expectReset = true;
    private PlayerTehaiView selfTehaiView;
    private KawaView consumedKawaView;

    void Start()
    {
        EnsureRefs();
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Space))
            return;

        if (!EnsureRefs())
            return;

        if (expectReset)
        {
            PerformResetStage();
        }
        else
        {
            PerformFuuroStage();
        }

        expectReset = !expectReset;
    }

    private void PerformResetStage()
    {
        if (!EnsureRefs())
            return;

        tableView.ClearMelds(selfSeat);

        var baseTehai = new Tehai(new TileStringEnumerator(baseTehaiString));
        tableView.SetTehaiOnTable(selfSeat, baseTehai.GetTiles());

        selfTehaiView?.ConformLast();

        if (consumedKawaView != null)
        {
            consumedKawaView.ClearAll();
            consumedKawaView.AddTile(new Tile(consumedTileCode), false);
        }
    }

    private void PerformFuuroStage()
    {
        if (!EnsureRefs())
            return;

        var tiles = new List<Tile>(fuuroHandCodes.Count);
        foreach (var code in fuuroHandCodes)
        {
            if (string.IsNullOrEmpty(code))
                continue;
            tiles.Add(new Tile(code));
        }
        var chi = new FuuroChi(Tile.FromString(consumedTileCode), tiles[0], tiles[1]);
        // ((ITableView)tableView).FuuroTehai(selfSeat, fuuroType, tiles, consumedSeat);
        ((ITableView)tableView).AddFuuro(selfSeat, chi);
    }

    private bool EnsureRefs()
    {
        if (!tableView)
        {
            Debug.LogWarning("[TestTableFuuroAnim] TableView 未设置", this);
            return false;
        }

        selfTehaiView = tableView.GetPlayerTehaiView(selfSeat);
        consumedKawaView = tableView.GetKawaView(consumedSeat);

        if (!selfTehaiView)
        {
            Debug.LogWarning("[TestTableFuuroAnim] 未找到玩家手牌视图", this);
            return false;
        }

        if (!consumedKawaView)
        {
            Debug.LogWarning("[TestTableFuuroAnim] 未找到上家牌河视图", this);
            return false;
        }

        return true;
    }

    private readonly struct TileStringEnumerator : IEnumerable<Tile>
    {
        private readonly string source;

        public TileStringEnumerator(string src)
        {
            source = src ?? string.Empty;
        }

        public IEnumerator<Tile> GetEnumerator()
        {
            for (int i = 0; i + 1 < source.Length; i += 2)
            {
                var code = source.Substring(i, 2);
                yield return new Tile(code);
            }
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
