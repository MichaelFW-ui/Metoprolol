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
    private string currentOwnerId = string.Empty;
    private MahjongSettings currentSettings;
    private bool readyRequestInFlight;

    // ===== Public API =====
    public LobbyCore(ClientGameStatus status)
    {
        this.status = status ?? throw new ArgumentNullException(nameof(status));
        currentSettings = MahjongSettings.CreateDefault();
    }

    public event Action<IReadOnlyList<LobbyPlayerInfo>> LobbyPlayersChanged;
    public event Action<MahjongSettings> RoomSettingsChanged;
    public event Action<string> RoomOwnerChanged;

    public IReadOnlyList<LobbyPlayerInfo> CurrentPlayers => snapshot;

    public bool IsReady => isReady;

    public string CurrentRoomId => currentRoomId;

    public string CurrentOwnerId => currentOwnerId;

    public MahjongSettings CurrentSettings => currentSettings;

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
    public async Task<(bool ok, string err)> CreateRoomAsync(string roomName = null, MahjongSettings settings = null, CancellationToken ct = default)
    {
        var (ok, roomId, err) = await ClientNetworkFacade.Instance.CreateRoomAsync(roomName, settings, ct);
        if (!ok || string.IsNullOrEmpty(roomId))
        {
            var message = string.IsNullOrEmpty(err) ? "创建房间失败" : err;
            view?.ShowMessage(message);
            return (false, message);
        }

        // 创建房间成功，设置房主和设置
        currentOwnerId = status.SelfPlayerId;
        currentSettings = settings?.Clone() ?? MahjongSettings.CreateDefault();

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

    /// <summary>更新房间设置（仅房主可调用）。</summary>
    public async Task<(bool ok, string err)> UpdateRoomSettingsAsync(MahjongSettings settings, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(currentRoomId))
            return (false, "未加入房间");

        if (currentOwnerId != status.SelfPlayerId)
            return (false, "只有房主可以修改设置");

        var (ok, err) = await ClientNetworkFacade.Instance.UpdateRoomSettingsAsync(settings, ct);
        if (!ok && !string.IsNullOrEmpty(err))
        {
            view?.ShowMessage(err);
        }
        // 不在这里更新本地settings，等待服务器广播事件
        return (ok, err);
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

    /// <summary>网络：房间设置变更。</summary>
    public void OnRoomSettingsChanged(string roomId, MahjongSettings settings)
    {
        if (!string.Equals(currentRoomId, roomId, StringComparison.Ordinal))
            return;

        currentSettings = settings?.Clone() ?? MahjongSettings.CreateDefault();
        Debug.Log($"[LobbyCore] Room settings changed: {currentSettings}");
        RoomSettingsChanged?.Invoke(currentSettings);
    }

    /// <summary>网络：房间完整信息（加入房间时接收）。</summary>
    public void OnRoomInfo(RoomInfoEvt evt)
    {
        if (evt == null) return;

        currentRoomId = evt.RoomId ?? string.Empty;
        currentOwnerId = evt.OwnerId ?? string.Empty;
        currentSettings = MahjongSettings.FromJson(evt.Settings);

        // 更新玩家列表
        players.Clear();
        if (evt.Players != null)
        {
            foreach (var p in evt.Players)
            {
                var record = GetOrCreate(p.PlayerId);
                record.Seat = p.Seat;
                record.DisplayName = p.PlayerId;
                record.IsReady = p.IsReady;

                if (p.PlayerId == status.SelfPlayerId)
                {
                    isReady = p.IsReady;
                }
            }
        }

        Debug.Log($"[LobbyCore] Room info received: roomId={currentRoomId}, owner={currentOwnerId}, players={players.Count}");

        NotifyPlayersChanged();
        RoomSettingsChanged?.Invoke(currentSettings);
        RoomOwnerChanged?.Invoke(currentOwnerId);
    }

    /// <summary>网络：玩家离开房间。</summary>
    public void OnRoomLeft(string roomId, string playerId, string newOwnerId)
    {
        if (!string.Equals(currentRoomId, roomId, StringComparison.Ordinal))
            return;

        // 移除离开的玩家
        if (players.ContainsKey(playerId))
        {
            players.Remove(playerId);
            Debug.Log($"[LobbyCore] Player {playerId} left room {roomId}");
        }

        // 更新房主
        if (!string.IsNullOrEmpty(newOwnerId) && newOwnerId != currentOwnerId)
        {
            currentOwnerId = newOwnerId;
            Debug.Log($"[LobbyCore] New owner: {currentOwnerId}");
            RoomOwnerChanged?.Invoke(currentOwnerId);
        }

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
        {
            currentRoomId = string.Empty;
            currentOwnerId = string.Empty;
            currentSettings = MahjongSettings.CreateDefault();
        }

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
