using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Threading.Tasks;

public class LoginUIScreen : MonoBehaviour, ILoginView
{
    [Header("输入框")]
    public TMP_InputField usernameInput;
    public TMP_InputField passwordInput;

    [Header("按钮")]
    public Button loginButton;
    public Button registerButton;

    [Header("提示文本（可选）")]
    public TMP_Text messageText; // 用于显示提示信息

    private IAuthService authService;

    public string Username => usernameInput.text;
    public string Password => passwordInput.text;

    public void SetMessage(string message)
    {
        if (messageText != null) messageText.text = message;
    }

    public void SetLoginInteractable(bool interactable)
    {
        if (loginButton != null) loginButton.interactable = interactable;
    }

    public void SetRegisterInteractable(bool interactable)
    {
        if (registerButton != null) registerButton.interactable = interactable;
    }

    public void SetAuthService(IAuthService authService)
    {
        this.authService = authService;
        authService.BindView(this);
        
        loginButton.onClick.AddListener(() =>
            MainThreadDispatcher.Post(async () =>
            {
                try
                {
                    await authService.OnLoginClicked();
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
                    await authService.OnRegisterClicked();
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }));
        usernameInput.onValueChanged.AddListener(_ => authService.OnInputChanged());
        passwordInput.onValueChanged.AddListener(_ => authService.OnInputChanged());
        authService.OnInputChanged();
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
