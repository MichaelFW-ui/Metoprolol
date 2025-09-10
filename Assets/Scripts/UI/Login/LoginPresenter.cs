using System;
using System.Threading.Tasks;
using UnityEngine;

public class LoginPresenter
{
    private readonly IAuthService auth;
    private readonly ILoginView view;

    public LoginPresenter(IAuthService auth, ILoginView view)
    {
        this.auth = auth;
        this.view = view;
    }

    public async Task OnLoginClicked()
    {
        string username = view.Username.Trim();
        string password = view.Password.Trim();

        if (ValidateInput(username, password))
        {
            view.SetMessage("正在登录...");
            try
            {
                var (ok, err) = await auth.LoginAsync(username, password);
                if (ok)
                {
                    view.SetMessage("登录成功");
                    GameEvents.RaiseLoginSucceeded();
                }
                else
                {
                    view.SetMessage(err);
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                view.SetMessage($"登录失败: {ex.Message}");
            }
        }
    }

    public async Task OnRegisterClicked()
    {
        string username = view.Username.Trim();
        string password = view.Password.Trim();

        if (ValidateInput(username, password))
        {
            view.SetMessage("正在注册...");
            try
            {
                var (ok, err) = await auth.RegisterAsync(username, password);
                view.SetMessage(ok ? "注册成功" : err);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                view.SetMessage($"注册失败: {ex.Message}");
            }
        }
    }

    public void OnInputChanged()
    {
        bool canClick = !string.IsNullOrEmpty(view.Username.Trim()) &&
                        !string.IsNullOrEmpty(view.Password.Trim());
        view.SetLoginInteractable(canClick);
        view.SetRegisterInteractable(canClick);
    }

    private bool ValidateInput(string username, string password)
    {
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            view.SetMessage("用户名或密码不能为空！");
            return false;
        }
        return true;
    }
}
