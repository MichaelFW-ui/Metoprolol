using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

#if !UNITY_SERVER
/// <summary>
/// 根据手牌 Hover 展示听牌列表。
/// </summary>
[RequireComponent(typeof(PlayerTehaiUIView))]
public sealed class PlayerTehaiTenpaiPresenter : MonoBehaviour
{
    [Serializable]
    public struct TenpaiInfo
    {
        public List<TenpaiListView.TenpaiCandidate> candidates;
        public bool isNoYaku;
        public bool furiten;
    }

    [Header("手牌视图")]
    [SerializeField] private PlayerTehaiUIView tehaiView;

    [Header("听牌列表视图")]
    [SerializeField] private TenpaiListView tenpaiListView;

    private readonly Dictionary<string, TenpaiInfo> infoByTileCode = new();
    private readonly List<ListenerRecord> listenerCache = new();
    private readonly Dictionary<TileInteractable, TileInteractable.InteractionState> riichiInteractableCache = new();
    private bool hasData;
    private bool riichiLocked;

    private void Awake()
    {
        if (!tehaiView)
            tehaiView = GetComponent<PlayerTehaiUIView>();

        if (tenpaiListView != null)
            tenpaiListView.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        BindHoverEvents();
    }

    private void OnDisable()
    {
        UnbindHoverEvents();
        HideTenpaiView();
        UnsetRiichi();
    }

    /// <summary>
    /// 设置听牌映射：key 为具体牌面（Tile）。
    /// </summary>
    public void SetTenpaiInformation(Dictionary<Tile, TenpaiInfo> mapping)
    {
        infoByTileCode.Clear();
        hasData = false;

        if (mapping != null)
        {
            foreach (var kv in mapping)
            {
                var tile = kv.Key;
                if (tile == null)
                    continue;

                string code = tile.ToString();
                if (string.IsNullOrEmpty(code))
                    continue;

                var info = kv.Value;
                var copy = new TenpaiInfo
                {
                    candidates = info.candidates != null
                        ? new List<TenpaiListView.TenpaiCandidate>(info.candidates)
                        : null,
                    isNoYaku = info.isNoYaku,
                    furiten = info.furiten
                };

                infoByTileCode[code] = copy;
            }
            hasData = infoByTileCode.Count > 0;
        }

        if (!hasData)
            HideTenpaiView();
    }

    /// <summary>
    /// 清理听牌映射并隐藏视图。
    /// </summary>
    public void ClearTenpaiInformation()
    {
        infoByTileCode.Clear();
        hasData = false;
        HideTenpaiView();
        UnsetRiichi();
    }

    private void BindHoverEvents()
    {
        UnbindHoverEvents();
        if (tehaiView == null)
            return;

        var tiles = tehaiView.GetTileImages();
        if (tiles == null)
            return;

        riichiInteractableCache.Clear();

        foreach (var tileImage in tiles)
        {
            if (!tileImage)
                continue;

            var interactable = tileImage.GetComponent<TileInteractable>();
            if (!interactable)
                continue;

            UnityAction<string> enter = _ => HandleHoverEnter(interactable);
            UnityAction<string> exit = _ => HandleHoverExit(interactable);

            interactable.onHoverEnterCode.RemoveListener(enter);
            interactable.onHoverExitCode.RemoveListener(exit);
            interactable.onHoverEnterCode.AddListener(enter);
            interactable.onHoverExitCode.AddListener(exit);

            listenerCache.Add(new ListenerRecord
            {
                interactable = interactable,
                enter = enter,
                exit = exit
            });
        }
    }

    private void UnbindHoverEvents()
    {
        if (listenerCache.Count == 0)
            return;

        foreach (var record in listenerCache)
        {
            if (record.interactable == null)
                continue;

            if (record.enter != null)
                record.interactable.onHoverEnterCode.RemoveListener(record.enter);
            if (record.exit != null)
                record.interactable.onHoverExitCode.RemoveListener(record.exit);
        }

        listenerCache.Clear();
    }

    private void HandleHoverEnter(TileInteractable interactable)
    {
        if (!hasData || tenpaiListView == null || interactable == null)
            return;

        int orderIndex = interactable.OrderIndex;
        if (orderIndex < 0)
        {
            HideTenpaiView();
            return;
        }

        string code = null;
        var tileImage = interactable.GetComponent<TileImage>();
        if (tileImage?.tile != null)
            code = tileImage.tile.ToString();

        if (string.IsNullOrEmpty(code) || !infoByTileCode.TryGetValue(code, out var info))
        {
            HideTenpaiView();
            return;
        }

        tenpaiListView.gameObject.SetActive(true);
        var candidates = info.candidates != null
            ? new List<TenpaiListView.TenpaiCandidate>(info.candidates)
            : new List<TenpaiListView.TenpaiCandidate>();
        tenpaiListView.SetData(candidates, info.isNoYaku, info.furiten);

        if (tehaiView != null)
            tehaiView.SetFuritenIndicatorVisible(info.furiten);
    }

    private void HandleHoverExit(TileInteractable interactable)
    {
        if (interactable == null)
            return;

        HideTenpaiView();
    }

    private void HideTenpaiView()
    {
        if (tenpaiListView == null)
            return;
        tenpaiListView.UpdateNoYaku(false);
        tenpaiListView.gameObject.SetActive(false);
        if (tehaiView != null)
            tehaiView.SetFuritenIndicatorVisible(false);
    }

    public void SetRiichi()
    {
        if (riichiLocked)
            UnsetRiichi();

        if (!hasData || tehaiView == null)
            return;

        var tiles = tehaiView.GetTileImages();
        if (tiles == null)
            return;

        var allowed = new HashSet<string>(infoByTileCode.Keys);
        riichiInteractableCache.Clear();

        foreach (var tileImage in tiles)
        {
            if (!tileImage)
                continue;

            var interactable = tileImage.GetComponent<TileInteractable>();
            if (!interactable)
                continue;

            string code = tileImage.tile != null ? tileImage.tile.ToString() : null;
            bool allowedToPlay = !string.IsNullOrEmpty(code) && allowed.Contains(code);

            riichiInteractableCache[interactable] = interactable.CurrentState;
            if (allowedToPlay)
            {
                interactable.SetFullyDisabled(false);
                interactable.SetHoverOnly(false);
                interactable.SetInteractable(true);
            }
            else
            {
                interactable.SetInteractable(false);
            }
        }

        riichiLocked = true;
        if (tehaiView != null)
            tehaiView.SetFuritenIndicatorVisible(false);
    }

    public void UnsetRiichi()
    {
        if (!riichiLocked)
            return;

        foreach (var kv in riichiInteractableCache)
        {
            var interactable = kv.Key;
            if (interactable == null)
                continue;

            switch (kv.Value)
            {
                case TileInteractable.InteractionState.Active:
                    interactable.SetFullyDisabled(false);
                    interactable.SetHoverOnly(false);
                    interactable.SetInteractable(true);
                    break;
                case TileInteractable.InteractionState.HoverOnly:
                    interactable.SetFullyDisabled(false);
                    interactable.SetInteractable(true);
                    interactable.SetHoverOnly(true);
                    break;
                case TileInteractable.InteractionState.Banned:
                    interactable.SetInteractable(false);
                    break;
                case TileInteractable.InteractionState.Disabled:
                    interactable.SetFullyDisabled(true);
                    break;
            }
        }

        riichiInteractableCache.Clear();
        riichiLocked = false;
        if (tehaiView != null)
            tehaiView.SetFuritenIndicatorVisible(false);
    }

    private struct ListenerRecord
    {
        public TileInteractable interactable;
        public UnityAction<string> enter;
        public UnityAction<string> exit;
    }
}
#endif
