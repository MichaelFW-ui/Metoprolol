#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Networking.Protocol;
using UnityEngine;

/// <summary>
/// 客户端对局核心：维护本地 PlayerState，并通过 IInGameView 驱动 UI。
/// </summary>
public sealed class MatchCore : IMatchService
{
    private readonly ClientGameStatus status;
    private readonly PlayerState playerState;
    private readonly MatchMjaiPresenter presenter;
    private IInGameView view;
    private Dictionary<string, int> playerInGameIds = new();

    public PlayerState PlayerState => playerState;
    public IReadOnlyDictionary<string, int> PlayerInGameIds => playerInGameIds;

    // ===== Lifecycle =====
    public MatchCore(ClientGameStatus gameStatus)
    {
        status = gameStatus ?? throw new ArgumentNullException(nameof(gameStatus));
        playerState = new PlayerState(0);
        presenter = new MatchMjaiPresenter(status, playerState);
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
        {
            view.AttachMatchService(this);

            if (view is InGameUIScreen screen)
            {
                presenter.BindViews(screen.TehaiView,
                                     screen.TenpaiPresenter,
                                     screen.TenpaiList,
                                     screen.ButtonPanel,
                                     screen.InfoButtons,
                                     screen.Table);
            }
        }
    }


    // ===== UI Interaction =====
    public void OnHandTileClicked(string code, int orderIndex)
    {
        if (string.IsNullOrWhiteSpace(code))
            return;

        presenter.ApplyPlayerSelection(code, orderIndex);
        view?.ShowTileSelection(code, orderIndex);
    }


    // ===== Network Events =====
    public void OnMjaiBatchReceived(MjaiBatchDto batch)
    {
        presenter.HandleMjaiBatch(batch);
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

        view?.ShowGameStarted(roomId, gameId);
        presenter.HandleGameStarted(roomId, gameId, playerInGameIds);
    }

    // ===== Misc Operations =====
    public Task<(bool ok, string err)> DiceRequest(CancellationToken ct = default)
    {
        // TODO: 调用网络层接口掷骰，当前返回占位结果。
        return Task.FromResult((false, "DiceRequest 未实现"));
    }
}
#endif
