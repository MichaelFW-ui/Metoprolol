using System.Collections.Generic;

public sealed class ServerAuthCore : IServerAuthCore
{
    private readonly ServerStoredInfo storedInfo = new();

    private readonly Dictionary<string, bool> _li = new();
    private readonly Dictionary<string, bool> _hu = new();
    private readonly Dictionary<string, bool> _ming = new();
    private readonly Dictionary<string, bool> _qie = new();

    public bool TryRegister(string playerId, string passwordMd5)
    {
        return storedInfo.TryRegister(playerId, passwordMd5, playerId);
    }

    public bool TryLogin(string playerId, string passwordMd5)
    {
        return storedInfo.TryLogin(playerId, passwordMd5, out _);
    }

    public void SetLi(string playerId, bool on) => _li[playerId] = on;
    public bool GetLi(string playerId) => _li.TryGetValue(playerId, out var v) && v;
    public void SetHu(string playerId, bool on) => _hu[playerId] = on;
    public bool GetHu(string playerId) => _hu.TryGetValue(playerId, out var v) && v;
    public void SetMing(string playerId, bool on) => _ming[playerId] = on;
    public bool GetMing(string playerId) => _ming.TryGetValue(playerId, out var v) && v;
    public void SetQie(string playerId, bool on) => _qie[playerId] = on;
    public bool GetQie(string playerId) => _qie.TryGetValue(playerId, out var v) && v;
}
