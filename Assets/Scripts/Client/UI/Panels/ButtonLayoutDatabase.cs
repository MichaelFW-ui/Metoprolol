#if !UNITY_SERVER
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Placement  // 一对一：按钮 -> Anchor索引(0-based)
{
    public ButtonType type;
    [Range(0, 31)] public int anchorIndex;
}

[System.Serializable]
public class ButtonLayoutPreset
{
    // 只写这一份映射。匹配时集合=这份映射里出现过的按钮集合
    public List<Placement> map = new();
}

[CreateAssetMenu(fileName = "ButtonLayoutDatabase", menuName = "Mahjong/UI/Button Layout DB (Mapping)")]
public class ButtonLayoutDatabase : ScriptableObject
{
    public List<ButtonLayoutPreset> presets = new();
}
#endif
