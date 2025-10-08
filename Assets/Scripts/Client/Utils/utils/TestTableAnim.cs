using System.Collections;
using UnityEngine;

public class TestTableAnim : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private TableView tableView;

    [Header("Config")]
    [SerializeField] private int playerId = 0;
    [SerializeField] private string baseTehaiString = "123456789m123p1s";
    [SerializeField] private string tsumoTileCode = "5s";
    [SerializeField] private string ronTehaiString = "123456789m123p1s";
    [SerializeField] private float restoreDelay = 1.0f;

    private PlayerTehaiView playerTehaiView;
    private KawaView playerKawaView;
    private Coroutine restoreRoutine;

    void OnEnable()
    {
        if (tableView != null)
        {
            tableView.PlayerTsumoAgariCompleted.AddListener(OnTsumoAgariFinished);
            tableView.PlayerRonAgariCompleted.AddListener(OnRonAgariFinished);
        }
    }

    void OnDisable()
    {
        if (tableView != null)
        {
            tableView.PlayerTsumoAgariCompleted.RemoveListener(OnTsumoAgariFinished);
            tableView.PlayerRonAgariCompleted.RemoveListener(OnRonAgariFinished);
        }
    }

    void Awake()
    {
        ResolvePlayerRefs(false);
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (!Application.isPlaying)
            ResolvePlayerRefs(false);
    }
#endif

    void Start()
    {
        if (!ResolvePlayerRefs())
            return;
        ResetToInitialHand();
    }

    void Update()
    {
        if (!tableView) return;
        if (!EnsurePlayerRefs()) return;

        if (Input.GetKeyDown(KeyCode.Alpha1))
            TestDahai();
        else if (Input.GetKeyDown(KeyCode.Alpha2))
            TestTsumoAgari();
        else if (Input.GetKeyDown(KeyCode.Alpha3))
            TestRonAgari();
        else if (Input.GetKeyDown(KeyCode.Alpha4))
            TestDahaiRiichi();
    }

    private void TestDahai()
    {
        if (!EnsurePlayerRefs()) return;

        PrepareHandWithTsumo();
        var targetCode = tsumoTileCode;
        int idx = FindActiveTileIndex(targetCode);
        if (idx < 0)
        {
            Debug.LogWarning("[TestTableAnim] 未找到可用于打牌的手牌索引", this);
            return;
        }

        ((ITableView)tableView).DahaiTehai(playerId, idx, true, false, Tile.FromString(targetCode));
    }

    private void TestDahaiRiichi()
    {
        if (!EnsurePlayerRefs()) return;

        PrepareHandWithTsumo();
        var targetCode = tsumoTileCode;
        int idx = FindActiveTileIndex(targetCode);
        if (idx < 0)
        {
            Debug.LogWarning("[TestTableAnim] 未找到可用于打牌的手牌索引", this);
            return;
        }

        ((ITableView)tableView).DahaiTehai(playerId, idx, true, true, Tile.FromString(targetCode));
    }

    private void TestTsumoAgari()
    {
        if (!EnsurePlayerRefs()) return;

        ResetToInitialHand();
        var hand = new Tehai(baseTehaiString);
        var tsumoTile = new Tile(tsumoTileCode);
        ((ITableView)tableView).PlayerTsumoAgari(playerId, hand, tsumoTile);
    }

    private void TestRonAgari()
    {
        if (!EnsurePlayerRefs()) return;

        ResetToInitialHand();
        var ronHand = new Tehai(ronTehaiString);
        ((ITableView)tableView).PlayerRonAgari(playerId, ronHand);
    }

    private void PrepareHandWithTsumo()
    {
        if (!EnsurePlayerRefs()) return;

        ResetToInitialHand();
        var baseTehai = new Tehai(baseTehaiString);
        var tsumoTile = new Tile(tsumoTileCode);
        tableView.TsumoTile(playerId, baseTehai.GetTiles(), tsumoTile);
    }

    private int FindActiveTileIndex(string code)
    {
        if (!EnsurePlayerRefs()) return -1;

        var views = playerTehaiView.GetTileViews();
        int fallback = -1;
        for (int i = 0; i < views.Count; i++)
        {
            var tv = views[i];
            if (!tv || !tv.gameObject.activeSelf) continue;

            fallback = i;
            var tileCode = tv.GetCode();
            if (!string.IsNullOrEmpty(code) && tileCode == code)
                return i;
        }
        return fallback;
    }

    private void ResetToInitialHand()
    {
        if (restoreRoutine != null)
        {
            StopCoroutine(restoreRoutine);
            restoreRoutine = null;
        }

        if (!EnsurePlayerRefs())
        {
            Debug.LogWarning("[TestTableAnim] 无法复位：缺少玩家视图引用", this);
            return;
        }

        // if (playerKawaView)
        //     playerKawaView.ClearAll();

        var baseTehai = new Tehai(baseTehaiString);
        playerTehaiView.ResetAll();
        tableView.SetTehaiOnTable(playerId, baseTehai.GetTiles());

        playerTehaiView.ConformLast();
    }

    private void OnTsumoAgariFinished(int pid)
    {
        if (pid != playerId) return;
        ScheduleRestore();
    }

    private bool ResolvePlayerRefs(bool logWarnings = true)
    {
        playerTehaiView = null;
        playerKawaView = null;

        if (!tableView)
        {
            if (logWarnings)
                Debug.LogWarning("[TestTableAnim] TableView 未设置", this);
            return false;
        }

        playerTehaiView = tableView.GetPlayerTehaiView(playerId);
        playerKawaView = tableView.GetKawaView(playerId);

        if (logWarnings)
        {
            if (!playerTehaiView)
                Debug.LogWarning($"[TestTableAnim] PlayerTehaiView[{playerId}] 未找到", this);
            if (!playerKawaView)
                Debug.LogWarning($"[TestTableAnim] KawaView[{playerId}] 未找到", this);
        }

        return playerTehaiView && playerKawaView;
    }

    private bool EnsurePlayerRefs()
    {
        if (playerTehaiView && playerKawaView) return true;
        return ResolvePlayerRefs(false);
    }

    private void OnRonAgariFinished(int pid)
    {
        if (pid != playerId) return;
        ScheduleRestore();
    }

    private void ScheduleRestore()
    {
        if (restoreRoutine != null)
            StopCoroutine(restoreRoutine);
        restoreRoutine = StartCoroutine(CoRestoreAfterDelay());
    }

    private IEnumerator CoRestoreAfterDelay()
    {
        yield return new WaitForSeconds(restoreDelay);
        ResetToInitialHand();
    }
}
