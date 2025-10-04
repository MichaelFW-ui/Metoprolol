using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class AlphaHitForButton : MonoBehaviour
{
    [Range(0f, 1f)]
    public float alphaThreshold = 0.1f;

    void Awake()
    {
        var img = GetComponent<Image>();
        img.alphaHitTestMinimumThreshold = alphaThreshold; // 仅 alpha≥阈值 才命中
        img.raycastTarget = true; // 确保该图形参与射线
    }
}
