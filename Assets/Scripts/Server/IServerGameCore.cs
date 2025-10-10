public interface IServerGameCore
{
    IServerAuthCore Auth { get; }
    IServerRoomCore Room { get; }

    // CLI游戏管理API
    string GetServerStatus();
    string GetPlayerInfo(string playerId);
    string GetRoomInfo(string roomId);
    string ListAllRooms();
    string ListAllPlayers();
    bool ForceDisconnectPlayer(string playerId);
    bool ForceCloseRoom(string roomId);

    // CLI Agent管理API
    bool RegisterAgent(string playerId);
    bool LoginAgent(string playerId);
    bool AgentCreateRoom(string playerId);
    bool AgentJoinRoom(string playerId, string roomId);
    bool AgentSendNoneEvent(string playerId);
}
