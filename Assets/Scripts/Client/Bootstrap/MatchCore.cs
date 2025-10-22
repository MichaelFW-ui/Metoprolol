#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Networking.Protocol;
using Newtonsoft.Json;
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
    private long seqExpecting = 0;

    public PlayerState PlayerState => playerState;
    public IReadOnlyDictionary<string, int> PlayerInGameIds => playerInGameIds;
    public long SeqExpecting => seqExpecting;
    public bool IsHandAnimationDone => presenter?.IsHandAnimationDone ?? true;

    // ===== Lifecycle =====
    public MatchCore(ClientGameStatus gameStatus)
    {
        status = gameStatus ?? throw new ArgumentNullException(nameof(gameStatus));
        playerState = new PlayerState(0);
        presenter = new MatchMjaiPresenter(status, playerState);
        presenter.BindActionDispatcher(DispatchPlayerAction);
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
                                     screen.Table,
                                     screen.TenpaiPanel,
                                     screen.SeisanPanel,
                                     screen.DeltaPanel,
                                     screen.SummaryPanel);
            }
        }
    }


    // ===== UI Interaction =====
    /// <summary>
    /// 手牌点击之后，可以直接播放动画。因为打牌是没有那么多问题的。
    /// 但是按钮点击的问题，就需要发送到服务器并等待回应了。因为有时候并不是一定能打出去。
    /// </summary>
    /// <param name="code"></param>
    /// <param name="orderIndex"></param>
    public void OnHandTileClicked(string code, int orderIndex)
    {
        if (string.IsNullOrWhiteSpace(code))
            return;

        presenter.ApplyHandTileClick(code, orderIndex);
        view?.ShowTileSelection(code, orderIndex);
    }


    public void OnActionButtonInvoked(ButtonType type, Tile[] tiles)
    {
        Tile[] snapshot;
        if (tiles == null || tiles.Length == 0)
        {
            snapshot = Array.Empty<Tile>();
        }
        else
        {
            snapshot = new Tile[tiles.Length];
            Array.Copy(tiles, snapshot, tiles.Length);
        }

        try
        {
            presenter.HandleActionButton(type, snapshot);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[MatchCore] 处理按钮 {type} 失败: {ex.Message}");
        }
    }

    private void DispatchPlayerAction(MjaiEvent action)
    {
        if (action == null)
            return;

        var facade = ClientNetworkFacade.Instance;
        if (facade == null)
        {
            Debug.LogError("[MatchCore] ClientNetworkFacade 实例缺失，无法发送 MjaiAction。");
            return;
        }

        var roomId = presenter.CurrentRoomId;
        if (string.IsNullOrEmpty(roomId))
        {
            Debug.LogWarning("[MatchCore] 当前房间未初始化，忽略打牌请求。");
            return;
        }

        var req = new MjaiActionReq
        {
            RoomId = roomId,
            ExpectedSeq = seqExpecting,
            ActionJson = JsonConvert.SerializeObject(action)
        };

        facade.SendMjaiAction(req);
        // 应该在接收的时候更新seqExpecting。服务器发送的才是真正的Mjai。客户端发送的勉强算是Action，不算数。
    }


    // ===== Network Events =====
    public void OnMjaiBatchReceived(MjaiBatchDto batch)
    {
        if (batch == null)
        {
            Debug.LogWarning("[MatchCore] 收到空的 MjaiBatchDto");
            return;
        }

        if (batch.FromSeq != seqExpecting)
        {
            Debug.LogWarning($"[MatchCore] 期望序号 {seqExpecting}，但批次从 {batch.FromSeq} 开始，准备尝试补齐");
            seqExpecting = batch.FromSeq;
        }

        var parsedEvents = new List<MjaiEvent>();
        var rawEvents = batch.JsonEvents ?? new List<string>();

        foreach (var json in rawEvents)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                seqExpecting++;
                Debug.LogWarning("[MatchCore] 遇到空的事件字符串，跳过");
                continue;
            }

            try
            {
                var mjaiEvent = MjaiEvent.Parse(json);
                if (mjaiEvent != null)
                {
                    parsedEvents.Add(mjaiEvent);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MatchCore] 解析 Mjai 事件失败: {ex.Message}\n{json}");
            }
            finally
            {
                seqExpecting++;
            }
        }

        // 对齐服务器给出的 ToSeq，避免解析失败导致序号滞后
        var nextSeq = batch.ToSeq + 1;
        if (nextSeq > seqExpecting)
        {
            seqExpecting = nextSeq;
        }

        presenter.HandleMjaiBatch(batch, parsedEvents);
    }

    /// <summary>网络同步：对局开始。</summary>
    public void OnGameStarted(string roomId, string gameId, IReadOnlyDictionary<string, int> mapping)
    {
        playerInGameIds = mapping != null
            ? new Dictionary<string, int>(mapping)
            : new Dictionary<string, int>();

        if (!string.IsNullOrEmpty(status.SelfPlayerId))
        {
            playerState.playerId = (byte)Mathf.Clamp(playerInGameIds[status.SelfPlayerId], 0, 3);
        }

        seqExpecting = 0;
        Debug.Log($"MAPPING {Newtonsoft.Json.JsonConvert.SerializeObject(mapping)}");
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
