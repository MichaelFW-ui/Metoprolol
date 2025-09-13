using Networking.Protocol;

public interface IServerAuthCore
{
    bool TryRegister(string playerId, string passwordMd5);
    bool TryLogin(string playerId, string passwordMd5);
    void SetToggle(string playerId, ToggleType type, bool on);
    bool GetToggle(string playerId, ToggleType type);
}
