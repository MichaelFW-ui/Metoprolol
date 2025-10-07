#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using System.Linq;
using Networking.Protocol;
using Newtonsoft.Json;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using UnityEngine.TerrainTools;
using System.Collections;
using UnityEngine.UI;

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

    List<ButtonActionOption> lastOptions;

    private bool inRiichiState = false;

    private bool shouldDeliverDahaiInstantlyAfterRiichiReceived = false;
    private DahaiEvent lastDahai = null;

    private bool UIClickedRiichiButton = false;
    private Coroutine simulateTsumogiriRoutine;

    /// <summary>
    /// 这个变量用来解决立直牌的问题。首先在按下riichi按钮之后，应当设置
    /// shouldDiscardRiichiTile=true
    /// 并且这时候，需要发送两个事件，riichi（原文reach）和DahaiEvent。
    /// 之后会在服务器检测对于Dahai的所有玩家反应。
    /// 什么情况下立直失败？流局，四家立直或者四风连打。
    /// 放铳，就是有人发送了Hora。这时候游戏直接结束。
    /// 其他情况下立直成功，但是有可能被副露走。
    /// 所以如果在shouldDiscardRiichiTile=true的时候，发出了DahaiEvent之后，
    /// 收到的DahaiEvent的下一个是TsumoEvent，就是下家摸牌了，
    /// 就shouldDiscardRiichiTile=false，这张牌固定了。
    /// 所以，必须精确检查DahaiEvent的下一个事件。怎么检查？
    /// 使用第二个变量shouldCheckRiichiTile, 在shouldDiscardRiichiTile=true之后的
    /// 每一次dahai都设置为true,然后在下一次接受信息的时候检查，并设置为false。
    /// 如果牌没了Chi/Pon/Kan走了，就不管。如果是下家的TsumoEvent，
    /// 则设置shouldDiscardRiichiTile = false，这个话题结束了。
    /// 完美啊。
    /// </summary>
    bool shouldDiscardRiichiTile = false;
    bool shouldCheckRiichiTile = false;



    private Action<MjaiEvent> sendAction;

    public MatchMjaiPresenter(ClientGameStatus gameStatus, PlayerState state)
    {
        status = gameStatus ?? throw new ArgumentNullException(nameof(gameStatus));
        playerState = state ?? throw new ArgumentNullException(nameof(state));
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
                UIClickedRiichiButton = true;
                break;
            case ButtonType.Cancel:
                if (UIClickedRiichiButton)
                {
                    HandleCancelAfterRiichi();
                    UIClickedRiichiButton = false;
                }
                break;
            case ButtonType.Skip:
                if (inRiichiState)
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
                break;
            case ChiEvent chi:
                break;
            case PonEvent pon:
                break;
            case DaiminkanEvent daiminkan:
                break;
            case KakanEvent kakan:
                break;
            case AnkanEvent ankan:
                break;
            case ReachEvent reach:
                break;
            case ReachAcceptedEvent reachAccepted:
                break;
            case TsumoEvent tsumo:
                break;
            case HoraEvent hora:
                break;
            case StartKyokuEvent startKyoku:
                break;
            case EndKyokuEvent endKyoku:
                break;
            case RyukyokuEvent Ryukyoku:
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
                break;
            case DaiminkanEvent daiminkan:
                break;
            case KakanEvent kakan:
                break;
            case AnkanEvent ankan:
                break;
            case ReachEvent reach:
                break;
            case ReachAcceptedEvent reachAccepted:
            if (reachAccepted.Actor() == 0)
                {
                    // TODO
                    inRiichiState = true;
                }
                break;
            case TsumoEvent tsumo:
                break;
            case HoraEvent hora:
                break;
            case StartKyokuEvent startKyoku:
                tehaiView.InitialHandWithDrawAnim(startKyoku.tehais[0]);
                // TODO设置一大堆UI。
                Table.RevealDoraIndicator(0, Tile.FromString(startKyoku.dora_marker));
                Table.BoardHud.SetRound(startKyoku.kyoku);
                Table.BoardHud.SetHonba(startKyoku.honba);
                Table.BoardHud.SetKyotaku(startKyoku.kyotaku);
                Table.BoardHud.SetScores(startKyoku.scores);
                Table.BoardHud.SetEastAt(startKyoku.oya);
                inRiichiState = false;
                break;
            case EndKyokuEvent endKyoku:
                // EndKyoku播放结束之后，需要返回一个NoneEvent告诉服务器可以开始下一局了。
                break;
            case RyukyokuEvent Ryukyoku:
                break;
        }
    }

    private Dictionary<Tile, PlayerTehaiTenpaiPresenter.TenpaiInfo> handleMenzenTenpaiInfo(bool[] nextShantenDiscards)
    {
        var tenpaiMapping = new Dictionary<Tile, PlayerTehaiTenpaiPresenter.TenpaiInfo>();
        var shanten = new Shanten();
        for (int tid = 0; tid < 34; ++tid)
        {
            if (!nextShantenDiscards[tid])
                continue;

            Action<Tile> dealWithDiscard = (Tile disTile) =>
            {
                var new_tehai = playerState.tehai - disTile;
                var tenpais = shanten.CalculateNextShantenNeeds(new_tehai);
                var candidates = new List<TenpaiListView.TenpaiCandidate>();
                bool furiten = false;
                foreach (var ttid in tenpais)
                {
                    candidates.Add(new TenpaiListView.TenpaiCandidate(Tile.From34Index(ttid),
                                4 - playerState.tilesSeen[ttid],
                                playerState.CanDiscardAndHasYaku(disTile, Tile.From34Index(ttid))));
                    if (playerState.discardedTiles[ttid] || ttid == tid)
                        furiten = true;
                }
                var oneInfo = new PlayerTehaiTenpaiPresenter.TenpaiInfo
                {
                    candidates = candidates,
                    furiten = furiten
                };
                tenpaiMapping[disTile] = oneInfo;
            };

            if (!Tile.From34Index(tid).CanAka())
            {
                dealWithDiscard(Tile.From34Index(tid));
            }
            else
            {
                var t = Tile.From34Index(tid);
                if (playerState.tehai.Contains(t)) dealWithDiscard(t);
                if (playerState.tehai.Contains(t.Akaize())) dealWithDiscard(t.Akaize());
            }
        }
        return tenpaiMapping;
    }

    // TODO 根本没写完。
    private void HandleUICans(ActionCandidate lastCans, MjaiEvent ev)
    {
        if (tehaiView != null && !tehaiView.IsAnimationDone)
        {
            tehaiView.RunAfterAnimation(() =>
            {
                var follow = playerState?.lastCans ?? lastCans;
                HandleUICans(follow, ev);
            });
            return;
        }
        var options = new List<ButtonActionOption>();
        // 注意，这里的逻辑发生在playerState更新之后， 所以如果是Tsumo之类的事件，需要注意：手牌数量！
        if (lastCans.canDiscard)
        {
            if (inRiichiState)
            {
                if (lastCans.canTsumoAgari)
                {
                    var option = new ButtonActionOption
                    {
                        type = ButtonType.Tsumo,
                        candidateTiles = new List<List<Tile>>()
                    };
                    options.Add(option);
                    tehaiView.SetAllInteractableState(TileInteractable.InteractionState.HoverOnly);
                    var mapping = handleMenzenTenpaiInfo(playerState.nextShantenDiscards);
                    tenpaiPresenter.SetTenpaiInformation(mapping);
                    tenpaiPresenter.UnsetRiichi();
                }
                
            }
            else
            {
                tehaiView.SetAllInteractableState(TileInteractable.InteractionState.Active);
                if (playerState.shanten == 0 && playerState.nextShantenDiscards.Any())
                {
                    var mapping = handleMenzenTenpaiInfo(playerState.nextShantenDiscards);
                    tenpaiPresenter.SetTenpaiInformation(mapping);
                    tenpaiPresenter.UnsetRiichi();
                }

            }
        }
        else
        {
            tehaiView.SetAllInteractableState(TileInteractable.InteractionState.HoverOnly);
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
        if (inRiichiState)
        {
            HandleOptionsAfterRiichi();
        }
    }

    private void SimulateTsumogiri()
    {
        if (tableView == null)
        {
            if (!PerformTsumogiri())
            {
                Debug.LogWarning("[MatchMjaiPresenter] 模拟摸切失败：未能定位到可打出的牌。");
            }
            return;
        }

        if (simulateTsumogiriRoutine != null)
        {
            return;
        }

        simulateTsumogiriRoutine = tableView.StartCoroutine(CoSimulateTsumogiri());
    }

    private IEnumerator CoSimulateTsumogiri()
    {
        yield return new WaitForSeconds(0.5f);
        simulateTsumogiriRoutine = null;
        if (!PerformTsumogiri())
        {
            Debug.LogWarning("[MatchMjaiPresenter] 模拟摸切失败：协程结束时未能定位到可打出的牌。");
        }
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

    public void HandleCancelAfterRiichi()
    {
        if (playerState.shanten == 0 && playerState.nextShantenDiscards.Any())
        {
            var mapping = handleMenzenTenpaiInfo(playerState.nextShantenDiscards);
            tenpaiPresenter.SetTenpaiInformation(mapping);
            tenpaiPresenter.UnsetRiichi();
            buttonPanelLayout.SetActions(lastOptions);
        }
    }

    public void HandleRiichiButtonClicked()
    {
        // Debug.Log("Not Entering");
        // return;
        // TODO 根本没写完。
        var tenpaiMapping = new Dictionary<Tile, PlayerTehaiTenpaiPresenter.TenpaiInfo>();
        var nextShantenDiscards = playerState.nextShantenDiscards;
        var shanten = new Shanten();
        for (int tid = 0; tid < 34; ++tid)
        {
            if (!nextShantenDiscards[tid])
                continue;

            Action<Tile> dealWithDiscard = (Tile disTile) =>
            {
                var new_tehai = playerState.tehai - disTile;
                var tenpais = shanten.CalculateNextShantenNeeds(new_tehai);
                var candidates = new List<TenpaiListView.TenpaiCandidate>();
                bool furiten = false;
                foreach (var ttid in tenpais)
                {
                    candidates.Add(new TenpaiListView.TenpaiCandidate(Tile.From34Index(ttid),
                                4 - playerState.tilesSeen[ttid], true));
                    if (playerState.discardedTiles[ttid] || ttid == tid)
                        furiten = true;
                }
                var oneInfo = new PlayerTehaiTenpaiPresenter.TenpaiInfo
                {
                    candidates = candidates,
                    furiten = furiten
                };
                tenpaiMapping[disTile] = oneInfo;
            };

            if (!Tile.From34Index(tid).CanAka())
            {
                dealWithDiscard(Tile.From34Index(tid));
            }
            else
            {
                var t = Tile.From34Index(tid);
                if (playerState.tehai.Contains(t)) dealWithDiscard(t);
                if (playerState.tehai.Contains(t.Akaize())) dealWithDiscard(t.Akaize());
            }
        }
        tenpaiPresenter.SetTenpaiInformation(tenpaiMapping);
        tenpaiPresenter.SetRiichi();
    }

    private void HandleMjaiEventPlayerState(MjaiEvent ev)
    {
        // 先进行Update，更新了lastCans，才能进行UI的逻辑。
        // 但是Update需要时间，这个时间用来放动画。
        HandleMjaiEventUI(ev);
        playerState.Update(ev);
        if (shouldDeliverDahaiInstantlyAfterRiichiReceived)
        {
            shouldDeliverDahaiInstantlyAfterRiichiReceived = false;
            sendAction?.Invoke(lastDahai);
            lastDahai = null;
            return;
        }
        var lastCans = playerState.lastCans;
        if (lastCans.CanAct)
        {
            HandleUICans(lastCans, ev);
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
    }

    public void ApplyHandTileClick(string tileCode, int orderIndex)
    {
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


        if (!UIClickedRiichiButton)
        {
            tenpaiPresenter.ClearTenpaiInformation();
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
            tenpaiPresenter.ClearTenpaiInformation();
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
            lastDahai = dahaiEvent;
            shouldDeliverDahaiInstantlyAfterRiichiReceived = true;
            sendAction?.Invoke(riichiEvent);
            UIClickedRiichiButton = false;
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
