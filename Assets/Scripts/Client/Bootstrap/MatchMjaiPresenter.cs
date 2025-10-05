#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using Networking.Protocol;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>
/// 负责处理 Mjai 事件，将其同步到模型与 UI。
/// </summary>
public sealed class MatchMjaiPresenter
{
    public enum MatchState_ {WaitingForOtherPlayers, WaitingForSelfAction};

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
        
    }

    private void HandleUICans(ActionCandidate lastCans)
    {

    }



    private void HandleMjaiEventPlayerState(MjaiEvent ev)
    {
        playerState.Update(ev);
        var lastCans = playerState.lastCans;
        if (lastCans.CanAct)
            HandleUICans(lastCans);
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
