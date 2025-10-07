using TMPro;
using UnityEngine;

/// <summary>
/// 结算 UI 中展示单个役种与番数的行视图。
/// </summary>
public class YakuInfoOneLineView : MonoBehaviour
{
    [Header("役种名称文本")]
    [SerializeField] private TMP_Text yakuNameLabel;

    [Header("番数字符串")]
    [SerializeField] private TMP_Text hanValueLabel;

    [Header("番字字符串")]
    [SerializeField] private TMP_Text hanJiLabel;

    [Header("两种字体资源")]
    public TMP_FontAsset normalFont;
    public TMP_FontAsset YakumanFont;

    [Header("超出两位数字体缩放")]
    [SerializeField] private float compactScale = 0.8f;

    [SerializeField] private float normalScale = 1f;

    /// <summary>
    /// 设置役种名称与番数，自动调整字体缩放。
    /// </summary>
    public void SetData(string yakuName, int hanValue, bool isYakuman)
    {
        if (isYakuman)
        {
            SetDataYakuman(yakuName, hanValue);
        }
        else
        {
            SetDataNormal(yakuName, hanValue);
        }
    }
    private void SetDataYakuman(string yakuName, int hanValue)
    {
        if (yakuNameLabel)
        {
            yakuNameLabel.text = yakuName ?? string.Empty;
            yakuNameLabel.font = YakumanFont;
        }

        if (hanValueLabel)
        {
            hanValueLabel.text = hanValue.ToString();
            bool isCompact = hanValueLabel.text.Length >= 2;
            float scale = isCompact ? compactScale : normalScale;
            hanValueLabel.rectTransform.localScale = Vector3.one * scale;
        }
        if (hanJiLabel)
        {
            hanJiLabel.text = "倍";
        }

    }

    private void SetDataNormal(string yakuName, int hanValue)
    {
        if (yakuNameLabel)
        {
            yakuNameLabel.text = yakuName ?? string.Empty;
            yakuNameLabel.font = normalFont;
        }

        if (hanValueLabel)
        {
            hanValueLabel.text = hanValue.ToString();
            bool isCompact = hanValueLabel.text.Length >= 2;
            float scale = isCompact ? compactScale : normalScale;
            hanValueLabel.rectTransform.localScale = Vector3.one * scale;
        }
        if (hanJiLabel)
        {
            hanJiLabel.text = "番";
        }
    }
}
