using UnityEngine;
using System;
#if !UNITY_SERVER
public class InGameUIScreen : MonoBehaviour, IInGameView
{
    public static InGameUIScreen Instance;

    [Header("手牌与听牌展示")]
    [SerializeField] private PlayerTehaiUIView playerTehaiUIView;
    [SerializeField] private PlayerTehaiTenpaiPresenter tenpaiPresenter;
    [SerializeField] private TenpaiListView tenpaiListView;
    [SerializeField] private TableView tableView;

    [Header("操作按钮面板")]
    [SerializeField] private ButtonPanelLayout buttonPanelLayout;
    [SerializeField] private InfoButtonListView infoButtonListView;

    [Header("结算面板")]
    [SerializeField] private TenpaiPanelView tenpaiPanelView;
    [SerializeField] private SeisanPanelView seisanPanelView;
    [SerializeField] private RoundDeltaPanelView deltaPanelView;
    [SerializeField] private MatchSummaryPanelView summaryPanelView;

    // [Header("底部测试脚本（可选）")]
    // [SerializeField] private TestTehaiUIAnim testTehaiAnim;
    // [SerializeField] private TestButtonPanelLayout testButtonPanel;
    // [SerializeField] private TestInfoButtonListView testInfoButtons;
    // [SerializeField] private TestRiichiButtonAndTenpai testRiichiFlow;

    private IMatchService matchService;
    private string lastSelectedCode;
    private int lastSelectedIndex = -1;

    void Awake()
    {
        Instance = this;
    }

    void OnEnable()
    {
        if (!playerTehaiUIView)
            playerTehaiUIView = FindFirstObjectByType<PlayerTehaiUIView>(FindObjectsInactive.Include);

        if (!tenpaiPresenter)
            tenpaiPresenter = FindFirstObjectByType<PlayerTehaiTenpaiPresenter>(FindObjectsInactive.Include);

        if (!tenpaiListView && tenpaiPresenter != null)
            tenpaiListView = tenpaiPresenter.GetComponentInChildren<TenpaiListView>(true);

        if (!buttonPanelLayout)
            buttonPanelLayout = FindFirstObjectByType<ButtonPanelLayout>(FindObjectsInactive.Include);

        if (!infoButtonListView && buttonPanelLayout != null)
        {
            // 假定 InfoButtonListView 与 ButtonPanelLayout 同层或子节点
            infoButtonListView = buttonPanelLayout.GetComponentInChildren<InfoButtonListView>(true);
        }

        if (!tableView)
            tableView = FindFirstObjectByType<TableView>(FindObjectsInactive.Include);

        if (!tenpaiPanelView)
            tenpaiPanelView = FindFirstObjectByType<TenpaiPanelView>(FindObjectsInactive.Include);

        if (!seisanPanelView)
            seisanPanelView = FindFirstObjectByType<SeisanPanelView>(FindObjectsInactive.Include);

        if (!deltaPanelView)
            deltaPanelView = FindFirstObjectByType<RoundDeltaPanelView>(FindObjectsInactive.Include);

        if (!summaryPanelView)
            summaryPanelView = FindFirstObjectByType<MatchSummaryPanelView>(FindObjectsInactive.Include);

        if (playerTehaiUIView != null)
            playerTehaiUIView.OnTileClickedWithIndex += HandleDahaiCode;

        if (buttonPanelLayout != null)
            buttonPanelLayout.OnActionInvoked.AddListener(HandleButtonPanelAction);

        matchService = GameCoreHost.Instance?.clientCore?.Match;
        matchService?.BindView(this);
    }

    void OnDisable()
    {
        if (playerTehaiUIView != null)
            playerTehaiUIView.OnTileClickedWithIndex -= HandleDahaiCode;

        if (buttonPanelLayout != null)
            buttonPanelLayout.OnActionInvoked.RemoveListener(HandleButtonPanelAction);

        matchService?.BindView(null);
        matchService = null;
    }

    public void HandleDahaiCode(string code, int index)
    {
        matchService?.OnHandTileClicked(code, index);
    }

    private void HandleButtonPanelAction(ButtonType type, Tile[] tiles)
    {
        matchService?.OnActionButtonInvoked(type, tiles);
    }

    public void ShowTileSelection(string code, int index)
    {
        lastSelectedCode = code;
        lastSelectedIndex = index;
        Debug.Log($"[InGameUIScreen] 当前选择 {code} @ {index}");
    }

    public void ShowGameStarted(string roomId, string gameId)
    {
        Debug.Log($"[InGameUIScreen] 房间 {roomId} 游戏开始，GameId={gameId}");
    }

    public void AttachMatchService(IMatchService service)
    {
        matchService = service;
    }

    // === 对外暴露的便捷访问器 ===

    public PlayerTehaiUIView TehaiView => playerTehaiUIView;
    public PlayerTehaiTenpaiPresenter TenpaiPresenter => tenpaiPresenter;
    public TenpaiListView TenpaiList => tenpaiListView;
    public TableView Table => tableView;
    public ButtonPanelLayout ButtonPanel => buttonPanelLayout;
    public InfoButtonListView InfoButtons => infoButtonListView;
    public TenpaiPanelView TenpaiPanel => tenpaiPanelView;
    public SeisanPanelView SeisanPanel => seisanPanelView;
    public RoundDeltaPanelView DeltaPanel => deltaPanelView;
    public MatchSummaryPanelView SummaryPanel => summaryPanelView;

//     public TestTehaiUIAnim TehaiTest => testTehaiAnim;
    //     public TestButtonPanelLayout ButtonPanelTest => testButtonPanel;
    //     public TestInfoButtonListView InfoButtonTest => testInfoButtons;
    //     public TestRiichiButtonAndTenpai RiichiFlowTest => testRiichiFlow;
}
#endif
