public interface IServerAuthCore
{
    bool TryRegister(string playerId, string passwordMd5);
    bool TryLogin(string playerId, string passwordMd5);
    void SetLi(string playerId, bool on);
    bool GetLi(string playerId);
    void SetHu(string playerId, bool on);
    bool GetHu(string playerId);
    void SetMing(string playerId, bool on);
    bool GetMing(string playerId);
    void SetQie(string playerId, bool on);
    bool GetQie(string playerId);
}
