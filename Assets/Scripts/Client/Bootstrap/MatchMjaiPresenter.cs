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

    private MatchState_ state = MatchState_.WaitingForOtherPlayers;
    private readonly ClientGameStatus status;
    private readonly PlayerState playerState;

    private PlayerTehaiUIView tehaiView;
    private PlayerTehaiTenpaiPresenter tenpaiPresenter;
    private TenpaiListView tenpaiListView;
    private ButtonPanelLayout buttonPanelLayout;
    private InfoButtonListView infoButtonListView;
    private TableView tableView;

    private BoardHudRenderer boardHudView;

    private String roomId;
    private IReadOnlyDictionary<string, int> mapping;

    int lastClick = -1;

    int lastTsumoPlayerUIDomain = 1;

    List<ButtonActionOption> lastOptions;

    private readonly MatchRiichiContext riichiContext;
    private readonly MatchHandPresenter handPresenter;
    private readonly RyukyokuTenpaiContext ryukyokuContext;

    private Action<MjaiEvent> sendAction;

    public MatchMjaiPresenter(ClientGameStatus gameStatus, PlayerState state)
    {
        status = gameStatus ?? throw new ArgumentNullException(nameof(gameStatus));
        playerState = state ?? throw new ArgumentNullException(nameof(state));

        riichiContext = new MatchRiichiContext();
        handPresenter = new MatchHandPresenter(playerState, riichiContext);
        ryukyokuContext = new RyukyokuTenpaiContext();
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
                         TableView table)
    {
        tehaiView = tehai;
        tenpaiPresenter = tenpai;
        handPresenter.BindViews(tehaiView, tenpaiPresenter);
        tenpaiListView = tenpaiList;
        buttonPanelLayout = buttonPanel;
        infoButtonListView = infoButtons;
        tableView = table;

        if (tableView != null && boardHudView == null)
        {
            boardHudView = tableView.BoardHud;
        }
    }

    public void HandleMjaiBatch(MjaiBatchDto batch, IReadOnlyList<MjaiEvent> events = null)
    {
        if (batch == null) return;
        var count = events?.Count ?? batch.JsonEvents?.Count ?? 0;
        Debug.Log($"[MatchMjaiPresenter] Handle batch {count}");
        // TODO: 处理解析后的事件，更新 playerState 与 UI。

        if (events == null)
        {
            return;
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
                if (riichiContext.InRiichiState)
                {
                    SimulateTsumogiri();
                }
                break;

            default:
                Debug.Log($"[MatchMjaiPresenter] 按钮 {type} 尚未实现具体逻辑。");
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
                break;
        }

        return clone;
    }
    private void HandleMjaiEventUI(MjaiEvent ev)
    {
        var evui = TranslateToUISpace(ev);
        if (evui is RevealAllPlayerTehaiEvent revealAllUi)
        {

        }
        riichiContext.ProcessUiEvent(evui);
        if (evui.Actor() == 0)
        {
            HandleMjaiUIOnUI(evui);
        }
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
                    tableView.DahaiTehai(dahai.actor, lastClick, tsumogiri, shouldriichi);
                else
                {
                    var tileCount = tableView.GetPlayerTehaiView(dahai.actor).actualTileCount;
                    // 对手的手摸切是信息，但是手切哪一张不是信息。就随机化。
                    System.Random rng = new System.Random();
                    int unknownRandomized = rng.Next(0, tileCount);
                    tableView.DahaiTehai(dahai.actor, unknownRandomized, tsumogiri, shouldriichi);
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
                break;
            case TsumoEvent tsumo:
                if (tsumo.actor == 0)
                {
                    tableView.TsumoTile(tsumo.actor, playerState.tehai - Tile.FromString(tsumo.pai), Tile.FromString(tsumo.pai));
                }
                else
                {
                    tableView.TsumoTile(tsumo.actor,
                    Tehai.ConstructDumpTehai(tableView.GetPlayerTehaiView(tsumo.actor).actualTileCount),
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
                System.Random rand = new System.Random();
                int dice = rand.Next(2, 13);
                tableView.YamaDrawInitialTiles(dice);
                tableView.SetTehai(0, new Tehai(startKyoku.tehais[0].Select(t => Tile.FromString(t))));
                tableView.RevealDoraIndicator(0, startKyoku.dora_marker);
                break;
            case RevealAllPlayerTehaiEvent reveal:
                UpdateRyukyokuContext(reveal);
                break;
            case EndKyokuEvent endKyoku:
                tableView.ClearAllViews();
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
                }
                break;
            case TsumoEvent tsumo:
                if (tsumo.actor == 0)
                {
                    tehaiView.SetTsumoWithoutHand(tsumo.pai);
                }
                break;
            case HoraEvent hora:
                Debug.LogWarning("暂时懒得实现·");
                break;
            case StartKyokuEvent startKyoku:
                ryukyokuContext.Reset();
                tehaiView.InitialHandWithDrawAnim(startKyoku.tehais[0]);
                // TODO设置一大堆UI。
                Table.RevealDoraIndicator(0, Tile.FromString(startKyoku.dora_marker));
                Table.BoardHud.SetRound(startKyoku.kyoku);
                Table.BoardHud.SetHonba(startKyoku.honba);
                Table.BoardHud.SetKyotaku(startKyoku.kyotaku);
                Table.BoardHud.SetScores(startKyoku.scores);
                Table.BoardHud.SetEastAt(startKyoku.oya);
                riichiContext.InRiichiState = false;
                break;
            case EndKyokuEvent endKyoku:
                // EndKyoku播放结束之后，需要返回一个NoneEvent告诉服务器可以开始下一局了。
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
            if (ev is DahaiEvent dev)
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
        buttonPanelLayout.SetActions(options);
    }

    private void SimulateTsumogiri()
    {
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
            return false;
        }

        int ind = tehaiView.ActiveTileCount - 1;
        var images = tehaiView.GetTileImages();
        if (images == null || ind < 0 || ind >= images.Count)
        {
            return false;
        }

        var tileImage = images[ind];
        if (tileImage == null)
        {
            return false;
        }

        string code = tileImage.code;
        if (string.IsNullOrEmpty(code) && tileImage.tile != null)
        {
            code = tileImage.tile.ToString();
        }

        if (string.IsNullOrEmpty(code))
        {
            return false;
        }

        ApplyHandTileClick(code, ind);
        return true;
    }

    private void HandleOptionsAfterRiichi()
    {
        if (lastOptions.Count == 0)
        {
            SimulateTsumogiri();
        }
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
                    bool layForward = ryukyokuContext.ShouldLayForward(seat);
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

    public void HandleCancelAfterRiichi()
    {
        if (!handPresenter.TryHandleCancelAfterRiichi())
        {
            return;
        }

        buttonPanelLayout?.SetActions(lastOptions);
    }

    public void HandleRiichiButtonClicked()
    {
        handPresenter.HandleRiichiButtonClicked();
    }

    private void HandleMjaiEventPlayerState(MjaiEvent ev)
    {
        // 先进行Update，更新了lastCans，才能进行UI的逻辑。
        // 但是Update需要时间，这个时间用来放动画。
        playerState.Update(ev);
        HandleMjaiEventUI(ev);
        if (riichiContext.TryConsumePendingDahai(d => sendAction?.Invoke(d)))
        {
            return;
        }
        var lastCans = playerState.lastCans;
        if (lastCans.CanAct)
        {
            HandleUICans(lastCans, ev);
            if (riichiContext.InRiichiState)
            {
                // 这里决定是否自动打出手牌。
                HandleOptionsAfterRiichi();
            }
        }
    }

    public void HandleGameStarted(string roomId, string gameId, IReadOnlyDictionary<string, int> playerMap)
    {
        Debug.Log($"[MatchMjaiPresenter] Game started room={roomId} game={gameId}");
        // TODO: 初始化模型 / UI 状态。
        this.roomId = roomId;
        this.mapping = playerMap;
        playerState.playerId = (byte)playerMap[status.SelfPlayerId];

        boardHudView.SetEastLoc(90.0f * ((4 - playerState.playerId) % 4));
        ryukyokuContext.Reset();
    }

    public void ApplyHandTileClick(string tileCode, int orderIndex)
    {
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
