using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Newtonsoft.Json;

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
        loginButton.onClick.AddListener(OnLoginClicked);
        registerButton.onClick.AddListener(OnRegisterClicked);

        // 输入时监听，动态控制按钮状态
        usernameInput.onValueChanged.AddListener(OnInputChanged);
        passwordInput.onValueChanged.AddListener(OnInputChanged);

        // 初始化状态
        OnInputChanged("");
    }

    private void OnLoginClicked()
    {
        string username = usernameInput.text.Trim();
        string password = passwordInput.text.Trim();

        if (ValidateInput(username, password))
        {
            Debug.Log($"尝试登录：{username} / {password}");
            messageText.text = "正在登录...";

            var info = new PlayerLoginInfo
            {
                PlayerId = username,
                Password = password
            };

            var json = JsonConvert.SerializeObject(info);
            NetworkFacade.Instance.SendLobbyMessageToServer(username, json);
        }
    }

    private void OnRegisterClicked()
    {
        string username = usernameInput.text.Trim();
        string password = passwordInput.text.Trim();

        if (ValidateInput(username, password))
        {
            Debug.Log($"尝试注册：{username} / {password}");
            messageText.text = "正在注册...";

            var info = new PlayerRegisterInfo
            {
                PlayerId = username,
                Nickname = "NewPlayer",
                Password = password
            };

            var json = JsonConvert.SerializeObject(info);
            NetworkFacade.Instance.SendLobbyMessageToServer(username, json);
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
