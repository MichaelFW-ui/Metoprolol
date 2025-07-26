using UnityEngine;

/// <summary>
/// 场供（供托棒）管理器
/// </summary>
public class KyoutakuManager
{
    public int KyoutakuSticks { get; private set; } = 0; // 1000点棒的数量

    /// <summary>
    /// 增加一根场供棒
    /// </summary>
    public void AddStick()
    {
        KyoutakuSticks++;
        Debug.Log($"[场供] 场供增加一根，目前共 {KyoutakuSticks} 根1000棒");
    }

    /// <summary>
    /// 清空场供
    /// </summary>
    public void Clear()
    {
        KyoutakuSticks = 0;
    }

    /// <summary>
    /// 场供总点数
    /// </summary>
    public int GetTotalPoints() => KyoutakuSticks * 1000;
}
