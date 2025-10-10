#if !UNITY_SERVER
using System.Collections.Generic;
using Networking.Protocol;

public interface IClientNetworkHandler
{
    IAuthService GetAuth();
    ILobbyService GetLobby();
    IMatchService GetMatch();

    void OnMjaiBatchReceived(MjaiBatchDto batch);
    void OnSyncTimerReceived(float timerLeft);
    void OnHeartbeatReceived(long timestamp);
    void OnPlayerStatusReceived(PlayerStatusDto status);
    void OnGameStarted(string roomId, string gameId, IReadOnlyDictionary<string, int> playerInGameIds);
    System.Threading.Tasks.Task OnTransportDisconnected();
}

#endif