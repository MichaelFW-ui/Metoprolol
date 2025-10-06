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

    public MatchMjaiPresenter(ClientGameStatus gameStatus, PlayerState state)
    {
        status = gameStatus ?? throw new ArgumentNullException(nameof(gameStatus));
        playerState = state ?? throw new ArgumentNullException(nameof(state));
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

    public void HandleMjaiBatch(MjaiBatchDto batch)
    {
        if (batch == null) return;
        Debug.Log($"[MatchMjaiPresenter] Handle batch {batch.JsonEvents?.Count ?? 0}");
        // TODO: 解析事件，更新 playerState 与 UI。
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
                    tehaiView.DiscardAt(lastClick);
                    tehaiView.ConformLast();
                }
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
                tehaiView.InitialHandWithDrawAnim(startKyoku.tehais[0]);
                // TODO设置一大堆UI。
                Table.RevealDoraIndicator(0, Tile.FromString(startKyoku.dora_marker));
                Table.BoardHud.SetRound(startKyoku.kyoku);
                Table.BoardHud.SetHonba(startKyoku.honba);
                Table.BoardHud.SetKyotaku(startKyoku.kyotaku);
                Table.BoardHud.SetScores(startKyoku.scores);
                Table.BoardHud.SetEastAt(startKyoku.oya);
                break;
            case EndKyokuEvent endKyoku:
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
        // 注意，这里的逻辑发生在更新之后， 所以如果是Tsumo之类的事件，需要注意：手牌数量！
        if (lastCans.canDiscard)
        {
            tehaiView.SetAllInteractableState(TileInteractable.InteractionState.Active);
            if (playerState.shanten == 0 && playerState.nextShantenDiscards.Any())
            {
                var mapping = handleMenzenTenpaiInfo(playerState.nextShantenDiscards);
                tenpaiPresenter.SetTenpaiInformation(mapping);
                tenpaiPresenter.UnsetRiichi();
            }
        }
        else
        {
            tehaiView.SetAllInteractableState(TileInteractable.InteractionState.HoverOnly);
        }
        if (!lastCans.CanShowButton)
        {
            return;
        }

        var options = new List<ButtonActionOption>();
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

        buttonPanelLayout.SetActions(options);
    }

    public void HandleRiichiButtonClicked()
    {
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
        playerState.Update(ev);
        var lastCans = playerState.lastCans;
        if (lastCans.CanAct)
            HandleUICans(lastCans, ev);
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

    public void ApplyPlayerSelection(string tileCode, int orderIndex)
    {
        // TODO: 将玩家选择转换为 Mjai 请求或 UI 状态。暂留空实现。
    }

    public PlayerState Model => playerState;
    public PlayerTehaiUIView TehaiView => tehaiView;
    public PlayerTehaiTenpaiPresenter TenpaiPresenter => tenpaiPresenter;
    public TenpaiListView TenpaiList => tenpaiListView;
    public ButtonPanelLayout ButtonPanel => buttonPanelLayout;
    public InfoButtonListView InfoButtons => infoButtonListView;
    public TableView Table => tableView;
}
#endif
