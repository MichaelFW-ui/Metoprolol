public interface IServerGameCore
{
    IServerAuthCore Auth { get; }
    IServerRoomCore Room { get; }
}
