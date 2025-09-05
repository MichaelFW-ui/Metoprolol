using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Threading;
using System.Threading.Tasks;
using Networking.Protocol;

public class LoginUIManager : MonoBehaviour
{
    [Header("输入框")]
    public TMP_InputField usernameInput;
    public TMP_InputField passwordInput;

    [Header("按钮")]
    public Button loginButton;
    public Button registerButton;

    [Header("提示文本（可选）")]
    public TMP_Text messageText; // 用于显示提示信息

    void Start()
    {
        // 注册按钮点击事件
        loginButton.onClick.AddListener(() =>
            MainThreadDispatcher.Post(async () =>
            {
                try
                {
                    await OnLoginClicked();
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }));
        registerButton.onClick.AddListener(() =>
            MainThreadDispatcher.Post(async () =>
            {
                try
                {
                    await OnRegisterClicked();
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }));

        // 输入时监听，动态控制按钮状态
        usernameInput.onValueChanged.AddListener(OnInputChanged);
        passwordInput.onValueChanged.AddListener(OnInputChanged);

        // 初始化状态
        OnInputChanged("");
    }


    private async Task OnLoginClicked()
    {
        string username = usernameInput.text.Trim();
        string password = passwordInput.text.Trim();

        if (ValidateInput(username, password))
        {
            Debug.Log($"尝试登录：{username} / {password}");
            messageText.text = "正在登录...";

            var api = ClientNetworkFacade.Instance.Api;
            var req = new LoginReq { Username = username, PasswordMD5 = password };
            try
            {
                var (ok, _, err) = await api.RequestAsync<LoginReq, PlayerProfileDto>(
                    RoutesDefs.Lobby.Login, req, TimeSpan.FromSeconds(5), CancellationToken.None);
                messageText.text = ok ? "登录成功" : err?.Msg;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                messageText.text = $"登录失败: {ex.Message}";
            }
        }
    }

    private async Task OnRegisterClicked()
    {
        string username = usernameInput.text.Trim();
        string password = passwordInput.text.Trim();

        if (ValidateInput(username, password))
        {
            Debug.Log($"尝试注册：{username} / {password}");
            messageText.text = "正在注册...";

            var api = ClientNetworkFacade.Instance.Api;
            var req = new RegisterReq { Username = username, PasswordMD5 = password };
            try
            {
                var (ok, _, err) = await api.RequestAsync<RegisterReq, PlayerProfileDto>(
                    RoutesDefs.Lobby.Register, req, TimeSpan.FromSeconds(5), CancellationToken.None);
                messageText.text = ok ? "注册成功" : err?.Msg;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                messageText.text = $"注册失败: {ex.Message}";
            }
        }
    }

    private bool ValidateInput(string username, string password)
    {
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            messageText.text = "用户名或密码不能为空！";
            return false;
        }
        return true;
    }

    private void OnInputChanged(string _)
    {
        // 输入为空时禁用按钮
        bool canClick = !string.IsNullOrEmpty(usernameInput.text.Trim()) &&
                        !string.IsNullOrEmpty(passwordInput.text.Trim());
        loginButton.interactable = canClick;
        registerButton.interactable = canClick;
    }
}
