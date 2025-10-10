#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Networking.Protocol;
using UnityEngine;

// 依赖：ClientNetworkFacade、RoutesDefs

public sealed class LobbyCore : ILobbyService
{
    private sealed class LobbyPlayerRecord
    {
        public string PlayerId;
        public string DisplayName;
        public bool IsReady;
        public int Seat;
    }

    private readonly ClientGameStatus status;
    private ILobbyView view;
    private readonly Dictionary<string, LobbyPlayerRecord> players = new();
    private readonly List<LobbyPlayerInfo> snapshot = new();

    private bool isReady;
    private string currentRoomId = string.Empty;
    private bool readyRequestInFlight;

    // ===== Public API =====
    public LobbyCore(ClientGameStatus status)
    {
        this.status = status ?? throw new ArgumentNullException(nameof(status));
    }

    public event Action<IReadOnlyList<LobbyPlayerInfo>> LobbyPlayersChanged;

    public IReadOnlyList<LobbyPlayerInfo> CurrentPlayers => snapshot;

    public bool IsReady => isReady;

    public string CurrentRoomId => currentRoomId;

    // ===== View Binding =====
    public void BindView(ILobbyView newView)
    {
        if (view == newView) return;

        if (view != null)
        {
            view.ReadyButtonClicked -= HandleReadyClicked;
            view.LeaveButtonClicked -= HandleLeaveClicked;
            view.CreateRoomClicked -= HandleCreateClicked;
            view.JoinRoomRequested -= HandleJoinRequested;
        }

        view = newView;

        if (view != null)
        {
            view.ReadyButtonClicked += HandleReadyClicked;
            view.LeaveButtonClicked += HandleLeaveClicked;
            view.CreateRoomClicked += HandleCreateClicked;
            view.JoinRoomRequested += HandleJoinRequested;
            view.RenderPlayers(snapshot);
            view.SetReadyState(isReady);
        }
    }


    // ===== Room Operations =====
    /// <summary>创建房间成功后自动加入。</summary>
    public async Task<(bool ok, string err)> CreateRoomAsync( string roomName = null, string settings = "{}", CancellationToken ct = default)
    {
        var (ok, roomId, err) = await ClientNetworkFacade.Instance.CreateRoomAsync(roomName, settings, ct);
        if (!ok || string.IsNullOrEmpty(roomId))
        {
            var message = string.IsNullOrEmpty(err) ? "创建房间失败" : err;
            view?.ShowMessage(message);
            return (false, message);
        }

        return await JoinRoomAsync(roomId, ct);
    }

    /// <summary>加入指定房间。</summary>
    public async Task<(bool ok, string err)> JoinRoomAsync(string roomId, CancellationToken ct = default)
    {
        var (ok, err) = await ClientNetworkFacade.Instance.JoinRoomAsync(roomId, ct);
        if (ok)
        {
            currentRoomId = roomId;
            ResetLocalState(preserveRoomId: true);
        }
        else
        {
            view?.ShowMessage(err);
        }
        return (ok, roomId);
    }

    /// <summary>离开当前房间或指定房间。</summary>
    public async Task<(bool ok, string err)> LeaveRoomAsync(string roomId = null, CancellationToken ct = default)
    {
        var (ok, err) = await ClientNetworkFacade.Instance.LeaveRoomAsync(roomId, ct);
        if (ok)
        {
            ResetLocalState(preserveRoomId: false);
        }
        else
        {
            view?.ShowMessage(err);
        }
        return (ok, err);
    }

    /// <summary>切换自身准备状态。</summary>
    public async Task<(bool ok, string err)> SetReadyAsync(bool ready, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(currentRoomId))
            return (false, "未加入房间");

        if (readyRequestInFlight)
            return (false, "正在处理上一条准备请求");

        readyRequestInFlight = true;
        try
        {
            var (ok, err) = await ClientNetworkFacade.Instance.SetReadyAsync(ready, ct);
            if (ok)
            {
                ApplyReadyState(status.SelfPlayerId, ready, true);
            }
            else if (!string.IsNullOrEmpty(err))
            {
                view?.ShowMessage(err);
            }
            return (ok, err);
        }
        finally
        {
            readyRequestInFlight = false;
        }
    }


    // ===== Network Event Hooks =====
    /// <summary>网络：有玩家加入房间。</summary>
    public void OnRoomJoined(string roomId, string playerId, int seat)
    {
        if (string.IsNullOrEmpty(roomId)) return;

        if (string.IsNullOrEmpty(currentRoomId))
            currentRoomId = roomId;

        if (!string.Equals(currentRoomId, roomId, StringComparison.Ordinal))
            return;

        var record = GetOrCreate(playerId);
        record.Seat = seat;
        record.DisplayName = playerId;

        if (playerId == status.SelfPlayerId)
        {
            ApplyReadyState(playerId, false, false);
        }

        NotifyPlayersChanged();
    }

    /// <summary>网络：玩家准备状态更新。</summary>
    public void OnRoomReady(string roomId, string playerId, bool ready)
    {
        if (!string.Equals(currentRoomId, roomId, StringComparison.Ordinal))
            return;

        ApplyReadyState(playerId, ready, true);
    }

    /// <summary>网络：房间开始对局。</summary>
    public void OnGameStarted(string roomId, string gameId)
    {
        if (!string.Equals(currentRoomId, roomId, StringComparison.Ordinal))
            return;

        view?.ShowMessage("对局开始");
        foreach (var record in players.Values)
            record.IsReady = false;
        isReady = false;
        view?.SetReadyState(false);
        NotifyPlayersChanged();
    }


    // ===== Internal Helpers =====
    private LobbyPlayerRecord GetOrCreate(string playerId)
    {
        if (string.IsNullOrEmpty(playerId)) playerId = string.Empty;
        if (!players.TryGetValue(playerId, out var record))
        {
            record = new LobbyPlayerRecord
            {
                PlayerId = playerId,
                DisplayName = playerId,
                IsReady = false,
                Seat = -1
            };
            players[playerId] = record;
        }
        return record;
    }

    private void ApplyReadyState(string playerId, bool ready, bool notifyView)
    {
        var record = GetOrCreate(playerId);
        record.IsReady = ready;

        if (playerId == status.SelfPlayerId)
        {
            isReady = ready;
            if (notifyView)
                view?.SetReadyState(ready);
        }

        if (notifyView)
            NotifyPlayersChanged();
    }

    private void NotifyPlayersChanged()
    {
        snapshot.Clear();
        foreach (var record in players.Values.OrderBy(r => r.Seat).ThenBy(r => r.PlayerId))
        {
            snapshot.Add(new LobbyPlayerInfo(record.PlayerId, record.DisplayName, record.IsReady, record.Seat));
        }

        var readonlySnapshot = snapshot.AsReadOnly();
        LobbyPlayersChanged?.Invoke(readonlySnapshot);
        view?.RenderPlayers(readonlySnapshot);
    }

    private void ResetLocalState(bool preserveRoomId)
    {
        players.Clear();
        snapshot.Clear();
        isReady = false;
        if (!preserveRoomId)
            currentRoomId = string.Empty;

        NotifyPlayersChanged();
        view?.SetReadyState(false);
    }

    // ===== UI Handlers =====
    /// <summary>UI 请求切换准备状态。</summary>
    private void HandleReadyClicked()
    {
        MainThreadDispatcher.Post(async () =>
        {
            var target = !IsReady;
            var (ok, err) = await SetReadyAsync(target);
            if (!ok && !string.IsNullOrEmpty(err))
            {
                view?.ShowMessage(err);
            }
        });
    }

    /// <summary>UI 请求离开房间。</summary>
    private void HandleLeaveClicked()
    {
        MainThreadDispatcher.Post(async () =>
        {
            var (ok, err) = await LeaveRoomAsync();
            if (!ok && !string.IsNullOrEmpty(err))
            {
                view?.ShowMessage(err);
            }
        });
    }

    /// <summary>UI 请求创建房间。</summary>
    private void HandleCreateClicked()
    {
        MainThreadDispatcher.Post(async () =>
        {
            var (ok, err) = await CreateRoomAsync();
            if (!ok && !string.IsNullOrEmpty(err))
            {
                view?.ShowMessage(err);
            }
        });
    }

    /// <summary>UI 请求加入指定房间。</summary>
    private void HandleJoinRequested(string roomId)
    {
        if (string.IsNullOrWhiteSpace(roomId))
        {
            view?.ShowMessage("房间号不能为空");
            return;
        }

        MainThreadDispatcher.Post(async () =>
        {
            var (ok, err) = await JoinRoomAsync(roomId.Trim());
            if (!ok && !string.IsNullOrEmpty(err))
            {
                view?.ShowMessage(err);
            }
        });
    }
}
#endif
