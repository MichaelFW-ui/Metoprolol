#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using Networking.Protocol;
using UnityEngine;

/// <summary>
/// 负责处理 Mjai 事件，将其同步到模型与 UI。
/// </summary>
public sealed class MatchMjaiPresenter
{
    private readonly ClientGameStatus status;
    private readonly PlayerState playerState;

    private PlayerTehaiUIView tehaiView;
    private PlayerTehaiTenpaiPresenter tenpaiPresenter;
    private TenpaiListView tenpaiListView;
    private ButtonPanelLayout buttonPanelLayout;
    private InfoButtonListView infoButtonListView;
    private TableView tableView;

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
    }

    public void HandleMjaiBatch(MjaiBatchDto batch)
    {
        if (batch == null) return;
        Debug.Log($"[MatchMjaiPresenter] Handle batch {batch.JsonEvents?.Count ?? 0}");
        // TODO: 解析事件，更新 playerState 与 UI。
    }

    public void HandleGameStarted(string roomId, string gameId, IReadOnlyDictionary<string, int> playerMap)
    {
        Debug.Log($"[MatchMjaiPresenter] Game started room={roomId} game={gameId}");
        // TODO: 初始化模型 / UI 状态。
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
