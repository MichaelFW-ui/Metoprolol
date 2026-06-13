#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using System.Linq;
using Networking.Protocol;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 负责处理 Mjai 事件，将其同步到模型与 UI。
/// </summary>
public sealed class MatchMjaiPresenter
{
    public enum MatchState_ { WaitingForOtherPlayers, WaitingForSelfAction };

    private enum ClientActionWindowKind
    {
        None,
        Discard,
        Reaction
    }

    private sealed class ClientActionWindow
    {
        public static readonly ClientActionWindow None = new(
            ClientActionWindowKind.None,
            null,
            null,
            new List<ButtonActionOption>());

        private ClientActionWindow(
            ClientActionWindowKind kind,
            MjaiEvent triggerEvent,
            ActionCandidate cans,
            List<ButtonActionOption> options)
        {
            Kind = kind;
            TriggerEvent = triggerEvent;
            Cans = cans;
            Options = options ?? new List<ButtonActionOption>();
        }

        private ClientActionWindowKind Kind { get; }
        public MjaiEvent TriggerEvent { get; }
        public ActionCandidate Cans { get; }
        public List<ButtonActionOption> Options { get; }
        public string KindName => Kind.ToString();
        public bool HasPendingAction => Kind != ClientActionWindowKind.None && Cans != null;
        public bool IsDiscardWindow => Kind == ClientActionWindowKind.Discard;

        public static ClientActionWindow Create(MjaiEvent triggerEvent, ActionCandidate cans, List<ButtonActionOption> options)
        {
            if (triggerEvent == null || cans == null || !cans.CanAct)
            {
                return None;
            }

            var kind = cans.canDiscard
                ? ClientActionWindowKind.Discard
                : ClientActionWindowKind.Reaction;
            return new ClientActionWindow(kind, triggerEvent, cans, options);
        }

        public bool AllowsHandTileClick(bool inRiichiState, bool autoClick)
        {
            if (!IsDiscardWindow)
            {
                return false;
            }

            return !inRiichiState || autoClick;
        }

        public bool ShouldAutoTsumogiriAfterRiichi()
        {
            return IsDiscardWindow &&
                   Cans != null &&
                   Cans.canDiscard &&
                   !Cans.CanAgari &&
                   !Cans.CanKan &&
                   !Cans.canRyukyoku;
        }
    }

    private MatchState_ state = MatchState_.WaitingForOtherPlayers;
    private readonly ClientGameStatus status;
    private readonly PlayerState playerState;

    private static readonly System.Random RandomInstance = new System.Random();

    private PlayerTehaiUIView tehaiView;
    private PlayerTehaiTenpaiPresenter tenpaiPresenter;
    private TenpaiListView tenpaiListView;
    private ButtonPanelLayout buttonPanelLayout;
    private InfoButtonListView infoButtonListView;
    private TableView tableView;
    private TenpaiPanelView tenpaiPanelView;
    private SeisanPanelView seisanPanelView;
    private RoundDeltaPanelView deltaPanelView;
    private MatchSummaryPanelView summaryPanelView;

    private BoardHudRenderer boardHudView;

    private String roomId;
    private IReadOnlyDictionary<string, int> mapping;

    int lastClick = -1;

    Tile lastTsumo;

    int lastTsumoPlayerUIDomain = 1;

    List<ButtonActionOption> lastOptions;
    private ClientActionWindow actionWindow = ClientActionWindow.None;

    private readonly MatchRiichiContext riichiContext;
    private readonly MatchHandPresenter handPresenter;
    private readonly RyukyokuTenpaiContext ryukyokuContext;
    private readonly MatchRoundSettlementPresenter roundSettlementPresenter;

    private Action<MjaiEvent> sendAction;

    public MatchMjaiPresenter(ClientGameStatus gameStatus, PlayerState state)
    {
        status = gameStatus ?? throw new ArgumentNullException(nameof(gameStatus));
        playerState = state ?? throw new ArgumentNullException(nameof(state));

        riichiContext = new MatchRiichiContext();
        handPresenter = new MatchHandPresenter(playerState, riichiContext);
        ryukyokuContext = new RyukyokuTenpaiContext();
        roundSettlementPresenter = new MatchRoundSettlementPresenter();
        roundSettlementPresenter.SetLocalPlayerSeat(playerState.playerId);
    }

    private void UpdateSettlementPlayerNames()
    {
        if (mapping == null)
        {
            return;
        }

        // TODO CRITICAL:
        // 现在传入的是PlayerId，根本就不是name。将来需要实现昵称。
        foreach (var kvp in mapping)
        {
            int seat = kvp.Value;
            int uiSeat = (seat + 4 - playerState.playerId + 4) % 4;
            roundSettlementPresenter.SetPlayerName(uiSeat, kvp.Key);
        }

        UpdateSettlementPlayerRankings();
    }

    private void UpdateSettlementPlayerRankings()
    {
        if (roundSettlementPresenter == null)
        {
            return;
        }

        var rankByPlayer = playerState.rankingsAbs.rankByPlayer;
        if (rankByPlayer == null || rankByPlayer.Length < 4)
        {
            return;
        }

        int maxSeat = Mathf.Min(4, rankByPlayer.Length);
        for (int seat = 0; seat < maxSeat; seat++)
        {
            int uiSeat = (seat - playerState.playerId) % 4;
            if (uiSeat < 0)
            {
                uiSeat += 4;
            }

            roundSettlementPresenter.SetPlayerRanking(uiSeat, rankByPlayer[seat]);
        }
    }

    public void BindActionDispatcher(Action<MjaiEvent> dispatcher)
    {
        sendAction = dispatcher;
    }

    public void BindViews(PlayerTehaiUIView tehai,
                         PlayerTehaiTenpaiPresenter tenpai,
                         TenpaiListView tenpaiList,
                         ButtonPanelLayout buttonPanel,
                         InfoButtonListView infoButtons,
                         TableView table,
                         TenpaiPanelView tenpaiPanel,
                         SeisanPanelView seisanPanel,
                         RoundDeltaPanelView deltaPanel,
                         MatchSummaryPanelView summaryPanel)
    {
        tehaiView = tehai;
        tenpaiPresenter = tenpai;
        handPresenter.BindViews(tehaiView, tenpaiPresenter);
        tenpaiListView = tenpaiList;
        buttonPanelLayout = buttonPanel;
        infoButtonListView = infoButtons;
        tableView = table;
        tenpaiPanelView = tenpaiPanel;
        seisanPanelView = seisanPanel;
        deltaPanelView = deltaPanel;
        summaryPanelView = summaryPanel;

        if (tableView && !boardHudView)
        {
            boardHudView = tableView.BoardHud;
        }

        roundSettlementPresenter.BindViews(tableView, tenpaiPanelView, seisanPanelView, deltaPanelView, summaryPanelView);
        roundSettlementPresenter.SetCallbacks(OnSettlementFinished, OnGameTotallyEnded);
    }

    public void HandleMjaiBatch(MjaiBatchDto batch, IReadOnlyList<MjaiEvent> events = null)
    {
        if (batch == null) return;
        var count = events?.Count ?? batch.JsonEvents?.Count ?? 0;
        Debug.Log($"[MatchMjaiPresenter] Handle batch {count}");
        // TODO: 处理解析后的事件，更新 playerState 与 UI。

        if (events == null)
        {
            throw new InvalidOperationException("没有收到正确的events - 事件批次处理失败");
        }

        foreach (var mjaiEvent in events)
        {
            HandleMjaiEventPlayerState(mjaiEvent);
        }
    }

    public void HandleActionButton(ButtonType type, Tile[] tiles)
    {
        var payload = tiles ?? Array.Empty<Tile>();
        Debug.Log($"[MatchMjaiPresenter] 收到按钮 {type}，候选数量={payload.Length}");

        switch (type)
        {
            case ButtonType.Riichi:
                HandleRiichiButtonClicked();
                riichiContext.UIClickedRiichiButton = true;
                break;
            case ButtonType.Cancel:
                if (riichiContext.UIClickedRiichiButton)
                {
                    HandleCancelAfterRiichi();
                    riichiContext.UIClickedRiichiButton = false;
                }
                break;
            case ButtonType.Skip:
                HandleSkipAction();
                break;
            case ButtonType.Chi:
                HandleChiAction(payload);
                break;
            case ButtonType.Pon:
                HandlePonAction(payload);
                break;
            case ButtonType.Kan:
                HandleKanAction(payload);
                break;
            case ButtonType.Ron:
                HandleRonAction();
                break;
            case ButtonType.Tsumo:
                HandleTsumoAction();
                break;
            case ButtonType.Ryukyoku:
                HandleRyukyokuAction();
                break;
            default:
                Debug.LogWarning($"[MatchMjaiPresenter] 按钮 {type} 尚未实现具体逻辑。");
                break;
        }
    }

    private MjaiEvent TranslateToUISpace(MjaiEvent ev)
    {
        // 对任何类型的MjaiEvent，只要里面有actor和target，设为x，统一换算成(4 + x - playerState.playerId) % 4)
        if (ev == null)
            return null;

        var clone = MjaiEvent.Parse(JsonConvert.SerializeObject(ev));

        byte Rotate(byte seat)
        {
            return (byte)((seat + 4 - playerState.playerId) % 4);
        }

        switch (clone)
        {
            case DahaiEvent dahai:
                dahai.actor = Rotate(dahai.actor);
                break;
            case ChiEvent chi:
                chi.actor = Rotate(chi.actor);
                chi.target = Rotate(chi.target);
                break;
            case PonEvent pon:
                pon.actor = Rotate(pon.actor);
                pon.target = Rotate(pon.target);
                break;
            case DaiminkanEvent daiminkan:
                daiminkan.actor = Rotate(daiminkan.actor);
                daiminkan.target = Rotate(daiminkan.target);
                break;
            case KakanEvent kakan:
                kakan.actor = Rotate(kakan.actor);
                break;
            case AnkanEvent ankan:
                ankan.actor = Rotate(ankan.actor);
                break;
            case ReachEvent reach:
                reach.actor = Rotate(reach.actor);
                break;
            case ReachAcceptedEvent reachAccepted:
                reachAccepted.actor = Rotate(reachAccepted.actor);
                break;
            case TsumoEvent tsumo:
                tsumo.actor = Rotate(tsumo.actor);
                break;
            case HoraEvent hora:
                hora.actor = Rotate(hora.actor);
                hora.target = Rotate(hora.target);
                break;
            case RyukyokuEvent ryukyoku:
                if (ryukyoku.deltas != null && ryukyoku.deltas.Length == 4)
                {
                    var rotatedDeltas = new int[4];
                    for (int seat = 0; seat < ryukyoku.deltas.Length; seat++)
                    {
                        rotatedDeltas[Rotate((byte)seat)] = ryukyoku.deltas[seat];
                    }
                    ryukyoku.deltas = rotatedDeltas;
                }
                break;
            case RevealAllPlayerTehaiEvent reveal:
                if (reveal.tehais != null && reveal.tehais.Count > 0)
                {
                    var rotatedTehais = Enumerable.Repeat<List<string>>(null, 4).ToArray();
                    for (int seat = 0; seat < reveal.tehais.Count && seat < 4; seat++)
                    {
                        var uiSeat = Rotate((byte)seat);
                        rotatedTehais[uiSeat] = reveal.tehais[seat]?.ToList() ?? new List<string>();
                    }
                    reveal.tehais = rotatedTehais.Select(list => list ?? new List<string>()).ToList();
                }

                if (reveal.tsumoHais != null && reveal.tsumoHais.Count > 0)
                {
                    var rotatedTsumo = Enumerable.Repeat<string>(null, 4).ToArray();
                    for (int seat = 0; seat < reveal.tsumoHais.Count && seat < 4; seat++)
                    {
                        var uiSeat = Rotate((byte)seat);
                        rotatedTsumo[uiSeat] = reveal.tsumoHais[seat];
                    }
                    reveal.tsumoHais = rotatedTsumo.ToList();
                }
                break;
            case StartKyokuEvent startKyoku:
                startKyoku.oya = Rotate(startKyoku.oya);
                if (startKyoku.scores != null && startKyoku.scores.Length == 4)
                {
                    var rotatedScores = new int[startKyoku.scores.Length];
                    for (int seat = 0; seat < startKyoku.scores.Length; seat++)
                    {
                        var uiSeat = Rotate((byte)seat);
                        rotatedScores[uiSeat] = startKyoku.scores[seat];
                    }
                    startKyoku.scores = rotatedScores;
                }
                if (startKyoku.tehais != null && startKyoku.tehais.Count > 0)
                {
                    var rotatedTehais = Enumerable.Repeat<List<string>>(null, 4).ToArray();
                    for (int seat = 0; seat < startKyoku.tehais.Count && seat < 4; seat++)
                    {
                        var uiSeat = Rotate((byte)seat);
                        rotatedTehais[uiSeat] = startKyoku.tehais[seat]?.ToList() ?? new List<string>();
                    }
                    startKyoku.tehais = rotatedTehais.Select(list => list ?? new List<string>()).ToList();
                }
                break;
        }

        return clone;
    }
    private void HandleMjaiEventUI(MjaiEvent ev, MjaiEvent uiEvent = null)
    {
        var evui = uiEvent ?? TranslateToUISpace(ev);
        riichiContext.ProcessUiEvent(evui);
        HandleMjaiUIOnUI(evui);
        HandleMjaiUIOnTable(evui);
    }

    private void HandleMjaiUIOnTable(MjaiEvent evui)
    {
        switch (evui)
        {
            case DahaiEvent dahai:
                var tsumogiri = dahai.tsumogiri;
                var shouldriichi = riichiContext.GetShouldDiscardRiichiTile(dahai.actor);
                if (dahai.actor == 0)
                {
                    // tableView.SetTehai(dahai.actor, playerState.tehai - lastTsumo);
                    tableView.DahaiTehai(dahai.actor, lastClick, tsumogiri, shouldriichi, Tile.FromString(dahai.pai));
                }
                else
                {
                    var tileCount = tableView.GetPlayerTehaiView(dahai.actor).actualTileCount;
                    // 对手的手摸切是信息，但是手切哪一张不是信息。就随机化。
                    int unknownRandomized = RandomInstance.Next(0, tileCount);
                    tableView.DahaiTehai(dahai.actor, unknownRandomized, tsumogiri, shouldriichi, Tile.FromString(dahai.pai));
                }
                break;
            case ChiEvent chi:
                tableView.AddFuuro(chi.actor, FuuroChi.FromChiEvent(chi));
                break;
            case PonEvent pon:
                tableView.AddFuuro(pon.actor, FuuroPon.FromPonEvent(pon));
                break;
            case DaiminkanEvent daiminkan:
                tableView.AddFuuro(daiminkan.actor, FuuroKan.FromDaiminkanEvent(daiminkan));
                break;
            case KakanEvent kakan:

                tableView.AddFuuro(kakan.actor, FuuroKan.FromKakanEvent(kakan, tableView.GetPonFrom(kakan.actor, Tile.FromString(kakan.pai))));
                break;
            case AnkanEvent ankan:
                tableView.AddFuuro(ankan.actor, FuuroAnkan.FromAnkanEvent(ankan));
                break;
            case ReachEvent reach:
                break;
            case ReachAcceptedEvent reachAccepted:
                // 应该放一根立直棒。还没做

                //总之先加上场供
                boardHudView.IncreaseKyotaku();
                break;
            case TsumoEvent tsumo:
                boardHudView.DecreaseRemain();
                if (playerState.atRinshan)
                {
                    Table.YamaDrawOneTileFromRinnshan();
                }
                else
                {
                    Table.YamaDrawOneTile();
                }
                if (tsumo.actor == 0)
                {
                    tableView.TsumoTile(tsumo.actor, (playerState.tehai - Tile.FromString(tsumo.pai)).GetTiles(), Tile.FromString(tsumo.pai));
                }
                else
                {
                    tableView.TsumoTile(tsumo.actor,
                    Tehai.ConstructDumpTehai(tableView.GetPlayerTehaiView(tsumo.actor).actualTileCount).GetTiles(),
                    Tile.FromString("5z"));
                }
                lastTsumoPlayerUIDomain = tsumo.actor;
                break;
            case HoraEvent hora:
                var tehai = new Tehai(hora.tehai);
                var target = new Tile(hora.winningTile);
                if (hora.actor == hora.target)
                {
                    tableView.PlayerTsumoAgari(hora.actor, tehai, target);
                }
                else
                {
                    tableView.PlayerRonAgari(hora.actor, tehai);
                }
                break;
            case StartKyokuEvent startKyoku:
                tableView.ClearAllViews();
                int dice = RandomInstance.Next(2, 13);
                tableView.YamaDrawInitialTiles(dice);
                tableView.SetTehaiOnTable(0, new Tehai(startKyoku.tehais[0].Select(t => Tile.FromString(t))).GetTiles());
                tableView.RevealDoraIndicator(0, startKyoku.dora_marker);
                break;
            case RevealAllPlayerTehaiEvent reveal:
                UpdateRyukyokuContext(reveal);
                break;
            case EndKyokuEvent endKyoku:
                // 会导致牌河消失，手牌显示出来。
                // tableView.ClearAllViews();
                break;
            case RyukyokuEvent Ryukyoku:
                // HandleRevealAllPlayerTehaiOnTable();
                HandleRyukyokuOnTable(Ryukyoku);
                break;
        }
    }
    private void HandleMjaiUIOnUI(MjaiEvent evui)
    {
        switch (evui)
        {
            case DahaiEvent dahai:
                if (dahai.Actor() == 0)
                {
                    // 打牌动画被提前到点击的时候就播放了。
                    // tehaiView.DiscardAt(lastClick);
                    // tehaiView.ConformLast();
                }
                break;
            case ChiEvent chi:
                if (chi.Actor() == 0)
                {
                    tehaiView.FuuroAt(new List<Tile>(chi.consumed.Select(t => Tile.FromString(t))));
                    tehaiView.ConformLast();
                }
                break;
            case PonEvent pon:
                if (pon.actor == 0)
                {
                    tehaiView.FuuroAt(new List<Tile>(pon.consumed.Select(t => Tile.FromString(t))));
                    tehaiView.ConformLast();
                }
                break;
            case DaiminkanEvent daiminkan:
                if (daiminkan.actor == 0)
                {
                    tehaiView.FuuroAt(new List<Tile>(daiminkan.consumed.Select(t => Tile.FromString(t))));
                    tehaiView.ConformLast();
                }
                break;
            case KakanEvent kakan:
                if (kakan.actor == 0)
                {
                    tehaiView.FuuroAt(new List<Tile> { Tile.FromString(kakan.pai) });
                    tehaiView.ConformLast();
                }
                break;
            case AnkanEvent ankan:
                if (ankan.actor == 0)
                {
                    tehaiView.FuuroAt(new List<Tile>(ankan.consumed.Select(t => Tile.FromString(t))));
                    tehaiView.ConformLast();
                }
                break;
            case ReachEvent reach:
                break;
            case ReachAcceptedEvent reachAccepted:
                if (reachAccepted.Actor() == 0)
                {
                    // TODO
                    riichiContext.InRiichiState = true;
                    Debug.Log("Player into RIICHI STATE");
                }
                break;
            case TsumoEvent tsumo:
                if (tsumo.actor == 0)
                {
                    lastTsumo = Tile.FromString(tsumo.pai);
                    tehaiView.SetTsumoWithoutHand(tsumo.pai);
                }
                break;
            case HoraEvent hora:
                // Debug.LogWarning("暂时懒得实现·");
                // 在 MatchRoundSettlementPresenter中实现
                break;
            case StartKyokuEvent startKyoku:
                ryukyokuContext.Reset();
                handPresenter.ClearTenpaiInformation();
                tehaiView.gameObject.SetActive(true);
                tehaiView.InitialHandWithDrawAnim(startKyoku.tehais[0]);
                // TODO设置一大堆UI。
                // Table.RevealDoraIndicator(0, Tile.FromString(startKyoku.dora_marker));
                Table.BoardHud.SetRound(startKyoku.kyoku);
                Table.BoardHud.SetHonba(startKyoku.honba);
                Table.BoardHud.SetKyotaku(startKyoku.kyotaku);
                Table.BoardHud.SetScores(startKyoku.scores);
                Table.BoardHud.SetEastAt(startKyoku.oya);
                Table.BoardHud.SetJikaze(startKyoku.oya);
                Table.BoardHud.SetRemain(70);
                riichiContext.InRiichiState = false;
                break;
            case EndKyokuEvent endKyoku:
                // EndKyoku播放结束之后，需要返回一个NoneEvent告诉服务器可以开始下一局了。
                tehaiView.gameObject.SetActive(false);
                ryukyokuContext.Reset();
                break;
            case RyukyokuEvent Ryukyoku:
                Debug.LogWarning("流局界面还没做。忘了");
                break;
        }
    }

    // TODO 根本没写完。
    private void HandleUICans(ActionCandidate lastCans, MjaiEvent ev)
    {
        if (handPresenter.TryScheduleAfterAnimation(() =>
        {
            var follow = playerState?.lastCans ?? lastCans;
            HandleUICans(follow, ev);
        }))
        {
            return;
        }

        Debug.Log($"{lastCans}");
        var options = new List<ButtonActionOption>();
        var handOptions = handPresenter.BuildHandOptions(lastCans);
        if (handOptions != null && handOptions.Count > 0)
        {
            options.AddRange(handOptions);
        }

        if (lastCans.CanChi)
        {
            var option = new ButtonActionOption
            {
                type = ButtonType.Chi,
                candidateTiles = new List<List<Tile>>()
            };
            var tile = (ev as DahaiEvent).pai;
            if (lastCans.canChiLow)
            {
                var tile_ = new Tile(tile);
                var tile_1 = tile_.NextMaintainType();
                var tile_2 = tile_.NextMaintainType().NextMaintainType();
                option.candidateTiles.Add(new List<Tile> { tile_1, tile_2 });
            }
            if (lastCans.canChiMid)
            {
                var tile_ = new Tile(tile);
                var tile_1 = tile_.PrevMaintainType();
                var tile_2 = tile_.NextMaintainType();
                option.candidateTiles.Add(new List<Tile> { tile_1, tile_2 });
            }
            if (lastCans.canChiHigh)
            {
                var tile_ = new Tile(tile);
                var tile_1 = tile_.PrevMaintainType();
                var tile_2 = tile_.PrevMaintainType().PrevMaintainType();
                option.candidateTiles.Add(new List<Tile> { tile_1, tile_2 });
            }
            options.Add(option);
        }

        if (lastCans.canPon)
        {
            var option = new ButtonActionOption
            {
                type = ButtonType.Pon,
                candidateTiles = new List<List<Tile>>()
            };
            var tile = new Tile((ev as DahaiEvent).pai);
            if (!tile.IsJihai() && tile.Number == 5)
            {
                var aka = "0" + tile.Type;
                var nonAka = "5" + tile.Type;
                var akaCount = playerState.tehai.GetCertainTileCount(aka);
                var nonAkaCount = playerState.tehai.GetCertainTileCount(nonAka);

                if (akaCount >= 1 && nonAkaCount >= 1)
                {
                    option.candidateTiles.Add(new List<Tile> { aka, nonAka });
                }
                if (nonAkaCount >= 2)
                {
                    option.candidateTiles.Add(new List<Tile> { nonAka, nonAka });
                }
                if (akaCount >= 2)
                {
                    option.candidateTiles.Add(new List<Tile> { aka, aka });
                }

                options.Add(option);
            }
            else
            {
                option.candidateTiles.Add(new List<Tile> { tile, tile });
                options.Add(option);
            }
        }

        if (lastCans.CanKan)
        {
            if (ev is DahaiEvent dev && lastCans.canDaiminkan)
            {
                // Daiminkan Only
                var tile = new Tile((dev).pai);
                if (!tile.IsJihai() && tile.Number == 5)
                {
                    // 如果有了规则，就可以直接读取红宝牌的数量了，就不用这样子数数了！
                    // TODO
                    // 加入规则之后修改。
                    var aka = "0" + tile.Type;
                    var nonAka = "5" + tile.Type;
                    var akaCount = playerState.tehai.GetCertainTileCount(aka);
                    var nonAkaCount = playerState.tehai.GetCertainTileCount(nonAka);
                    var ls = new List<Tile>();
                    for (int i = 0; i < akaCount; ++i) { ls.Add(aka); }
                    for (int i = 0; i < nonAkaCount; ++i) { ls.Add(nonAka); }
                    ls.Add(tile);
                    var option = new ButtonActionOption
                    {
                        type = ButtonType.Kan,
                        candidateTiles = new List<List<Tile>> { ls }
                    };
                    options.Add(option);
                }
                else
                {
                    var option = new ButtonActionOption
                    {
                        type = ButtonType.Kan,
                        candidateTiles = new List<List<Tile>> { new List<Tile> { tile, tile, tile, tile } }
                    };
                    options.Add(option);
                }
            }
            else if (ev is TsumoEvent tev)
            {
                // Kakan or Ankan
                // 注意手牌数量，TsumoEvent结算之后，手牌中含有这张牌的。
                // 我刚发现playerstate里面有ankan/kakan candidates。写都写了就这样吧。而且我这个兼容多种宝牌配置。

                if (lastCans.canKakan)
                {
                    // Kakan
                    var tile = new Tile(tev.pai);
                    foreach (var pon in playerState.pons)
                    {
                        if (pon.CalledTile.Deaka() == tile.Deaka())
                        {
                            // DeepCopy not needed since Tile is readonly.
                            List<Tile> tiles = new List<Tile> { tile };
                            foreach (var t in pon.Tiles)
                            {
                                tiles.Add(t);
                            }
                            var option = new ButtonActionOption
                            {
                                type = ButtonType.Kan,
                                candidateTiles = new List<List<Tile>> { tiles }
                            };
                            options.Add(option);
                        }
                    }
                }

                if (lastCans.canAnkan)
                {
                    // Ankan
                    var counts = playerState.tehai.To34Counts();
                    var indices = counts.Select((value, index) => new { value, index })
                                .Where(x => x.value >= 4).Select(x => x.index).ToArray();
                    foreach (var ind in indices)
                    {
                        var code = Tile.From34Index(ind).ToString();
                        var option = new ButtonActionOption
                        {
                            type = ButtonType.Kan,
                            candidateTiles = new List<List<Tile>> { playerState.tehai.GetCertainTileListIncludingAka(code) }
                        };
                        options.Add(option);
                    }
                }
            }

        }
        if (lastCans.canRiichi)
        {

            var option = new ButtonActionOption
            {
                type = ButtonType.Riichi,
                candidateTiles = new List<List<Tile>>()
            };
            options.Add(option);
        }
        if (lastCans.canTsumoAgari)
        {
            var option = new ButtonActionOption
            {
                type = ButtonType.Tsumo,
                candidateTiles = new List<List<Tile>>()
            };
            options.Add(option);
        }

        if (lastCans.canRonAgari)
        {
            var option = new ButtonActionOption
            {
                type = ButtonType.Ron,
                candidateTiles = new List<List<Tile>>()
            };
            options.Add(option);
        }

        if (lastCans.canRyukyoku)
        {
            var option = new ButtonActionOption
            {
                type = ButtonType.Ryukyoku,
                candidateTiles = new List<List<Tile>>()
            };
            options.Add(option);
        }
        if (options.Count > 0)
        {
            var option = new ButtonActionOption
            {
                type = ButtonType.Skip,
                candidateTiles = new List<List<Tile>>()
            };
            options.Add(option);
        }

        lastOptions = options;
        actionWindow = ClientActionWindow.Create(ev, lastCans, options);
        buttonPanelLayout.SetActions(options);
        var debugSummary = string.Join(" | ", options.Select(option =>
            $"{option.type}:{(option.candidateTiles == null ? 0 : option.candidateTiles.Count)}组候选"));
        Debug.Log($"[MatchMjaiPresenter] 按钮选项：{debugSummary}");
        Debug.Log(
            $"[MatchMjaiPresenter] ActionWindow={actionWindow.KindName}, trigger={ev?.Type}, " +
            $"riichi={riichiContext.InRiichiState}, cans={lastCans}");
        HandleOptionsAfterRiichi(lastCans);
    }

    private void SimulateTsumogiri()
    {
        Debug.Log(
            $"[MatchMjaiPresenter] 准备自动摸切。window={actionWindow.KindName}, " +
            $"trigger={actionWindow.TriggerEvent?.Type}, riichi={riichiContext.InRiichiState}");
        riichiContext.ScheduleAutoTsumogiri(
            tableView,
            PerformTsumogiri,
            0.5f,
            "[MatchMjaiPresenter] 模拟摸切失败：未能定位到可打出的牌。",
            "[MatchMjaiPresenter] 模拟摸切失败：协程结束时未能定位到可打出的牌。"
        );
    }

    private bool PerformTsumogiri()
    {
        if (tehaiView == null)
        {
            Debug.LogWarning("[MatchMjaiPresenter] 自动摸切失败：tehaiView为空。");
            return false;
        }

        int ind = tehaiView.ActiveTileCount - 1;
        var images = tehaiView.GetTileImages();
        if (images == null || ind < 0 || ind >= images.Count)
        {
            Debug.LogWarning(
                $"[MatchMjaiPresenter] 自动摸切失败：索引非法。active={tehaiView.ActiveTileCount}, " +
                $"imageCount={images?.Count ?? -1}, index={ind}");
            return false;
        }

        var tileImage = images[ind];
        if (tileImage == null)
        {
            Debug.LogWarning("[MatchMjaiPresenter] 自动摸切失败：最后一张牌的TileImage为空。");
            return false;
        }

        string code = tileImage.code;
        if (string.IsNullOrEmpty(code) && tileImage.tile != null)
        {
            code = tileImage.tile.ToString();
        }

        if (string.IsNullOrEmpty(code))
        {
            Debug.LogWarning("[MatchMjaiPresenter] 自动摸切失败：最后一张牌没有code。");
            return false;
        }

        Debug.Log($"[MatchMjaiPresenter] 执行自动摸切：{code}, index={ind}");
        ApplyHandTileClick(code, ind, true);
        return true;
    }

    private void HandleOptionsAfterRiichi(ActionCandidate lastCans)
    {
        if (lastCans == null || actionWindow.Cans != lastCans)
        {
            Debug.LogWarning("[MatchMjaiPresenter] 立直后自动摸切取消：lastCans与窗口不一致。");
            return;
        }

        if (!riichiContext.InRiichiState)
        {
            return;
        }

        if (!actionWindow.IsDiscardWindow)
        {
            Debug.Log("[MatchMjaiPresenter] 立直后自动摸切取消：当前不是切牌窗口。");
            return;
        }

        if (!actionWindow.ShouldAutoTsumogiriAfterRiichi())
        {
            Debug.Log("[MatchMjaiPresenter] 立直后存在和牌/杠/流局选择，停止自动摸切。");
            return;
        }

        SimulateTsumogiri();
    }

    private void HandleSkipAction()
    {
        if (riichiContext.InRiichiState)
        {
            if (actionWindow.TriggerEvent is TsumoEvent && playerState.lastCans.canDiscard)
            {
                SimulateTsumogiri();
            }
            else
            {
                DispatchAction(new NoneEvent());
            }
            return;
        }

        if (!actionWindow.HasPendingAction)
        {
            Debug.LogWarning("[MatchMjaiPresenter] 当前没有待处理的响应，忽略 Skip。");
            return;
        }

        DispatchAction(new NoneEvent());
    }

    private void HandleChiAction(Tile[] tiles)
    {
        if (!actionWindow.HasPendingAction)
        {
            Debug.LogWarning("[MatchMjaiPresenter] 吃牌操作缺少上下文事件。");
            return;
        }

        var (consumed, _) = ExtractHandTiles(tiles, 2);
        if (consumed.Count != 2)
        {
            Debug.LogWarning("[MatchMjaiPresenter] 吃牌缺少可用手牌。");
            return;
        }

        var paiTile = playerState.lastKawaTile;
        if (paiTile == null)
        {
            Debug.LogWarning("[MatchMjaiPresenter] 吃牌缺少牌河信息。");
            return;
        }

        var chiEvent = new ChiEvent
        {
            actor = playerState.playerId,
            target = playerState.lastCans.targetActor,
            pai = paiTile.ToString(),
            consumed = consumed
        };
        DispatchAction(chiEvent);
    }

    private void HandlePonAction(Tile[] tiles)
    {
        if (!actionWindow.HasPendingAction)
        {
            Debug.LogWarning("[MatchMjaiPresenter] 碰牌操作缺少上下文事件。");
            return;
        }

        var (consumed, _) = ExtractHandTiles(tiles, 2);
        if (consumed.Count != 2)
        {
            Debug.LogWarning("[MatchMjaiPresenter] 碰牌缺少可用手牌。");
            return;
        }

        var paiTile = playerState.lastKawaTile;
        if (paiTile == null)
        {
            Debug.LogWarning("[MatchMjaiPresenter] 碰牌缺少牌河信息。");
            return;
        }

        var ponEvent = new PonEvent
        {
            actor = playerState.playerId,
            target = playerState.lastCans.targetActor,
            pai = paiTile.ToString(),
            consumed = consumed
        };
        DispatchAction(ponEvent);
    }

    private void HandleKanAction(Tile[] tiles)
    {
        if (!actionWindow.HasPendingAction)
        {
            Debug.LogWarning("[MatchMjaiPresenter] 杠操作缺少上下文事件。");
            return;
        }

        if (tiles == null || tiles.Length == 0)
        {
            Debug.LogWarning("[MatchMjaiPresenter] 杠操作缺少候选牌。");
            return;
        }

        var candidateCodes = tiles.Where(t => t != null).Select(t => t.ToString()).ToList();

        if (actionWindow.TriggerEvent is DahaiEvent && playerState.lastCans.canDaiminkan)
        {
            if (TryBuildDaiminkanEvent(tiles, out var daiminkan))
            {
                DispatchAction(daiminkan);
                return;
            }
        }
        else if (actionWindow.TriggerEvent is TsumoEvent)
        {
            if (playerState.lastCans.canKakan && TryBuildKakanEvent(candidateCodes, out var kakan))
            {
                DispatchAction(kakan);
                return;
            }

            if (playerState.lastCans.canAnkan && TryBuildAnkanEvent(candidateCodes, out var ankan))
            {
                DispatchAction(ankan);
                return;
            }
        }

        Debug.LogWarning("[MatchMjaiPresenter] 未识别的杠操作。");
    }

    private bool TryBuildDaiminkanEvent(Tile[] candidateTiles, out DaiminkanEvent ev)
    {
        ev = null;
        var (consumed, _) = ExtractHandTiles(candidateTiles, 3);
        if (consumed.Count != 3)
        {
            return false;
        }

        var paiTile = playerState.lastKawaTile;
        if (paiTile == null)
        {
            return false;
        }

        ev = new DaiminkanEvent
        {
            actor = playerState.playerId,
            target = playerState.lastCans.targetActor,
            pai = paiTile.ToString(),
            consumed = consumed
        };
        return true;
    }

    private bool TryBuildKakanEvent(List<string> candidateCodes, out KakanEvent ev)
    {
        ev = null;
        if (!TryFindPonMatch(candidateCodes, out var ponCodes))
        {
            return false;
        }

        string paiCode = DetermineKakanPai(candidateCodes, ponCodes);
        if (string.IsNullOrEmpty(paiCode))
        {
            return false;
        }

        ev = new KakanEvent
        {
            actor = playerState.playerId,
            pai = paiCode,
            consumed = ponCodes
        };
        return true;
    }

    private bool TryBuildAnkanEvent(List<string> candidateCodes, out AnkanEvent ev)
    {
        ev = null;
        if (candidateCodes == null || candidateCodes.Count != 4)
        {
            return false;
        }

        var handCounts = BuildHandCounts();
        var consumed = new List<string>();
        foreach (var code in candidateCodes)
        {
            if (!handCounts.TryGetValue(code, out var remain) || remain <= 0)
            {
                return false;
            }
            handCounts[code] = remain - 1;
            consumed.Add(code);
        }

        ev = new AnkanEvent
        {
            actor = playerState.playerId,
            consumed = consumed
        };
        return true;
    }

    private void HandleRonAction()
    {
        if (!actionWindow.HasPendingAction)
        {
            Debug.LogWarning("[MatchMjaiPresenter] 荣和操作缺少上下文事件。");
            return;
        }

        var hora = new HoraEvent
        {
            actor = playerState.playerId,
            target = playerState.lastCans.targetActor,
            winningTile = playerState.lastKawaTile?.ToString()
        };
        DispatchAction(hora);
    }

    private void HandleTsumoAction()
    {
        if (!actionWindow.HasPendingAction)
        {
            Debug.LogWarning("[MatchMjaiPresenter] 自摸操作缺少上下文事件。");
            return;
        }

        var hora = new HoraEvent
        {
            actor = playerState.playerId,
            target = playerState.playerId,
            winningTile = playerState.lastSelfTsumo?.ToString()
        };
        DispatchAction(hora);
    }

    private void HandleRyukyokuAction()
    {
        if (!actionWindow.HasPendingAction)
        {
            Debug.LogWarning("[MatchMjaiPresenter] 流局宣告缺少上下文事件。");
            return;
        }

        if (!playerState.lastCans.canRyukyoku)
        {
            Debug.LogWarning("[MatchMjaiPresenter] 当前无法宣告流局九种九牌。");
            return;
        }

        DispatchAction(new RyukyokuEvent(RyukyokuEvent.RyukyokuType.NineTerminals));
    }

    private (List<string> consumed, int inHandCount) ExtractHandTiles(Tile[] tiles, int required)
    {
        var consumed = new List<string>();
        if (tiles == null || tiles.Length == 0 || required <= 0)
        {
            return (consumed, 0);
        }

        var counts = BuildHandCounts();
        int inHand = 0;

        foreach (var tile in tiles)
        {
            if (tile == null)
            {
                continue;
            }

            if (TryConsumeHandTile(counts, tile, out var consumedCode))
            {
                inHand++;
                if (consumed.Count < required)
                {
                    consumed.Add(consumedCode);
                }
            }
        }

        return (consumed, inHand);
    }

    private static bool TryConsumeHandTile(Dictionary<string, int> counts, Tile tile, out string consumedCode)
    {
        consumedCode = null;
        if (counts == null || tile == null)
        {
            return false;
        }

        var code = tile.ToString();
        if (TryConsumeExactTile(counts, code))
        {
            consumedCode = code;
            return true;
        }

        if (tile.CanAka() && !tile.IsRed)
        {
            var akaCode = $"0{tile.Type}";
            if (TryConsumeExactTile(counts, akaCode))
            {
                consumedCode = akaCode;
                return true;
            }
        }

        return false;
    }

    private static bool TryConsumeExactTile(Dictionary<string, int> counts, string code)
    {
        if (string.IsNullOrEmpty(code))
        {
            return false;
        }

        if (!counts.TryGetValue(code, out var remain) || remain <= 0)
        {
            return false;
        }

        counts[code] = remain - 1;
        return true;
    }

    private Dictionary<string, int> BuildHandCounts()
    {
        var counts = new Dictionary<string, int>();
        if (playerState?.tehai == null)
        {
            return counts;
        }

        foreach (var tile in playerState.tehai.GetTiles())
        {
            var code = tile.ToString();
            if (counts.TryGetValue(code, out var value))
            {
                counts[code] = value + 1;
            }
            else
            {
                counts[code] = 1;
            }
        }

        return counts;
    }

    private void DispatchAction(MjaiEvent action)
    {
        if (action == null)
        {
            return;
        }

        sendAction?.Invoke(action);
        actionWindow = ClientActionWindow.None;
    }

    private bool TryFindPonMatch(List<string> candidateCodes, out List<string> ponCodes)
    {
        ponCodes = null;
        if (candidateCodes == null || candidateCodes.Count == 0 || playerState?.pons == null)
        {
            return false;
        }

        foreach (var pon in playerState.pons)
        {
            var codes = pon.Tiles.Select(t => t.ToString()).ToList();
            if (IsMultisetSubset(candidateCodes, codes))
            {
                ponCodes = codes;
                return true;
            }
        }

        return false;
    }

    private string DetermineKakanPai(List<string> candidateCodes, List<string> ponCodes)
    {
        var remaining = BuildCountMap(candidateCodes);
        foreach (var code in ponCodes)
        {
            if (!remaining.TryGetValue(code, out var count) || count <= 0)
            {
                return playerState.lastSelfTsumo?.ToString();
            }
            remaining[code] = count - 1;
        }

        foreach (var kv in remaining)
        {
            if (kv.Value > 0)
            {
                return kv.Key;
            }
        }

        return playerState.lastSelfTsumo?.ToString();
    }

    private bool IsMultisetSubset(IReadOnlyList<string> source, IReadOnlyList<string> subset)
    {
        var counts = BuildCountMap(source);
        foreach (var code in subset)
        {
            if (!counts.TryGetValue(code, out var value) || value <= 0)
            {
                return false;
            }
            counts[code] = value - 1;
        }
        return true;
    }

    private Dictionary<string, int> BuildCountMap(IEnumerable<string> codes)
    {
        var map = new Dictionary<string, int>();
        if (codes == null)
        {
            return map;
        }

        foreach (var code in codes)
        {
            if (string.IsNullOrEmpty(code))
            {
                continue;
            }

            if (map.TryGetValue(code, out var value))
            {
                map[code] = value + 1;
            }
            else
            {
                map[code] = 1;
            }
        }

        return map;
    }

    private void UpdateRyukyokuContext(RevealAllPlayerTehaiEvent reveal)
    {
        if (reveal == null)
        {
            return;
        }

        ryukyokuContext.Reset();
        for (int seat = 0; seat < 4; seat++)
        {
            var handCodes = reveal.tehais != null && seat < reveal.tehais.Count
                ? reveal.tehais[seat]
                : null;
            string tsumoCode = reveal.tsumoHais != null && seat < reveal.tsumoHais.Count
                ? reveal.tsumoHais[seat]
                : null;
            ryukyokuContext.UpdateSeat(seat, handCodes, tsumoCode);
        }
    }

    private void HandleRyukyokuOnTable(RyukyokuEvent Ryukyoku)
    {
        if (tableView == null)
        {
            return;
        }
        switch (Ryukyoku.TypeReason)
        {
            case RyukyokuEvent.RyukyokuType.ExhaustiveDraw:
                for (int seat = 0; seat < 4; seat++)
                {
                    var baseTehai = ryukyokuContext.GetTehaiClone(seat);
                    var tsumoTile = ryukyokuContext.GetTsumoTile(seat);
                    var displayTehai = baseTehai;
                    if (tsumoTile != null)
                    {
                        displayTehai = baseTehai + tsumoTile;
                    }
                    bool layForward = IsTenpaiByRyukyokuDelta(Ryukyoku, seat) || ryukyokuContext.ShouldLayForward(seat);
                    tableView.PlayerRyukyoku(seat, displayTehai, layForward);

                }
                break;
            case RyukyokuEvent.RyukyokuType.NineTerminals:
                {
                    var baseTehai = ryukyokuContext.GetTehaiClone(lastTsumoPlayerUIDomain);
                    var tsumoTile = ryukyokuContext.GetTsumoTile(lastTsumoPlayerUIDomain);
                    var displayTehai = baseTehai + tsumoTile;
                    tableView.PlayerRyukyoku(lastTsumoPlayerUIDomain, displayTehai, true);
                    break;
                }
            default:
                for (int seat = 0; seat < 4; seat++)
                {
                    var baseTehai = ryukyokuContext.GetTehaiClone(seat);
                    var tsumoTile = ryukyokuContext.GetTsumoTile(seat);
                    var displayTehai = baseTehai;
                    if (tsumoTile != null)
                    {
                        displayTehai = baseTehai + tsumoTile;
                    }
                    tableView.PlayerRyukyoku(seat, displayTehai, false);
                }
                break;
        }
    }

    private static bool IsTenpaiByRyukyokuDelta(RyukyokuEvent ryukyoku, int seat)
    {
        return ryukyoku?.deltas != null &&
               seat >= 0 &&
               seat < ryukyoku.deltas.Length &&
               ryukyoku.deltas[seat] > 0;
    }

    public void HandleCancelAfterRiichi()
    {
        if (!handPresenter.TryHandleCancelAfterRiichi())
        {
            return;
        }

        buttonPanelLayout.RiichiConsiderationCanceled(lastOptions);
    }

    public void HandleRiichiButtonClicked()
    {
        handPresenter.HandleRiichiButtonClicked();
        buttonPanelLayout.ShouldConsiderRiichi();
    }

    private void HandleMjaiEventPlayerState(MjaiEvent ev)
    {
        // 先进行Update，更新了lastCans，才能进行UI的逻辑。
        // 但是Update需要时间，这个时间用来放动画。
        playerState.Update(ev);
        UpdateSettlementPlayerRankings();
        var uiEvent = TranslateToUISpace(ev);
        roundSettlementPresenter.HandleMjaiEvent(ev, uiEvent);
        HandleMjaiEventUI(ev, uiEvent);
        if (riichiContext.TryConsumePendingDahai(d => sendAction?.Invoke(d)))
        {
            // 预期行为。不更新UI。
            return;
        }
        var lastCans = playerState.lastCans;
        if (lastCans.CanAct)
        {
            HandleUICans(lastCans, ev);
            Debug.Log($"现在riichi state是：{riichiContext.InRiichiState}");
        }
        else
        {
            actionWindow = ClientActionWindow.None;
            buttonPanelLayout.SetActions(new List<ButtonActionOption>());
        }
    }

    public void HandleGameStarted(string roomId, string gameId, IReadOnlyDictionary<string, int> playerMap)
    {
        Debug.Log($"[MatchMjaiPresenter] Game started room={roomId} game={gameId}. 各玩家需要发送Noneevent启动循环。");
        // TODO: 初始化模型 / UI 状态。
        this.roomId = roomId;
        this.mapping = playerMap;
        actionWindow = ClientActionWindow.None;
        playerState.playerId = (byte)playerMap[status.SelfPlayerId];
        roundSettlementPresenter.SetLocalPlayerSeat(playerState.playerId);
        UpdateSettlementPlayerNames();

        boardHudView.SetEastLoc(90.0f * ((4 - playerState.playerId) % 4));
        ryukyokuContext.Reset();
    }

    public void OnSettlementFinished()
    {
        Debug.Log("[MatchMjaiPresenter] 小局结算完成，发送 NoneEvent");
        DispatchAction(new NoneEvent());
    }

    public void OnGameTotallyEnded()
    {
        Debug.Log("[MatchMjaiPresenter] 全场总结确认完成");
    }

    public void ApplyHandTileClick(string tileCode, int orderIndex, bool autoClick=false)
    {
        if (!actionWindow.AllowsHandTileClick(riichiContext.InRiichiState, autoClick))
        {
            Debug.LogWarning(
                $"[MatchMjaiPresenter] 当前窗口不允许手牌点击。window={actionWindow.KindName}, " +
                $"riichi={riichiContext.InRiichiState}, auto={autoClick}");
            return;
        }

        lastClick = orderIndex;
        if (string.IsNullOrWhiteSpace(tileCode) || tehaiView == null)
            return;

        Tile discardTile;
        try
        {
            discardTile = new Tile(tileCode);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[MatchMjaiPresenter] 无法解析手牌码 {tileCode}: {ex.Message}");
            return;
        }

        var activeCount = tehaiView.ActiveTileCount;
        bool isLastTile = activeCount > 0 && orderIndex == activeCount - 1;
        bool isTsumogiri = tehaiView.CurrentState == TehaiUIViewState.HasTsumo && isLastTile;


        if (!riichiContext.UIClickedRiichiButton)
        {
            handPresenter.ClearTenpaiInformation();
            tehaiView.DiscardAt(orderIndex);
            tehaiView.ConformLast();
            var dahaiEvent = new DahaiEvent
            {
                actor = playerState.playerId,
                pai = discardTile.ToString(),
                tsumogiri = isTsumogiri
            };

            sendAction?.Invoke(dahaiEvent);
        }
        else
        {
            handPresenter.ClearTenpaiInformation();
            tehaiView.DiscardAt(orderIndex);
            tehaiView.ConformLast();
            var riichiEvent = new ReachEvent
            {
                actor = playerState.playerId,
            };

            var dahaiEvent = new DahaiEvent
            {
                actor = playerState.playerId,
                pai = discardTile.ToString(),
                tsumogiri = isTsumogiri
            };

            // ??如何同时发送两个事件？
            riichiContext.StashPendingDahai(dahaiEvent);
            sendAction?.Invoke(riichiEvent);
            riichiContext.UIClickedRiichiButton = false;
        }

    }

    public PlayerState Model => playerState;
    public PlayerTehaiUIView TehaiView => tehaiView;
    public PlayerTehaiTenpaiPresenter TenpaiPresenter => tenpaiPresenter;
    public TenpaiListView TenpaiList => tenpaiListView;
    public ButtonPanelLayout ButtonPanel => buttonPanelLayout;
    public InfoButtonListView InfoButtons => infoButtonListView;
    public TableView Table => tableView;
    public bool IsHandAnimationDone => tehaiView == null || tehaiView.IsAnimationDone;
    public string CurrentRoomId => roomId;
}
#endif
