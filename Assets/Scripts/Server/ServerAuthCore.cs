using System.Collections.Generic;
using Networking.Protocol;

public sealed class ServerAuthCore : IServerAuthCore
{
    private readonly ServerStoredInfo storedInfo;

    public ServerAuthCore(ServerStoredInfo storedInfo)
    {
        this.storedInfo = storedInfo;
    }

    public bool TryRegister(string playerId, string passwordMd5)
    {
        return storedInfo.TryRegister(playerId, passwordMd5, playerId);
    }

    public bool TryLogin(string playerId, string passwordMd5)
    {
        return storedInfo.TryLogin(playerId, passwordMd5, out _);
    }

    public void SetToggle(string playerId, ToggleType type, bool on)
    {
        if (!storedInfo.Toggles.TryGetValue(playerId, out var dict))
        {
            dict = new Dictionary<ToggleType, bool>();
            storedInfo.Toggles[playerId] = dict;
        }
        dict[type] = on;
    }

    public bool GetToggle(string playerId, ToggleType type)
    {
        return storedInfo.Toggles.TryGetValue(playerId, out var dict) &&
               dict.TryGetValue(type, out var v) && v;
    }
}
