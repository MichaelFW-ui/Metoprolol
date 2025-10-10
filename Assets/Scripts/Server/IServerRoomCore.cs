using System.Collections.Generic;
using Networking.Protocol;

public sealed class RoomStartInfo
{
    public string RoomId { get; set; }
    public string GameId { get; set; }
    public Dictionary<string, int> PlayerInGameIds { get; set; }
}

public interface IServerRoomCore
{
    void OnPlayerActionCollectionCompleted(CollectionsCompletedArgs args);
    void DistributeGameReactions(string roomId, List<MjaiEvent> reactions);
    void OnMjaiAction(string playerId, MjaiEvent mjaiEvent, long expectedSeq, string roomId);
    MjaiBatchDto SyncMjai(string playerId, MjaiSyncReq req);
    void OnSyncTimerReceived(string playerId, float timerLeft);
    void OnHeartbeatReceived(string playerId, long timestamp);
    void PlayerDisconnect(string playerId);
    string CreateRoom(string ownerPlayerId);
    bool JoinRoom(string playerId, string roomId);
    void LeaveRoom(string playerId);
    string GetRoomIdForPlayer(string playerId);
    bool IsMemberOfRoom(string playerId, string roomId);
    List<string> GetRoomMembers(string roomId);
    int GetSeatInRoom(string playerId, string roomId);
    List<string> GetReadyPlayers(string roomId);
    bool SetPlayerReady(string playerId, bool isReady);
    int GetCurSeq(string roomId);
}
