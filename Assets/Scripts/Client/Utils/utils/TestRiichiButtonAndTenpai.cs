using System.Collections.Generic;
using UnityEngine;

#if !UNITY_SERVER
/// <summary>
/// 综合测试：Riichi 按钮触发听牌限制 + Tenpai 展示。
/// </summary>
public sealed class TestRiichiButtonAndTenpai : MonoBehaviour
{
    [Header("手牌视图组件")]
    [SerializeField] private PlayerTehaiUIView tehaiUIView;

    [Header("听牌展示组件")]
    [SerializeField] private PlayerTehaiTenpaiPresenter tenpaiPresenter;

    [Header("按钮面板组件")]
    [SerializeField] private ButtonPanelLayout buttonPanel;

    [Header("Riichi 后保留的按钮")]
    [SerializeField] private List<ButtonType> riichiButtons = new() { ButtonType.Cancel };

    private bool inRiichi;

    private void Start()
    {
        if (!tehaiUIView || !tenpaiPresenter || !buttonPanel)
        {
            Debug.LogWarning("TestRiichiButtonAndTenpai: 组件引用未配置完整");
            enabled = false;
            return;
        }

        tenpaiPresenter.SetTenpaiInformation(BuildTenpaiMapping(false));

        buttonPanel.OnActionInvoked.AddListener(HandlePanelAction);
        buttonPanel.SetActions(BuildInitialOptions());

        tehaiUIView.SetHand(new List<string>
        {
            "1m", "2m", "3m", "4m", "5m", "6m", "7m", "8m", "9m", "1s", "2s", "3s", "1z", "2z"
        }, true);
    }

    private void OnDisable()
    {
        if (buttonPanel != null)
            buttonPanel.OnActionInvoked.RemoveListener(HandlePanelAction);
    }

    private Dictionary<Tile, PlayerTehaiTenpaiPresenter.TenpaiInfo> BuildTenpaiMapping(bool afterRiichi)
    {
        var mapping = new Dictionary<Tile, PlayerTehaiTenpaiPresenter.TenpaiInfo>();

        var oneMan = new Tile("1m");
        var oneInfo = new PlayerTehaiTenpaiPresenter.TenpaiInfo
        {
            candidates = new List<TenpaiListView.TenpaiCandidate>
            {
                new TenpaiListView.TenpaiCandidate(new Tile("2m"), 3, true),
                new TenpaiListView.TenpaiCandidate(new Tile("3m"), 2, true),
                new TenpaiListView.TenpaiCandidate(new Tile("4m"), 1, true),
                new TenpaiListView.TenpaiCandidate(new Tile("5m"), 4, afterRiichi),
                new TenpaiListView.TenpaiCandidate(new Tile("6m"), 3, afterRiichi),
                new TenpaiListView.TenpaiCandidate(new Tile("7m"), 2, afterRiichi),
            },
            furiten = false
        };
        mapping[oneMan] = oneInfo;

        var threeMan = new Tile("3m");
        var threeInfo = new PlayerTehaiTenpaiPresenter.TenpaiInfo
        {
            candidates = new List<TenpaiListView.TenpaiCandidate>
            {
                new TenpaiListView.TenpaiCandidate(new Tile("2z"), 4, afterRiichi),
            },
            furiten = true
        };
        mapping[threeMan] = threeInfo;

        return mapping;
    }

    private List<ButtonActionOption> BuildInitialOptions()
    {
        return new List<ButtonActionOption>
        {
            new ButtonActionOption
            {
                type = ButtonType.Riichi,
                candidateTiles = new List<List<Tile>> { new List<Tile>() }
            },
            new ButtonActionOption
            {
                type = ButtonType.Chi,
                candidateTiles = new List<List<Tile>> { new List<Tile>() }
            },
            new ButtonActionOption
            {
                type = ButtonType.Pon,
                candidateTiles = new List<List<Tile>> { new List<Tile>() }
            },
            new ButtonActionOption
            {
                type = ButtonType.Skip,
                candidateTiles = new List<List<Tile>> { new List<Tile>() }
            }
        };
    }

    private List<ButtonActionOption> BuildRiichiOptions()
    {
        var list = new List<ButtonActionOption>();
        foreach (var type in riichiButtons)
        {
            list.Add(new ButtonActionOption
            {
                type = type,
                candidateTiles = new List<List<Tile>> { new List<Tile>() }
            });
        }
        return list;
    }

    private void HandlePanelAction(ButtonType type, Tile[] tiles)
    {
        Debug.Log($"[TestRiichiTenpai] 按钮 {type} 被触发");
        if (type == ButtonType.Riichi)
        {
            EnterRiichi();
        }
        else if (type == ButtonType.Cancel && inRiichi)
        {
            ExitRiichi();
        }
    }

    private void EnterRiichi()
    {
        if (inRiichi)
            return;

        tenpaiPresenter.SetTenpaiInformation(BuildTenpaiMapping(true));
        tenpaiPresenter.SetRiichi();
        inRiichi = true;

        buttonPanel.SetActions(BuildRiichiOptions());
    }

    private void ExitRiichi()
    {
        if (!inRiichi)
            return;

        inRiichi = false;
        tenpaiPresenter.SetTenpaiInformation(BuildTenpaiMapping(false));
        tenpaiPresenter.UnsetRiichi();
        buttonPanel.SetActions(BuildInitialOptions());
    }
}
#endif
