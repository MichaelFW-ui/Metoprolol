using System;
using System.Threading;
using System.Threading.Tasks;
using Networking.Protocol;
public sealed class AuthCore : IAuthService
{
    private readonly ClientGameStatus _state;

    public AuthCore(ClientGameStatus state) { _state = state; }

    public async Task<(bool ok, string err)> RegisterAsync(string username, string passwordPlain, CancellationToken ct = default)
    {
        var req = new RegisterReq { Username = username, PasswordMD5 = ToMD5(passwordPlain) };
        var api = ClientNetworkFacade.Instance.Api;

        var (ok, data, err) = await api.RequestAsync<RegisterReq, RegisterResp>(
            RoutesDefs.Lobby.Register, req, TimeSpan.FromSeconds(8), ct);

        if (!ok || data == null) return (false, err?.Msg ?? "网络错误");
        return (data.Ok, data.Msg);
    }

    public async Task<(bool ok, string err)> LoginAsync(string username, string passwordPlain, CancellationToken ct = default)
    {
        var req = new LoginReq { Username = username, PasswordMD5 = ToMD5(passwordPlain) };
        var api = ClientNetworkFacade.Instance.Api;

        var (ok, data, err) = await api.RequestAsync<LoginReq, LoginResp>(
            RoutesDefs.Lobby.Login, req, TimeSpan.FromSeconds(8), ct);

        if (!ok || data == null) return (false, err?.Msg ?? "网络错误");

        // if (data.ok) _state.MarkLoggedIn(); // 副作用：标记已登录
        return (data.ok, data.msg);
    }

    private static string ToMD5(string input)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;
            
        using var md5 = System.Security.Cryptography.MD5.Create();
        var inputBytes = System.Text.Encoding.UTF8.GetBytes(input);
        var hashBytes = md5.ComputeHash(inputBytes);
        
        var sb = new System.Text.StringBuilder();
        foreach (var b in hashBytes)
        {
            sb.Append(b.ToString("x2"));
        }
        return sb.ToString();
    }
}
