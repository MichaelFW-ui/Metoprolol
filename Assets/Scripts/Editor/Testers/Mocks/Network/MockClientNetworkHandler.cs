#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Networking.Protocol;
using UnityEngine;
public sealed class MockClientNetworkHandler : IClientNetworkHandler
{
    public MockClientNetworkHandler()
    {
        Auth = new MockAuthService();
        Lobby = new MockLobbyService();
        Match = new MockMatchService();
    }

    public MockAuthService Auth { get; }
    public MockLobbyService Lobby { get; }
    public MockMatchService Match { get; }

    public IAuthService GetAuth() => Auth;
    public ILobbyService GetLobby() => Lobby;
    public IMatchService GetMatch() => Match;

    public void OnMjaiBatchReceived(MjaiBatchDto batch) => Match.OnMjaiBatchReceived(batch);
    public void OnSyncTimerReceived(float timerLeft) { }
    public void OnHeartbeatReceived(long timestamp) { }
    public void OnPlayerStatusReceived(PlayerStatusDto status) { }
    public void OnGameStarted(string roomId, string gameId, IReadOnlyDictionary<string, int> playerInGameIds)
        => Match.OnGameStarted(roomId, gameId, playerInGameIds);
    public async Task OnTransportDisconnected() { }
}

public sealed class MockAuthService : IAuthService
{
    public void BindView(ILoginView view) { }
    public Task OnLoginClicked() => Task.CompletedTask;
    public Task OnRegisterClicked() => Task.CompletedTask;
    public void OnInputChanged() { }

    public Task<(bool ok, string err)> LoginAsync(string username, string passwordPlain, CancellationToken ct = default)
        => Task.FromResult((true, string.Empty));

    public Task<(bool ok, string err)> RegisterAsync(string username, string passwordPlain, CancellationToken ct = default)
        => Task.FromResult((true, string.Empty));

    public void SetPlayerId(string playerId)
    {
        throw new NotImplementedException();
    }

}

public sealed class MockLobbyService : ILobbyService
{
    private readonly List<LobbyPlayerInfo> players = new();
    private string currentRoomId = string.Empty;
    public bool IsReady => false;
    public string CurrentOwnerId { get; }
    public MahjongSettings CurrentSettings { get; }

    public Task<(bool ok, string err)> UpdateRoomSettingsAsync(MahjongSettings settings, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public IReadOnlyList<LobbyPlayerInfo> CurrentPlayers => players.AsReadOnly();

    public string CurrentRoomId => currentRoomId;

    public event Action<IReadOnlyList<LobbyPlayerInfo>> LobbyPlayersChanged;
    public event Action<MahjongSettings> RoomSettingsChanged;
    public event Action<string> RoomOwnerChanged;

    public void BindView(ILobbyView view) { }
    public Task<(bool ok, string err)> CreateRoomAsync(string roomName = null, MahjongSettings settings = null, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public Task<(bool ok, string err)> CreateRoomAsync(string roomName = null, string settings = "{}", CancellationToken ct = default)
        => Task.FromResult((true, string.Empty));

    public Task<(bool ok, string err)> JoinRoomAsync(string roomId, CancellationToken ct = default)
    {
        currentRoomId = roomId ?? string.Empty;
        return Task.FromResult((true, string.Empty));
    }

    public Task<(bool ok, string err)> LeaveRoomAsync(string roomId = null, CancellationToken ct = default)
    {
        currentRoomId = string.Empty;
        return Task.FromResult((true, string.Empty));
    }

    public Task<(bool ok, string err)> SetReadyAsync(bool ready, CancellationToken ct = default)
        => Task.FromResult((true, string.Empty));

    public void OnRoomJoined(string roomId, string playerId, int seat)
    {
        players.RemoveAll(p => p.PlayerId == playerId);
        players.Add(new LobbyPlayerInfo(playerId, playerId, false, seat));
        LobbyPlayersChanged?.Invoke(players.AsReadOnly());
        LastJoined = (roomId, playerId, seat);
        currentRoomId = roomId ?? string.Empty;
    }

    public void OnRoomReady(string roomId, string playerId, bool ready)
    {
        LastReady = (roomId, playerId, ready);
    }

    public void OnGameStarted(string roomId, string gameId)
    {
        LastGameStarted = (roomId, gameId);
    }

    public void OnRoomSettingsChanged(string roomId, MahjongSettings settings)
    {
        throw new NotImplementedException();
    }

    public void OnRoomInfo(RoomInfoEvt evt)
    {
        throw new NotImplementedException();
    }

    public void OnRoomLeft(string roomId, string playerId, string newOwnerId)
    {
        throw new NotImplementedException();
    }

    public (string roomId, string playerId, int seat)? LastJoined { get; private set; }
    public (string roomId, string playerId, bool ready)? LastReady { get; private set; }
    public (string roomId, string gameId)? LastGameStarted { get; private set; }
}

public sealed class MockMatchService : IMatchService
{
    public void BindView(IInGameView view) { }
    public void OnHandTileClicked(string code, int orderIndex) { }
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

        LastButtonAction = (type, snapshot);
    }
    public void OnMjaiBatchReceived(MjaiBatchDto batch) { LastBatch = batch; }
    public Task<(bool ok, string err)> DiceRequest(CancellationToken ct = default)
        => Task.FromResult((true, string.Empty));

    public void OnGameStarted(string roomId, string gameId, IReadOnlyDictionary<string, int> playerInGameIds)
    {
        LastGameStarted = (roomId, gameId, new Dictionary<string, int>(playerInGameIds));
    }

    public MjaiBatchDto LastBatch { get; private set; }
    public (string roomId, string gameId, Dictionary<string, int> mapping)? LastGameStarted { get; private set; }
    public (ButtonType type, Tile[] tiles)? LastButtonAction { get; private set; }
}
#endif