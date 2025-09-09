using System;
using System.Threading;
using System.Threading.Tasks;
using Networking.Protocol;
using UnityEngine;
public sealed class AuthCore : IAuthService
{
    private ClientGameStatus _state;

    public AuthCore(ClientGameStatus _s)
    {
        _state = _s;
    }


    public async Task<(bool ok, string err)> RegisterAsync(string username, string passwordPlain, CancellationToken ct = default)
    {
        var req = new RegisterReq { Username = username, PasswordMD5 = HashUtil.Md5(passwordPlain) };
        var api = ClientNetworkFacade.Instance.Api;

        var (ok, data, err) = await api.RequestAsync<RegisterReq, RegisterResp>(
            RoutesDefs.Lobby.Register, req, TimeSpan.FromSeconds(8), ct);

        if (!ok || data == null) return (false, err?.Msg ?? "网络错误");
        return (data.Ok, data.Msg);
    }

    public async Task<(bool ok, string err)> LoginAsync(string username, string passwordPlain, CancellationToken ct = default)
    {
        var req = new LoginReq { Username = username, PasswordMD5 = HashUtil.Md5(passwordPlain) };
        var api = ClientNetworkFacade.Instance.Api;

        var (ok, data, err) = await api.RequestAsync<LoginReq, LoginResp>(
            RoutesDefs.Lobby.Login, req, TimeSpan.FromSeconds(8), ct);

        if (!ok || data == null) return (false, err?.Msg ?? "网络错误");

        // if (data.Ok) _state.MarkLoggedIn(); // 副作用：标记已登录
        return (data.Ok, data.Msg);
    }


}
