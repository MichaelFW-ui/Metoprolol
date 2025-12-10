using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Networking.Protocol;

public interface ILobbyService
{
    /// <summary>当前玩家是否已准备</summary>
    bool IsReady { get; }

    /// <summary>当前房间房主ID</summary>
    string CurrentOwnerId { get; }

    /// <summary>当前房间设置</summary>
    MahjongSettings CurrentSettings { get; }

    /// <summary>订阅视图层，提供按钮回调与数据渲染</summary>
    void BindView(ILobbyView view);

    /// <summary>请求创建房间，成功后会自动 Join</summary>
    Task<(bool ok, string err)> CreateRoomAsync(string roomName = null, MahjongSettings settings = null, CancellationToken ct = default);

    /// <summary>请求加入房间</summary>
    Task<(bool ok, string err)> JoinRoomAsync(string roomId, CancellationToken ct = default);

    /// <summary>请求离开房间</summary>
    Task<(bool ok, string err)> LeaveRoomAsync(string roomId = null, CancellationToken ct = default);

    /// <summary>设置自己的准备状态</summary>
    Task<(bool ok, string err)> SetReadyAsync(bool ready, CancellationToken ct = default);

    /// <summary>更新房间设置（仅房主可调用）</summary>
    Task<(bool ok, string err)> UpdateRoomSettingsAsync(MahjongSettings settings, CancellationToken ct = default);

    /// <summary>最新房间玩家快照</summary>
    IReadOnlyList<LobbyPlayerInfo> CurrentPlayers { get; }

    /// <summary>当前所在房间ID（未在房间时为空字符串或 null）</summary>
    string CurrentRoomId { get; }

    /// <summary>玩家列表更新事件</summary>
    event Action<IReadOnlyList<LobbyPlayerInfo>> LobbyPlayersChanged;

    /// <summary>房间设置更新事件</summary>
    event Action<MahjongSettings> RoomSettingsChanged;

    /// <summary>房主变更事件</summary>
    event Action<string> RoomOwnerChanged;

    /// <summary>网络层推送：有人加入房间</summary>
    void OnRoomJoined(string roomId, string playerId, int seat);

    /// <summary>网络层推送：准备状态更新</summary>
    void OnRoomReady(string roomId, string playerId, bool ready);

    /// <summary>网络层推送：房间开始对局</summary>
    void OnGameStarted(string roomId, string gameId);

    /// <summary>网络层推送：房间设置变更</summary>
    void OnRoomSettingsChanged(string roomId, MahjongSettings settings);

    /// <summary>网络层推送：房间完整信息（加入房间时接收）</summary>
    void OnRoomInfo(RoomInfoEvt evt);

    /// <summary>网络层推送：玩家离开房间</summary>
    void OnRoomLeft(string roomId, string playerId, string newOwnerId);
}

public sealed class LobbyPlayerInfo
{
    public string PlayerId { get; }
    public string DisplayName { get; }
    public bool IsReady { get; }
    public int Seat { get; }

    public LobbyPlayerInfo(string playerId, string displayName, bool isReady, int seat)
    {
        PlayerId = playerId ?? string.Empty;
        DisplayName = displayName ?? playerId ?? string.Empty;
        IsReady = isReady;
        Seat = seat;
    }
}
