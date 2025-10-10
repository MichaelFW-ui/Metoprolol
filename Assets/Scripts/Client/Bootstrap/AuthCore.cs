#if !UNITY_SERVER
using System;
using System.Threading;
using System.Threading.Tasks;
using Networking.Protocol;
using UnityEngine;
public sealed class AuthCore : IAuthService
{
    private ClientGameStatus _state;
    private ILoginView _view;

    // ===== 构造 / 绑定视图 =====
    public AuthCore(ClientGameStatus _s)
    {
        _state = _s;
    }


    public void BindView(ILoginView view)
    {
        _view = view;
    }

    public void SetPlayerId(string playerId)
    {
        _state.SetSelfPlayerId(playerId);
    }


    // ===== 网络请求 =====
    public async Task<(bool ok, string err)> RegisterAsync(string username, string passwordPlain, CancellationToken ct = default)
    {
        return await ClientNetworkFacade.Instance.RegisterAsync(username, passwordPlain, ct);
    }

    public async Task<(bool ok, string err)> LoginAsync(string username, string passwordPlain, CancellationToken ct = default)
    {
        return await ClientNetworkFacade.Instance.LoginAsync(username, passwordPlain, ct);
    }


    // ===== UI 事件处理 =====
    public async Task OnLoginClicked()
    {
        if (_view == null) return;

        string username = _view.Username.Trim();
        string password = _view.Password.Trim();

        if (ValidateInput(username, password))
        {
            _view.SetMessage("正在登录...");
            try
            {
                var (ok, err) = await LoginAsync(username, password);
                if (ok)
                {
                    _view.SetMessage("登录成功");
                    _state.SetSelfPlayerId(username);
                    GameEvents.RaiseLoginSucceeded();
                }
                else
                {
                    _view.SetMessage(err);
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                _view.SetMessage($"登录失败: {ex.Message}");
            }
        }
    }

    public async Task OnRegisterClicked()
    {
        if (_view == null) return;

        string username = _view.Username.Trim();
        string password = _view.Password.Trim();

        if (ValidateInput(username, password))
        {
            _view.SetMessage("正在注册...");
            try
            {
                var (ok, err) = await RegisterAsync(username, password);
                _view.SetMessage(ok ? "注册成功" : err);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                _view.SetMessage($"注册失败: {ex.Message}");
            }
        }
    }

    public void OnInputChanged()
    {
        if (_view == null) return;

        bool canClick = !string.IsNullOrEmpty(_view.Username.Trim()) &&
                        !string.IsNullOrEmpty(_view.Password.Trim());
        _view.SetLoginInteractable(canClick);
        _view.SetRegisterInteractable(canClick);
    }


    // ===== 辅助逻辑 =====
    private bool ValidateInput(string username, string password)
    {
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            _view?.SetMessage("用户名或密码不能为空！");
            return false;
        }
        return true;
    }
}
#endif