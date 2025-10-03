using UnityEngine;
using System;
#if !UNITY_SERVER
public class InGameUIScreen : MonoBehaviour, IInGameView
{
    public static InGameUIScreen Instance;

    [SerializeField] private PlayerTehaiUIView playerTehaiUIView;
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

        if (playerTehaiUIView != null)
            playerTehaiUIView.OnTileClickedWithIndex += HandleDahaiCode;

        matchService = GameCoreHost.Instance?.clientCore?.Match;
        matchService?.BindView(this);
    }

    void OnDisable()
    {
        if (playerTehaiUIView != null)
            playerTehaiUIView.OnTileClickedWithIndex -= HandleDahaiCode;

        matchService?.BindView(null);
        matchService = null;
    }

    public void HandleDahaiCode(string code, int index)
    {
        matchService?.OnHandTileClicked(code, index);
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
}
#endif