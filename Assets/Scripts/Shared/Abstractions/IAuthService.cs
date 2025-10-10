using System;
using System.Threading;
using System.Threading.Tasks;
using Networking.Protocol;

public interface IAuthService
{
    Task<(bool ok, string err)> RegisterAsync(string username, string passwordPlain, CancellationToken ct = default);
    Task<(bool ok, string err)>    LoginAsync   (string username, string passwordPlain, CancellationToken ct = default);
    
    // Presenter方法
    void BindView(ILoginView view);
    Task OnLoginClicked();
    Task OnRegisterClicked();
    void OnInputChanged();

    void SetPlayerId(string playerId);
}

