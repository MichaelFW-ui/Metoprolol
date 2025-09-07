using UnityEngine;
using UnityEngine.UI;
using TMPro;  // 如果你用 TextMeshPro

public class PressContinueController : MonoBehaviour
{
    [Header("UI References")]
    public GameObject pressAnyKeyPanel; // “Press Any Key” 界面
    public GameObject loginPanel;       // 登录界面

    private bool hasPressed = false;

    void Start()
    {
        pressAnyKeyPanel.SetActive(true);
        loginPanel.SetActive(false);
    }

    void Update()
    {
        if (!hasPressed && Input.anyKeyDown)
        {
            hasPressed = true;
            ShowLogin();
        }
    }

    void ShowLogin()
    {
        // 可以加个过渡动画，这里直接切换
        pressAnyKeyPanel.SetActive(false);
        loginPanel.SetActive(true);
    }
}
