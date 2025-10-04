// 放到你的入口脚本（如 Bootstrap）里
using UnityEngine;

public class FrameLimiter : MonoBehaviour
{
    [SerializeField] private int targetFps = 60;

    void Awake()
    {
        QualitySettings.vSyncCount = 0;                 // 先关 VSync
        Application.targetFrameRate = targetFps;        // 再设定帧率
    }

    void OnDestroy()
    {
        // 可选：恢复默认
        Application.targetFrameRate = -1;               // -1 = 系统默认
    }
}
