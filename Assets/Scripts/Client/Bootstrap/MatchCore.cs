#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Networking.Protocol;
using UnityEngine;
using UnityEngine.Assertions;

/// <summary>
/// 客户端对局核心：维护本地 PlayerState，并通过 IInGameView 驱动 UI。
/// </summary>
public sealed class MatchCore : IMatchService
{
    private readonly ClientGameStatus status;
    private readonly PlayerState playerState;
    private IInGameView view;

    private Tile lastSelectedTile;
    private int lastSelectedIndex = -1;
    private Dictionary<string, int> playerInGameIds = new();

    public PlayerState PlayerState => playerState;
    public Tile LastSelectedTile => lastSelectedTile;
    public int LastSelectedIndex => lastSelectedIndex;
    public IReadOnlyDictionary<string, int> PlayerInGameIds => playerInGameIds;

    // ===== Lifecycle =====
    public MatchCore(ClientGameStatus gameStatus)
    {
        status = gameStatus ?? throw new ArgumentNullException(nameof(gameStatus));
        playerState = new PlayerState(0);
    }

    // ===== View Binding =====
    public void BindView(IInGameView targetView)
    {
        if (view == targetView)
            return;

        if (view != null)
            view.AttachMatchService(null);

        view = targetView;

        if (view != null)
            view.AttachMatchService(this);
    }


    // ===== UI Interaction =====
    public void OnHandTileClicked(string code, int orderIndex)
    {
        if (string.IsNullOrWhiteSpace(code))
            return;

        Assert.IsNotNull(status);

        try
        {
            lastSelectedTile = new Tile(code);
            lastSelectedIndex = orderIndex;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"MatchCore.OnHandTileClicked: 解析牌码失败 {code}, {ex.Message}");
            return;
        }

        view?.ShowTileSelection(code, orderIndex);
    }


    // ===== Network Events =====
    public void OnMjaiBatchReceived(MjaiBatchDto batch)
    {
        if (batch == null)
            return;

        // TODO: 将 Mjai 批处理应用到 playerState 并刷新 UI。
        int eventCount = batch.JsonEvents != null ? batch.JsonEvents.Count : 0;
        Debug.Log($"[MatchCore] 收到 Mjai 批次，事件数: {eventCount}");
    }

    /// <summary>网络同步：对局开始。</summary>
    public void OnGameStarted(string roomId, string gameId, IReadOnlyDictionary<string, int> mapping)
    {
        playerInGameIds = mapping != null
            ? new Dictionary<string, int>(mapping)
            : new Dictionary<string, int>();

        if (!string.IsNullOrEmpty(status.SelfPlayerId) && playerInGameIds.TryGetValue(status.SelfPlayerId, out var inGameId))
        {
            playerState.playerId = (byte)Mathf.Clamp(inGameId, 0, 3);
        }

        lastSelectedTile = null;
        lastSelectedIndex = -1;

        view?.ShowGameStarted(roomId, gameId);
    }

    // ===== Misc Operations =====
    public Task<(bool ok, string err)> DiceRequest(CancellationToken ct = default)
    {
        // TODO: 调用网络层接口掷骰，当前返回占位结果。
        return Task.FromResult((false, "DiceRequest 未实现"));
    }
}
#endif