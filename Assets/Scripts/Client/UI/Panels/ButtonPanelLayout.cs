#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public enum ButtonType { Riichi, Ryukyoku, Cancel, Chi, Pon, Kan, Tsumo, Ron, Skip }

[Serializable]
public class ButtonEntry
{
    public ButtonType type;
    public GameObject buttonGO;

    [NonSerialized] private Button cachedButton;
    [NonSerialized] private bool hasCached;

    public Button ButtonComponent
    {
        get
        {
            if (!hasCached)
            {
                cachedButton = buttonGO ? buttonGO.GetComponent<Button>() : null;
                hasCached = true;
            }
            return cachedButton;
        }
    }
}

[Serializable]
public class ButtonActionOption
{
    public ButtonType type;
    public List<List<Tile>> candidateTiles = new();

    public bool HasMultipleCandidates => candidateTiles != null && candidateTiles.Count > 1;
}

[Serializable]
public sealed class ButtonActionEvent : UnityEvent<ButtonType, Tile[]> { }

public class ButtonPanelLayout : MonoBehaviour
{
    private enum PanelState
    {
        Hidden,
        Standard,
        CandidateSelection,
        RiichiWaiting
    }

    [Header("按显示顺序拖入所有 Anchor（index=0 是第一个）")]
    [SerializeField] private RectTransform[] anchors;

    [Header("登记场景中的按钮对象")]
    [SerializeField] private List<ButtonEntry> buttons = new();

    [Header("候选列表视图（用于需要二次确认的按钮）")]
    [SerializeField] private InfoButtonListView infoButtonListView;

    [Header("布局规则库（仅 Exact 匹配）")]
    [SerializeField] private ButtonLayoutDatabase layoutDB;

    [Header("没命中时的回退顺序（留空=按 available 的枚举顺序）")]
    [SerializeField] private List<ButtonType> fallbackOrder = new();

    [Header("按钮触发事件")]
    [SerializeField] private ButtonActionEvent onActionInvoked = new ButtonActionEvent();

    public ButtonActionEvent OnActionInvoked => onActionInvoked;

    private readonly Dictionary<ButtonType, ButtonEntry> buttonLookup = new();
    private readonly Dictionary<ButtonType, ButtonActionOption> actionOptions = new();
    private readonly List<ButtonType> actionOrder = new();
    private PanelState state = PanelState.Hidden;
    private ButtonType pendingMultiSelectType;
    private UnityAction<int, Tile[]> infoButtonHandler;
    private readonly Dictionary<ButtonType, UnityAction> buttonClickHandlers = new();

    private void Awake()
    {
        BuildLookup();
        infoButtonHandler = HandleCandidatePicked;

        foreach (var entry in buttons)
        {
            var button = entry?.ButtonComponent;
            if (!button) continue;
            ButtonType captured = entry.type;
            UnityAction handler = () => HandleButtonClick(captured);
            button.onClick.AddListener(handler);
            buttonClickHandlers[captured] = handler;
        }

        if (infoButtonListView != null)
        {
            infoButtonListView.gameObject.SetActive(false);
        }

        EnterHiddenState();
    }

    private void OnDestroy()
    {
        foreach (var entry in buttons)
        {
            if (entry == null) continue;
            var button = entry.ButtonComponent;
            if (!button) continue;
            if (buttonClickHandlers.TryGetValue(entry.type, out var handler) && handler != null)
            {
                button.onClick.RemoveListener(handler);
            }
        }

        if (infoButtonListView != null && infoButtonHandler != null)
        {
            infoButtonListView.OnInfoButtonClicked.RemoveListener(infoButtonHandler);
        }
    }

    /// <summary>
    /// 外部设置按钮行为与候选信息，驱动三种显示状态。
    /// </summary>
    public void SetActions(List<ButtonActionOption> options)
    {
        actionOptions.Clear();
        actionOrder.Clear();

        Debug.Log($"Get {options}");
        if (options != null)
        {
            foreach (var option in options)
            {
                if (option == null) continue;
                actionOptions[option.type] = option;
                if (!actionOrder.Contains(option.type))
                    actionOrder.Add(option.type);
            }
        }

        if (actionOptions.Count == 0)
        {
            EnterHiddenState();
            return;
        }

        EnterStandardState();
    }

    private void HandleButtonClick(ButtonType type)
    {
        if (state == PanelState.CandidateSelection)
        {
            if (type == ButtonType.Cancel)
            {
                EnterStandardState();
            }
            return;
        }

        if (!actionOptions.TryGetValue(type, out var option))
        {
            // 未配置的数据，直接广播空事件
            TriggerAndHide(type, Array.Empty<Tile>());
            return;
        }

        int candidateCount = option.candidateTiles?.Count ?? 0;
        if (candidateCount <= 1)
        {
            Tile[] payload = candidateCount == 1 && option.candidateTiles[0] != null
                ? ToTileArray(option.candidateTiles[0])
                : Array.Empty<Tile>();

            TriggerAndHide(type, payload);
        }
        else
        {
            ShowCandidateSelection(option);
        }
    }

    public void ShouldConsiderRiichi()
    {

        var results = new List<ButtonActionOption>();
        results.Add(new ButtonActionOption
        {
            type = ButtonType.Cancel,
            candidateTiles = new List<List<Tile>>()
        });
        SetActions(results);
        //  首先Enter了NormalState，然后这里手动改成RiichiWaiting.
        state = PanelState.RiichiWaiting;

    }
    public void RiichiConsiderationCanceled(List<ButtonActionOption> lastOptions)
    {
        SetActions(lastOptions);
    }

    private void ShowCandidateSelection(ButtonActionOption option)
    {
        if (infoButtonListView == null)
        {
            Debug.LogWarning("ButtonPanelLayout: InfoButtonListView 未配置，无法显示候选列表。");
            return;
        }

        if (anchors == null || anchors.Length == 0)
        {
            Debug.LogWarning("ButtonPanelLayout: anchors 未配置，无法切换至候选界面。");
            return;
        }

        pendingMultiSelectType = option.type;
        state = PanelState.CandidateSelection;

        HideAllButtons();

        int infoAnchorIndex = Mathf.Clamp(1, 0, anchors.Length - 1);
        Place(infoButtonListView.gameObject, anchors[infoAnchorIndex]);
        infoButtonListView.SetButtonGroups(option.candidateTiles ?? new List<List<Tile>>());
        infoButtonListView.OnInfoButtonClicked.RemoveListener(infoButtonHandler);
        infoButtonListView.OnInfoButtonClicked.AddListener(infoButtonHandler);

        var cancelEntry = GetEntry(ButtonType.Cancel);
        if (cancelEntry?.buttonGO != null)
        {
            int cancelAnchor = Mathf.Clamp(3, 0, anchors.Length - 1);
            Place(cancelEntry.buttonGO, anchors[cancelAnchor]);
        }
        else
        {
            Debug.LogWarning("ButtonPanelLayout: 未找到 Cancel 按钮，候选界面无法提供返回。");
        }
    }

    private void HandleCandidatePicked(int index, Tile[] tiles)
    {
        if (state != PanelState.CandidateSelection)
            return;

        TriggerAndHide(pendingMultiSelectType, tiles ?? Array.Empty<Tile>());
    }

    private void EnterHiddenState()
    {
        state = PanelState.Hidden;
        pendingMultiSelectType = default;

        HideAllButtons();
        HideInfoList();
    }

    private void EnterStandardState()
    {
        state = PanelState.Standard;
        pendingMultiSelectType = default;

        HideInfoList();

        var available = actionOrder.Where(HasButtonEntry).ToList();
        if (available.Count == 0)
        {
            EnterHiddenState();
            return;
        }

        if (anchors == null || anchors.Length == 0)
        {
            Debug.LogWarning("ButtonPanelLayout: anchors 未配置，无法布置常规按钮。");
            return;
        }

        ApplyLayout(available);
    }

    private void HideAllButtons()
    {
        foreach (var entry in buttons)
            if (entry?.buttonGO) entry.buttonGO.SetActive(false);
    }

    private void HideInfoList()
    {
        if (infoButtonListView == null)
            return;

        infoButtonListView.OnInfoButtonClicked.RemoveListener(infoButtonHandler);
        infoButtonListView.Clear();
        infoButtonListView.gameObject.SetActive(false);
    }

    private void TriggerAction(ButtonType type, Tile[] tiles)
    {
        onActionInvoked?.Invoke(type, tiles ?? Array.Empty<Tile>());
    }

    private void TriggerAndHide(ButtonType type, Tile[] tiles)
    {
        EnterHiddenState();
        TriggerAction(type, tiles);
    }

    private void BuildLookup()
    {
        buttonLookup.Clear();
        foreach (var entry in buttons)
        {
            if (entry == null) continue;
            buttonLookup[entry.type] = entry;
        }
    }

    private ButtonEntry GetEntry(ButtonType type)
    {
        buttonLookup.TryGetValue(type, out var entry);
        return entry;
    }

    private bool HasButtonEntry(ButtonType type) => GetEntry(type)?.buttonGO != null;

    private static Tile[] ToTileArray(List<Tile> source)
    {
        if (source == null || source.Count == 0)
            return Array.Empty<Tile>();
        var result = new Tile[source.Count];
        for (int i = 0; i < source.Count; i++)
            result[i] = source[i];
        return result;
    }

    private void ApplyLayout(IEnumerable<ButtonType> available)
    {
        var avail = new HashSet<ButtonType>(available);
        Debug.Log($"[Button Debug] avail count = {avail.Count}, values = {string.Join(", ", avail)}");

        foreach (var e in buttons)
            if (e?.buttonGO) e.buttonGO.SetActive(false);

        var preset = FindExactPreset(avail);

        if (preset != null)
        {
            foreach (var pl in preset.map)
            {
                if (!avail.Contains(pl.type)) continue;
                int ai = Mathf.Clamp(pl.anchorIndex, 0, anchors.Length - 1);

                var entry = GetEntry(pl.type);
                if (entry?.buttonGO == null) continue;

                Place(entry.buttonGO, anchors[ai]);
            }
        }
        else
        {
            IEnumerable<ButtonType> order = (fallbackOrder.Count > 0)
                ? fallbackOrder.Where(avail.Contains)
                : avail;

            int i = 0;
            foreach (var t in order)
            {
                if (i >= anchors.Length) break;
                var entry = GetEntry(t);
                if (entry?.buttonGO == null) continue;

                Place(entry.buttonGO, anchors[i]);
                i++;
            }
        }
    }

    private ButtonLayoutPreset FindExactPreset(HashSet<ButtonType> avail)
    {
        if (layoutDB == null || layoutDB.presets == null) return null;

        foreach (var p in layoutDB.presets)
        {
            if (p == null || p.map == null) continue;
            var set = new HashSet<ButtonType>(p.map.Select(m => m.type));
            if (set.SetEquals(avail)) return p;
        }
        return null;
    }

    private void Place(GameObject go, RectTransform anchor)
    {
        if (go == null || anchor == null)
            return;

        var rt = go.transform as RectTransform;
        go.SetActive(true);

        var anchorParent = anchor.parent as RectTransform;
        if (anchorParent != null && rt.parent != anchorParent)
        {
            rt.SetParent(anchorParent, worldPositionStays: false);
        }

        rt.position = anchor.position;
        rt.rotation = anchor.rotation;
        rt.SetSiblingIndex(anchor.GetSiblingIndex());

        Debug.Log($"[ButtonPanelLayout] 对齐 {go.name} → {anchor.name} (父级：{rt.parent?.name ?? "null"})");
    }
}
#endif
