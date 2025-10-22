#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 展示小局流局后的听牌结果。
/// </summary>
public sealed class TenpaiPanelView : MonoBehaviour
{
    [Header("整体根节点（可选）")]
    [SerializeField] private GameObject root;

    [Header("各家听牌列表")]
    [SerializeField] private List<TenpaiListViewOnlyPais> tenpaiListViewsOnlyPais = new List<TenpaiListViewOnlyPais>(4);

    [Header("特殊提示图片（可选）")]
    [SerializeField] private Image specialReasonImage;

    [Header("确定按钮（可选）")]
    [SerializeField] private Button confirmButton;

    public event Action Confirmed;

    public bool HasConfirmButton => confirmButton != null;

    private void OnEnable()
    {
        if (confirmButton != null)
        {
            confirmButton.onClick.AddListener(HandleConfirmClicked);
        }
    }

    private void OnDisable()
    {
        if (confirmButton != null)
        {
            confirmButton.onClick.RemoveListener(HandleConfirmClicked);
        }
    }

    public void Show(Dictionary<int, List<Tile>> tenpaiMap)
    {
        if (root != null && !root.activeSelf)
        {
            root.SetActive(true);
        }

        gameObject.SetActive(true);
        ToggleSpecialIndicator(false);

        int count = tenpaiListViewsOnlyPais?.Count ?? 0;
        for (int seat = 0; seat < count; seat++)
        {
            var view = tenpaiListViewsOnlyPais[seat];
            if (!view)
            {
                continue;
            }

            if (tenpaiMap != null && tenpaiMap.TryGetValue(seat, out var tiles) && tiles != null && tiles.Count > 0)
            {
                view.gameObject.SetActive(true);
                view.SetData(tiles);
            }
            else
            {
                view.gameObject.SetActive(false);
            }
        }
    }

    public void Hide()
    {
        if (root != null)
        {
            root.SetActive(false);
        }
        else
        {
            gameObject.SetActive(false);
        }

        ToggleSpecialIndicator(false);
    }

    public void ShowSpecial(Sprite specialSprite)
    {
        if (root != null && !root.activeSelf)
        {
            root.SetActive(true);
        }

        gameObject.SetActive(true);

        int count = tenpaiListViewsOnlyPais?.Count ?? 0;
        for (int seat = 0; seat < count; seat++)
        {
            var view = tenpaiListViewsOnlyPais[seat];
            if (view)
            {
                view.gameObject.SetActive(false);
            }
        }

        if (specialReasonImage != null)
        {
            if (specialSprite != null)
            {
                specialReasonImage.sprite = specialSprite;
            }
            specialReasonImage.gameObject.SetActive(true);
        }
    }

    private void ToggleSpecialIndicator(bool visible)
    {
        if (specialReasonImage != null)
        {
            specialReasonImage.gameObject.SetActive(visible);
        }
    }

    public void TriggerConfirm()
    {
        HandleConfirmClicked();
    }

    private void HandleConfirmClicked()
    {
        Confirmed?.Invoke();
    }
}
#endif
