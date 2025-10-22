#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 负责驱动 TenpaiPanelView，展示流局后的听牌情况。
/// </summary>
public sealed class TenpaiPanelPresenter
{
    private TenpaiPanelView view;
    private Action onConfirmCallback;

    [Serializable]
    private struct SpecialReasonSprite
    {
        public RyukyokuEvent.RyukyokuType reason;
        public Sprite sprite;
    }

    [Header("特殊流局展示配置")]
    [SerializeField] private List<SpecialReasonSprite> specialReasonSprites = new List<SpecialReasonSprite>();

    public void BindView(TenpaiPanelView target)
    {
        if (view != null)
        {
            view.Confirmed -= HandleConfirmed;
        }

        view = target;
        onConfirmCallback = null;

        if (view != null)
        {
            view.Hide();
            view.Confirmed += HandleConfirmed;
        }
    }

    public void Hide()
    {
        view?.Hide();
        onConfirmCallback = null;
    }

    public bool Show(RoundSettlementContext context)
    {
        if (view == null || context == null)
        {
            return false;
        }

        var reason = context.Ryukyoku?.Raw?.TypeReason ?? RyukyokuEvent.RyukyokuType.None;

        if (TryGetSpecialSprite(reason, out var specialSprite))
        {
            view.ShowSpecial(specialSprite);
            return true;
        }

        var map = new Dictionary<int, List<Tile>>();
        for (int seat = 0; seat < 4; seat++)
        {
            var player = context.GetPlayer(seat);
            if (player == null)
            {
                continue;
            }

            if (!player.TenpaiWaitCodes.Any())
            {
                continue;
            }

            var tiles = player.TenpaiWaitCodes.Select(Tile.FromString).ToList();
            map[seat] = tiles;
        }

        view.Show(map);
        return true;
    }

    public void SetOnConfirmCallback(Action callback)
    {
        onConfirmCallback = callback;
    }

    public bool HasConfirmButton => view != null && view.HasConfirmButton;

    private void HandleConfirmed()
    {
        var callback = onConfirmCallback;
        onConfirmCallback = null;
        callback?.Invoke();
    }

    private bool TryGetSpecialSprite(RyukyokuEvent.RyukyokuType reason, out Sprite sprite)
    {
        sprite = null;
        if (reason == RyukyokuEvent.RyukyokuType.None || reason == RyukyokuEvent.RyukyokuType.ExhaustiveDraw)
        {
            return false;
        }

        foreach (var entry in specialReasonSprites)
        {
            if (entry.reason == reason)
            {
                sprite = entry.sprite;
                return true;
            }
        }

        return false;
    }
}
#endif
