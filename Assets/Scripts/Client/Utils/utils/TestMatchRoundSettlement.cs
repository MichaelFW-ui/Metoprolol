#if !UNITY_SERVER
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 在编辑器内测试 MatchRoundSettlementPresenter 的独立流程。
/// 按键：
/// 1 - 流局展示（听牌 → 点数结算）
/// 2 - 和牌展示（和牌详情 → 点数结算）
/// 3 - 全场总结展示
/// </summary>
public sealed class TestMatchRoundSettlement : MonoBehaviour
{
    [Header("UI 引用")]
    [SerializeField] private TableView tableView;
    [SerializeField] private TenpaiPanelView tenpaiPanelView;
    [SerializeField] private SeisanPanelView seisanPanelView;
    [SerializeField] private RoundDeltaPanelView deltaPanelView;
    [SerializeField] private MatchSummaryPanelView summaryPanelView;

    [Header("是否自动推进所有阶段")]
    [SerializeField] private bool autoAdvance = true;

    private MatchRoundSettlementPresenter presenter;
    private Coroutine scenarioRoutine;

    private static readonly List<string> SampleMainHand = new List<string>
    {
        "1m","2m","3m","4m","5m","6m","7m","8m","9m","2p","2p","2p","0p"
    };

    private static readonly List<string> SampleFuuro = new List<string>
    {
        "2s","2s","2s",
    };

    private void Awake()
    {
        presenter = new MatchRoundSettlementPresenter();
        presenter.BindViews(tableView, tenpaiPanelView, seisanPanelView, deltaPanelView, summaryPanelView);
        presenter.SetLocalPlayerSeat(0);
        presenter.SetCallbacks(
            () => Debug.Log("[TestMatchRoundSettlement] Round settlement finished."),
            () => Debug.Log("[TestMatchRoundSettlement] Game summary confirmed."));
    }

    private void OnDestroy()
    {
        presenter?.Dispose();
        presenter = null;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            StartScenario(RunRyukyokuScenario());
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            StartScenario(RunHoraScenario());
        }
        else if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            StartScenario(RunSummaryScenario());
        }
    }

    private void StartScenario(IEnumerator routine)
    {
        if (presenter == null)
        {
            Debug.LogWarning("[TestMatchRoundSettlement] Presenter 未初始化。");
            return;
        }

        if (scenarioRoutine != null)
        {
            StopCoroutine(scenarioRoutine);
        }

        scenarioRoutine = StartCoroutine(routine);
    }

    private IEnumerator RunRyukyokuScenario()
    {
        Debug.Log("[TestMatchRoundSettlement] 开始流局测试。");
        ResetPanels();

        var start = BuildStartKyokuEvent();
        presenter.HandleMjaiEvent(start, start);

        var reveal = new RevealAllPlayerTehaiEvent
        {
            tehais = new List<List<string>>
            {
                new List<string> { "1m","2m","3m","7m","8m","9m","1p","1p","1p","5s","6s","7s","5z" },
                new List<string> { "2m","3m","4m","4m","5m","6m","3p","4p","5p","2s","3s","4s","1z" },
                new List<string> { "7m","8m","9m","5p","6p","7p","6s","7s","8s","3z","3z","3z","4z" },
                new List<string> { "1m","1m","1m","7p","8p","9p","2s","2s","2s","4z","5z","6z","6z" }
            },
            tsumoHais = new List<string> { null, null, null, null }
        };
        presenter.HandleMjaiEvent(reveal, reveal);

        var ryukyoku = new RyukyokuEvent(RyukyokuEvent.RyukyokuType.ExhaustiveDraw, new[] { 3000, -1000, -1000, -1000 });
        presenter.HandleMjaiEvent(ryukyoku, ryukyoku);

        yield return null;
        SimulateRyukyokuAnimations();

        presenter.HandleMjaiEvent(new EndKyokuEvent(), new EndKyokuEvent());
        yield return AdvancePanelsSequentially(expectTenpai: true, expectSeisan: false);
    }

    private IEnumerator RunHoraScenario()
    {
        Debug.Log("[TestMatchRoundSettlement] 开始和牌测试。");
        ResetPanels();

        var start = BuildStartKyokuEvent();
        presenter.HandleMjaiEvent(start, start);

        var hora = BuildSampleHoraEvent();
        presenter.HandleMjaiEvent(hora, hora);

        yield return null;
        SimulateHoraAnimation(hora);

        presenter.HandleMjaiEvent(new EndKyokuEvent(), new EndKyokuEvent());
        yield return AdvancePanelsSequentially(expectTenpai: false, expectSeisan: true);
    }

    private IEnumerator RunSummaryScenario()
    {
        Debug.Log("[TestMatchRoundSettlement] 开始总结测试。");
        ResetPanels();

        var start = BuildStartKyokuEvent();
        presenter.HandleMjaiEvent(start, start);

        yield return null;
        presenter.HandleMjaiEvent(new EndGameEvent(), new EndGameEvent());

        yield return new WaitForSeconds(0.1f);
        ConfirmSummaryPanel();
    }

    private IEnumerator AdvancePanelsSequentially(bool expectTenpai, bool expectSeisan)
    {
        yield return new WaitForSeconds(0.1f);

        if (expectTenpai)
        {
            ConfirmPanel(tenpaiPanelView);
            yield return new WaitForSeconds(0.1f);
        }

        if (expectSeisan)
        {
            ConfirmPanel(seisanPanelView);
            yield return new WaitForSeconds(0.1f);
        }

        ConfirmPanel(deltaPanelView);
        yield return new WaitForSeconds(0.2f);
    }

    private void ConfirmPanel(TenpaiPanelView panel)
    {
        if (panel == null || !panel.gameObject.activeInHierarchy)
        {
            return;
        }

        if (panel.HasConfirmButton)
        {
            panel.TriggerConfirm();
        }
        else
        {
            presenter.ProceedToNextPhase();
        }
    }

    private void ConfirmPanel(SeisanPanelView panel)
    {
        if (panel == null || !panel.gameObject.activeInHierarchy)
        {
            return;
        }

        if (panel.HasConfirmButton)
        {
            panel.TriggerConfirm();
        }
        else
        {
            presenter.ProceedToNextPhase();
        }
    }

    private void ConfirmPanel(RoundDeltaPanelView panel)
    {
        if (panel == null || !panel.gameObject.activeInHierarchy)
        {
            return;
        }

        if (panel.HasConfirmButton)
        {
            panel.TriggerConfirm();
        }
        else
        {
            presenter.ProceedToNextPhase();
        }
    }

    private void ConfirmSummaryPanel()
    {
        if (summaryPanelView == null || !summaryPanelView.gameObject.activeInHierarchy)
        {
            return;
        }

        if (summaryPanelView.HasConfirmButton)
        {
            summaryPanelView.TriggerConfirm();
        }
    }

    private StartKyokuEvent BuildStartKyokuEvent()
    {
        return new StartKyokuEvent
        {
            scores = new[] { 25000, 25000, 25000, 25000 },
            tehais = new List<List<string>>
            {
                new List<string>(SampleMainHand),
                new List<string>(SampleMainHand),
                new List<string>(SampleMainHand),
                new List<string>(SampleMainHand)
            },
            dora_marker = "3z",
            kyoku = 1,
            honba = 0,
            kyotaku = 0,
            oya = 0
        };
    }

    private HoraEvent BuildSampleHoraEvent()
    {
        var yakuResult = new AgariYakuAndDoraResult
        {
            IsMenzen = true,
            MenzenTsumo = true,
            Dora = 1,
            Han = 3,
            Fu = 40
        };

        return new HoraEvent
        {
            actor = 0,
            target = 0,
            deltas = new[] { 6000, -2000, -2000, -2000 },
            ura_markers = new List<string> { "4z" },
            yaku = yakuResult.Compress(),
            tehai = string.Join("", SampleMainHand.ToArray()),
            fuuro = string.Join("", SampleFuuro.ToArray()),
            winningTile = "0p"
        };
    }

    private void SimulateRyukyokuAnimations()
    {
        if (tableView == null)
        {
            // 没有 TableView，直接自然推进
            presenter.ProceedToNextPhase();
            presenter.ProceedToNextPhase();
            return;
        }

        for (int i = 0; i < 4; i++)
        {
            tableView.PlayerRyukyokuCompleted.Invoke(i);
        }
    }

    private void SimulateHoraAnimation(HoraEvent hora)
    {
        if (tableView == null)
        {
            presenter.ProceedToNextPhase();
            presenter.ProceedToNextPhase();
            return;
        }

        if (hora.actor == hora.target)
        {
            tableView.PlayerTsumoAgariCompleted.Invoke(hora.actor);
        }
        else
        {
            tableView.PlayerRonAgariCompleted.Invoke(hora.actor);
        }
    }

    private void ResetPanels()
    {
        tenpaiPanelView?.Hide();
        seisanPanelView?.Hide();
        deltaPanelView?.Hide();
        summaryPanelView?.Hide();
    }
}
#endif
