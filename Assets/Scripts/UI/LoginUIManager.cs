using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Threading;
using System.Threading.Tasks;
using Networking.Protocol;
using Unity.VisualScripting;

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

    private IAuthService auth;
    void Start()
    {
        var clientGameCore = FindFirstObjectByType<ClientGameCore>();
        if (clientGameCore != null)
        {
            auth = clientGameCore.Auth;
        }
        else
        {
            Debug.LogError("ClientGameCore not found in scene!");
            // 可以选择禁用登录功能或使用备用方案
        }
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
            if (messageText != null) messageText.text = "正在登录...";

            try
            {
                var (ok, err) = await auth.LoginAsync(username, password);
                if (ok)
                {
                    if (messageText != null) messageText.text = "登录成功";
                    // 发事件：登录成功 -> GameCore 改状态
                    GameEvents.RaiseLoginSucceeded();
                }
                else
                {
                    if (messageText != null) messageText.text = err;
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                if (messageText != null) messageText.text = $"登录失败: {ex.Message}";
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
            if (messageText != null) messageText.text = "正在注册...";


            try
            {
                var (ok, err) = await auth.RegisterAsync(username, password);
                if (messageText != null) messageText.text = ok ? "注册成功" : err;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                if (messageText != null) messageText.text = $"注册失败: {ex.Message}";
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
        if (loginButton != null) loginButton.interactable = canClick;
        if (registerButton != null) registerButton.interactable = canClick;
    }

    public void Show()
    {
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
