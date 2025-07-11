using UnityEngine;
using System.Collections.Generic;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    void Awake()
    {
        Instance = this;
    }

    public void UpdateHand(List<string> hand)
    {
        Debug.Log("显示手牌：" + string.Join(",", hand));
    }

    public void UpdateRiver(List<string> tiles)
    {
        Debug.Log("弃牌区：" + string.Join(",", tiles));
    }
}
