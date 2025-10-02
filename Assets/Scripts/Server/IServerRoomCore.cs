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
    void OnCollectionCompleted(CollectionsCompletedArgs args);
    void DistributeGameReactions(string roomId, List<MjaiEvent> reactions);
    void OnMjaiAction(string playerId, MjaiEvent mjaiEvent, long expectedSeq, string roomId);
    MjaiBatchDto SyncMjai(string playerId, MjaiSyncReq req);
    void OnSyncTimerReceived(string playerId, float timerLeft);
    void OnHeartbeatReceived(string playerId, long timestamp);
    void HandlePlayerDisconnect(string playerId);
    string CreateRoom(string ownerPlayerId);
    bool JoinRoom(string playerId, string roomId);
    void LeaveRoom(string playerId);
    string GetRoomIdForPlayer(string playerId);
    bool IsMemberOfRoom(string playerId, string roomId);
    List<string> GetRoomMembers(string roomId);
    int GetSeatInRoom(string playerId, string roomId);
    List<string> GetReadyPlayers(string roomId);
    RoomStartInfo SetPlayerReady(string playerId, bool isReady);
    bool ValidateAndApplyAction(string playerId, string actionJson, out List<string> generatedEvents);
}
