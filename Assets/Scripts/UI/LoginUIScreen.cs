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

    private LoginPresenter presenter;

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

    public void SetPresenter(LoginPresenter presenter)
    {
        this.presenter = presenter;
        loginButton.onClick.AddListener(() =>
            MainThreadDispatcher.Post(async () =>
            {
                try
                {
                    await presenter.OnLoginClicked();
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
                    await presenter.OnRegisterClicked();
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }));
        usernameInput.onValueChanged.AddListener(_ => presenter.OnInputChanged());
        passwordInput.onValueChanged.AddListener(_ => presenter.OnInputChanged());
        presenter.OnInputChanged();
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
