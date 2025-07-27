using UnityEngine;
using UnityEngine.UI;
using TMPro; // 如果用 TMP InputField

public class LoginUIManager : MonoBehaviour
{
    public GameObject panelInput;
    public Button loginButton;
    public Button registerButton;
    public Button confirmButton;
    public Button cancelButton;

    public TMP_InputField usernameInput;
    public TMP_InputField passwordInput;

    private bool isLoginMode = true; // true=登录模式，false=注册模式

    void Start()
    {
        panelInput.SetActive(false);

        loginButton.onClick.AddListener(() => ShowInputPanel(true));
        registerButton.onClick.AddListener(() => ShowInputPanel(false));
        confirmButton.onClick.AddListener(OnConfirmClicked);
        cancelButton.onClick.AddListener(() => panelInput.SetActive(false));
    }

    void ShowInputPanel(bool loginMode)
    {
        isLoginMode = loginMode;
        panelInput.SetActive(true);

        // 切换按钮文字
        confirmButton.GetComponentInChildren<TMP_Text>().text = loginMode ? "登录" : "注册";

        // 清空输入框
        usernameInput.text = "";
        passwordInput.text = "";
    }

    void OnConfirmClicked()
    {
        string username = usernameInput.text;
        string password = passwordInput.text;

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            Debug.LogWarning("用户名或密码为空！");
            return;
        }

        if (isLoginMode)
        {
            Debug.Log($"尝试登录：{username} / {password}");
            // TODO: 在这里调用登录逻辑
        }
        else
        {
            Debug.Log($"尝试注册：{username} / {password}");
            // TODO: 在这里调用注册逻辑
        }

        panelInput.SetActive(false);
    }
}
