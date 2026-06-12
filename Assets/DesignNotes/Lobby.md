基于对您提供的 LobbyCore.cs, ILobbyService.cs, LobbyDtos.cs 和 LobbyUIScreen.cs 代码的深入分析，我为您整理了一整套 Lobby
(大厅/房间) 模块的逻辑架构图和详细调用流程。

1. 核心架构概览

该模块采用了经典的 Model-View-Presenter (MVP) 或 Service-View 分层架构：

* View (视图层): LobbyUIScreen
    * 负责 UI 渲染和用户输入捕获。
    * 不包含 业务逻辑，只通过 ILobbyView 接口暴露方法（如 RenderPlayers, ShowMessage）。
    * 通过 C# Action 事件向外抛出用户操作（如点击准备、创建房间）。
* Service/Core (逻辑核心): LobbyCore (实现了 ILobbyService)
    * 状态持有者: 维护当前房间信息 (currentRoomId)、玩家列表 (players)、设置 (currentSettings)。
    * 流程控制: 处理 View 传来的事件，调用网络层。
    * 网络回调: 接收服务器推送的消息 (OnRoomJoined, OnRoomInfo) 并更新本地状态。
* Network (网络层): ClientNetworkFacade (代码中未显示，但被 LobbyCore 调用)
    * 负责实际的 Req/Resp 网络封包和发送。

  ---

2. 逻辑时序流程图 (Mermaid)

以下是 创建房间 和 玩家入座 的核心时序逻辑：

    1 sequenceDiagram
    2     participant User as 用户
    3     participant View as LobbyUIScreen (View)
    4     participant Core as LobbyCore (Service)
    5     participant Net as ClientNetworkFacade
    6     participant Server as 服务器
    7
    8     Note over User, Server: === 场景 1: 创建并加入房间 ===
    9     User->>View: 点击 "创建房间"
10     View->>Core: 触发 CreateRoomClicked 事件
11     Core->>Net: CreateRoomAsync(settings)
12     Net->>Server: 发送 RoomCreateReq
13     Server-->>Net: 返回 RoomCreateResp (包含 RoomId)
14     Net-->>Core: 返回 (true, roomId)
15     Core->>Core: JoinRoomAsync(roomId) (自动加入)
16     Core->>Net: JoinRoomAsync(roomId)
17     Net->>Server: 发送 RoomJoinReq
18
19     Note over User, Server: === 场景 2: 接收房间数据 (被动推送) ===
20     Server->>Net: 推送 RoomInfoEvt (完整房间快照)
21     Net->>Core: 调用 OnRoomInfo(evt)
22     Core->>Core: 解析 players, owner, settings
23     Core->>Core: 更新本地 snapshots
24     Core->>View: RenderPlayers(List<LobbyPlayerInfo>)
25     View->>User: 更新 UI 显示玩家列表
26
27     Note over User, Server: === 场景 3: 准备/取消准备 ===
28     User->>View: 点击 "准备" 按钮
29     View->>Core: 触发 ReadyButtonClicked 事件
30     Core->>Net: SetReadyAsync(true)
31     Net->>Server: 发送 RoomReadyReq
32     Server-->>Net: RoomReadyResp (OK)
33     Net-->>Core: 返回 OK
34     Core->>Core: ApplyReadyState(self, true)
35     Core->>View: SetReadyState(true) (更新按钮状态)
36     Server->>Net: 广播 RoomReadyEvt (通知其他人)
37     Net->>Core: OnRoomReady(otherPlayerId, true)
38     Core->>View: RenderPlayers (刷新列表显示他人准备)

  ---

3. 详细调用方法与逻辑拆解

A. 初始化与绑定 (Initialization)

1. 启动: 当 LobbyUIScreen 被激活 (OnEnable)。
2. 绑定:
    * UI 调用 GameCoreHost.Instance.clientCore.Lobby.BindView(this)。
    * LobbyCore 缓存 View 的引用，并 订阅 View 的事件 (ReadyButtonClicked, LeaveButtonClicked 等)。
    * LobbyCore 立即调用 view.RenderPlayers() 和 view.SetReadyState() 以同步当前已有的状态到 UI。

B. 核心操作 (User Actions)

以下是用户操作触发的逻辑链：

* 创建房间 (`HandleCreateClicked`):
    1. UI 触发 CreateRoomClicked。
    2. LobbyCore 调用 ClientNetworkFacade.CreateRoomAsync。
    3. 关键逻辑: 创建成功后，LobbyCore 会自动调用内部的 JoinRoomAsync，实现“创建即加入”。
    4. 设置 currentOwnerId 为自己。

* 加入房间 (`HandleJoinRequested`):
    1. UI 输入房间号并确认，触发 JoinRoomRequested。
    2. LobbyCore 调用 ClientNetworkFacade.JoinRoomAsync。
    3. 注意: 此时本地还不知道房间里有谁。
    4. 必须等待服务器推送 RoomInfoEvt（见下文 D 部分）才能渲染完整的玩家列表。

* 准备/取消准备 (`HandleReadyClicked`):
    1. UI 触发 ReadyButtonClicked。
    2. LobbyCore 检查防重入标记 readyRequestInFlight。
    3. 调用 SetReadyAsync -> 发送网络请求。
    4. 乐观更新: 如果网络请求返回 OK，立刻调用 ApplyReadyState 更新本地状态并通知 UI，而不必等待服务器广播。

C. 数据同步机制 (State Management)

LobbyCore 维护了以下核心数据结构：

* Dictionary<string, LobbyPlayerRecord> players: 存储所有玩家的原始数据（ID、名字、位置、准备状态）。
* List<LobbyPlayerInfo> snapshot: 专门用于传给 UI 的只读列表，每次数据变化时重新生成，防止 UI 意外修改逻辑层数据。

D. 服务器事件处理 (Network Events)

这是多人游戏状态同步的关键。LobbyCore 实现了 ILobbyService 定义的 On... 方法，由网络层直接调用：

1. `OnRoomInfo` (重中之重):
    * 触发时机: 刚加入房间成功后，服务器发送此包。
    * 逻辑: 它是全量更新。会清空当前 players 字典，完全用服务器传来的 RoomPlayerInfo 列表覆盖。
    * 结果: 确保客户端与服务器状态绝对一致，修正任何丢包导致的差异。

2. `OnRoomJoined` (增量更新):
    * 有人新加入时触发。
    * 逻辑：在 players 字典中添加或更新该玩家记录。

3. `OnRoomLeft`:
    * 有人离开时触发。
    * 逻辑：从 players 移除该 ID。如果离开的是房主，会更新 CurrentOwnerId 并触发 RoomOwnerChanged 事件。

4. `OnGameStarted`:
    * 所有人都准备好，房主开始游戏。
    * 逻辑：将所有玩家状态重置为 IsReady = false（为下一局做准备），并通知 UI 显示“对局开始”。

  ---

4. 代码中的潜在风险与建议

根据代码审查，发现以下细节需要注意：

1. UI 实现为空: LobbyUIScreen.cs 中的 RenderPlayers 和 SetReadyState 目前只有 Debug.Log。
    * 建议: 需要编写实际的 UI 代码，例如实例化 Prefab 到 ScrollView 中显示玩家头像和名字。
2. 线程安全: LobbyCore 中使用了 MainThreadDispatcher.Post。
    * 优点: 很好。网络回调通常在非主线程，这确保了 UI 操作在 Unity 主线程执行。
3. 设置同步: UpdateRoomSettingsAsync 在发送请求后，没有立即更新本地的 currentSettings。
    * 逻辑: 它依赖服务器广播 OnRoomSettingsChanged 绕一圈回来再更新。
    * 评价: 这是一个安全的设计，保证只有服务器确认的设置才是生效的设置，防止客户端状态超前。

5. 总结

这套逻辑是一个非常标准的基于状态快照（Snapshot）与增量事件（Delta Event）结合的房间系统。

* 入口: LobbyUIScreen 绑定 LobbyCore。
* 通信: UI -> Core (Action); Core -> UI (Interface method call).
* 网络: Core 负责处理所有 RPC 调用和事件分发。

完美！现在我有了足够的信息来生成完整的Lobby系统逻辑框图。让我创建一个详细的分析报告：

Lobby系统逻辑架构详细分析

一、系统总览

Lobby系统是一个典型的MVP架构，采用客户端-服务器模式，通过WebSocket网络层进行通信。系统负责房间管理、玩家准备状态管理、游戏开
始触发等核心功能。

1.1 核心组件层级关系

┌─────────────────────────────────────────────────────────────────┐
│                        应用层 (Application)                        │
├─────────────────────────────────────────────────────────────────┤
│  客户端                                        服务端              │
│  ┌────────────────┐                      ┌────────────────┐     │
│  │   ILobbyView   │                    ┤        GameRoom │
│  │   (UI界面)      │                      │   (房间实体)   │     │
│  └────────┬───────┘                      └────────┬───────┘     │
│           │                                       │              │
│           │事件订阅                               │房间管理          │
│           ▼                                       │               │
│  ┌────────────────┐                      ┌────────────────┐     │
│  │   LobbyCore    │                      │ ServerRoomCore │     │
│  │ (ILobbyService)│                      │(IServerRoomCore)│    │
│  └────────┬───────┘                      └────────┬───────┘     │
│           │                                       │              │
│           │网络请求                               │    委托  │
│           ▼                                       │               │
│  ┌────────────────┐                      ┌────────────────┐     │
│  │ClientNetworkFacade│◄─────WebSocket───┤  ServerNetworkFacade      │     │
│  │  (网络抽象层)    │                      │   (网络抽象层)   │     │
│  └────────────────┘                      └────────────────┘     │
└─────────────────────────────────────────────────────────────────┘

  ---
二、客户端架构详解

2.1 客户端组件职责

LobbyCore (核心Presenter + Service)

- 文件: Assets/Scripts/Client/Bootstrap/LobbyCore.cs (420行)
- 接口实现: ILobbyService
- 职责:
  a. MVP的Presenter层: 管理View绑定和UI事件处理
  b. 业务逻辑层: 处理房间加入/离开、准备状态管理
  c. 状态管理: 维护本地房间玩家列表、准备状态、房间设置
  d. 网络协调: 通过ClientNetworkFacade发送请求

核心数据结构:
// 内部玩家记录
private sealed class LobbyPlayerRecord {
public string PlayerId;
public string DisplayName;
public bool IsReady;
public int Seat;
}

// 本地状态
private Dictionary<string, LobbyPlayerRecord> players;  // 玩家映射
private List<LobbyPlayerInfo> snapshot;                 // 玩家快照（UI展示用）
private bool isReady;                                   // 本人准备状态
private string currentRoomId;                           // 当前房间ID
private string currentOwnerId;                          // 房主ID
private MahjongSettings currentSettings;                // 房间设置
private bool readyRequestInFlight;                      // 防重复请求标志

ILobbyView (UI视图接口)

- 文件: Assets/Scripts/UI/Lobby/ILobbyView.cs
- 职责: 定义UI层契约，实现View与Presenter的解耦

接口定义:
public interface ILobbyView {
// 用户操作事件（View → Presenter）
event Action ReadyButtonClicked;        // 准备按钮点击
event Action LeaveButtonClicked;        // 离开房间按钮
event Action CreateRoomClicked;         // 创建房间按钮
event Action<string> JoinRoomRequested; // 加入房间请求（带房间号）

      // UI更新方法（Presenter → View）
      void RenderPlayers(IReadOnlyList<LobbyPlayerInfo> players);  // 渲染玩家列表
      void SetReadyState(bool isReady);                            // 设置准备按钮状态
      void ShowMessage(string message);                            // 显示消息提示
}

ClientNetworkFacade (客户端网络抽象层)

- 文件: Assets/Scripts/Client/Networking/ClientNetworkFacade.cs (282行)
- 职责:
  a. 提供Request/Response API (RouterClient Api)
  b. 接收服务器事件推送（Event）
  c. 转发消息到对应的Core层处理器

Lobby相关核心API:
// 出站请求（Request/Response模式）
public async Task<(bool ok, string roomId, string err)> CreateRoomAsync(
string roomName, MahjongSettings settings, CancellationToken ct);

public async Task<(bool ok, string err)> JoinRoomAsync(
string roomId, CancellationToken ct);

public async Task<(bool ok, string err)> LeaveRoomAsync(
string roomId, CancellationToken ct);

public async Task<(bool ok, string err)> SetReadyAsync(
bool ready, CancellationToken ct);

public async Task<(bool ok, string err)> UpdateRoomSettingsAsync(
MahjongSettings settings, CancellationToken ct);

// 入站事件处理（Event模式）
public void OnRoomJoined(RoomJoinedEvt evt);
public void OnRoomReady(RoomReadyEvt evt);
public void OnGameStarted(GameStartedEvt evt);
public void OnRoomSettingsChanged(RoomSettingsChangedEvt evt);
public void OnRoomInfo(RoomInfoEvt evt);
public void OnRoomLeft(RoomLeftEvt evt);

  ---
2.2 客户端核心流程

流程1：创建房间

用户操作: 点击"创建房间"按钮
↓
ILobbyView.CreateRoomClicked 事件触发
↓
LobbyCore.HandleCreateClicked() → MainThreadDispatcher.Post
↓
LobbyCore.CreateRoomAsync()
├─ 调用 ClientNetworkFacade.CreateRoomAsync()
│   ├─ 构造 RoomCreateReq {Name, Settings}
│   ├─ 通过 RouterClient.Api.RequestAsync() 发送
│   │   └─ 路由: RoutesDefs.Lobby.RoomCreate
│   └─ 等待 RoomCreateResp {RoomId, OwnerId, Settings}
│
├─ [服务器处理 CreateRoomHandler → ServerRoomCore.CreateRoom]
│
├─ 创建成功后，设置本地房主和设置
│   currentOwnerId = SelfPlayerId
│   currentSettings = settings.Clone()
│
└─ 自动调用 JoinRoomAsync(roomId) 加入房间
└─ [进入"加入房间"流程]

流程2：加入房间

用户操作: 输入房间号，点击"加入房间"
↓
ILobbyView.JoinRoomRequested 事件触发
↓
LobbyCore.HandleJoinRequested(roomId)
↓
LobbyCore.JoinRoomAsync(roomId)
├─ 调用 ClientNetworkFacade.JoinRoomAsync(roomId)
│   ├─ 构造 RoomJoinReq {RoomId}
│   ├─ 发送到路由: RoutesDefs.Lobby.RoomJoin
│   └─ 等待 RoomJoinResp {RoomId, Seat}
│
├─ [服务器处理]
│   ├─ RoomJoinHandler 接收请求
│   ├─ ServerNetworkFacade.RoomJoin()
│   │   ├─ ServerRoomCore.JoinRoom(playerId, roomId)
│   │   │   ├─ GameRoom.AddPlayer(playerId) → 分配座位
│   │   │   └─ 记录 _playerToRoom[playerId] = roomId
│   │   │
│   │   ├─ 广播 RoomJoinedEvt 给房间内其他玩家
│   │   │   └─ 路由: RoutesDefs.Events.RoomJoined
│   │   │
│   │   └─ 发送 RoomInfoEvt 给新玩家（完整房间信息）
│   │       ├─ 包含: OwnerId, Settings, Players列表
│   │       └─ 路由: RoutesDefs.Events.RoomInfo
│   │
│   └─ 返回 RoomJoinResp {RoomId, Seat}
│
├─ 客户端接收 RoomJoinResp
│   └─ currentRoomId = roomId
│       ResetLocalState(preserveRoomId: true)
│
├─ 客户端接收 RoomInfoEvt (异步事件)
│   └─ ClientNetworkFacade.OnRoomInfo()
│       └─ LobbyCore.OnRoomInfo(evt)
│           ├─ 解析房间完整信息
│           │   currentRoomId = evt.RoomId
│           │   currentOwnerId = evt.OwnerId
│           │   currentSettings = FromJson(evt.Settings)
│           │
│           ├─ 更新玩家列表
│           │   players.Clear()
│           │   foreach(p in evt.Players):
│           │       record.Seat = p.Seat
│           │       record.IsReady = p.IsReady
│           │
│           ├─ 触发事件通知
│           │   NotifyPlayersChanged()
│           │   RoomSettingsChanged?.Invoke(currentSettings)
│           │   RoomOwnerChanged?.Invoke(currentOwnerId)
│           │
│           └─ 更新UI
│               view.RenderPlayers(snapshot)
│
└─ 房间内其他玩家接收 RoomJoinedEvt
└─ LobbyCore.OnRoomJoined(roomId, playerId, seat)
├─ 添加新玩家记录
│   record.Seat = seat
│   record.IsReady = false
│
└─ 触发UI更新
NotifyPlayersChanged()

流程3：准备状态切换

用户操作: 点击"准备"按钮
↓
ILobbyView.ReadyButtonClicked 事件触发
↓
LobbyCore.HandleReadyClicked()
↓
LobbyCore.SetReadyAsync(!currentReady)
├─ 检查防重复请求标志 readyRequestInFlight
│
├─ 调用 ClientNetworkFacade.SetReadyAsync(ready)
│   ├─ 构造 RoomReadyReq {RoomId, Ready}
│   ├─ 发送到路由: RoutesDefs.Lobby.RoomReady
│   └─ 等待 RoomReadyResp {Ok, Ready, Msg}
│
├─ [服务器处理]
│   ├─ RoomReadyHandler 接收请求
│   ├─ ServerNetworkFacade.RoomReady()
│   │   └─ ServerRoomCore.SetPlayerReady(playerId, ready)
│   │       ├─ GameRoom.SetPlayerReady()
│   │       │   └─ ReadyPlayers.Add/Remove(playerId)
│   │       │
│   │       ├─ 检查是否满足开局条件
│   │       │   if (IsFull() && ReadyPlayers.Count == 4):
│   │       │       ├─ room.AssignInGameIds()
│   │       │       ├─ room.KickOff() → 初始化Game实例
│   │       │       └─ 准备 RoomStartInfo
│   │       │
│   │       ├─ 广播 RoomReadyEvt 给房间内所有玩家
│   │       │   └─ 路由: RoutesDefs.Events.RoomReady
│   │       │
│   │       └─ 如果开局，广播 GameStartedEvt
│   │           └─ 路由: RoutesDefs.Events.GameStarted
│   │
│   └─ 返回 RoomReadyResp {Ok=true, Ready, Msg="OK"}
│
├─ 客户端接收 RoomReadyResp
│   └─ LobbyCore.ApplyReadyState(SelfPlayerId, ready, true)
│       ├─ 更新本地状态 isReady = ready
│       └─ 更新UI view.SetReadyState(ready)
│
└─ 客户端接收 RoomReadyEvt (广播事件)
└─ LobbyCore.OnRoomReady(roomId, playerId, ready)
├─ ApplyReadyState(playerId, ready, true)
└─ NotifyPlayersChanged() → 刷新UI

流程4：离开房间

用户操作: 点击"离开房间"按钮
↓
ILobbyView.LeaveButtonClicked 事件触发
↓
LobbyCore.HandleLeaveClicked()
↓
LobbyCore.LeaveRoomAsync()
├─ 调用 ClientNetworkFacade.LeaveRoomAsync(currentRoomId)
│   ├─ 构造 RoomLeaveReq {RoomId}
│   ├─ 发送到路由: RoutesDefs.Lobby.RoomLeave
│   └─ 等待 RoomLeaveResp {Ok, Msg}
│
├─ [服务器处理]
│   ├─ RoomLeaveHandler 接收请求
│   ├─ ServerNetworkFacade.RoomLeave()
│   │   └─ ServerRoomCore.LeaveRoomWithOwnerTransfer(playerId, out newOwnerId)
│   │       ├─ GameRoom.RemovePlayer(playerId)
│   │       │   ├─ 释放座位 seatOccupied[seat] = false
│   │       │   ├─ 移除准备状态 ReadyPlayers.Remove(playerId)
│   │       │   └─ Players.Remove(playerId)
│   │       │
│   │       ├─ 检查是否为房主离开
│   │       │   if (wasOwner && room.Players.Any()):
│   │       │       └─ room.TransferOwnership() → 选择第一个玩家为新房主
│   │       │
│   │       ├─ 检查房间是否为空
│   │       │   if (!room.Players.Any()):
│   │       │       └─ _roomsById.Remove(rid) → 删除房间
│   │       │
│   │       └─ 广播 RoomLeftEvt 给剩余玩家
│   │           └─ 路由: RoutesDefs.Events.RoomLeft
│   │               包含: {RoomId, PlayerId, NewOwnerId}
│   │
│   └─ 返回 RoomLeaveResp {Ok=true, Msg="OK"}
│
├─ 客户端接收 RoomLeaveResp
│   └─ LobbyCore.ResetLocalState(preserveRoomId: false)
│       ├─ players.Clear()
│       ├─ isReady = false
│       ├─ currentRoomId = ""
│       ├─ currentOwnerId = ""
│       └─ NotifyPlayersChanged()
│
└─ 其他玩家接收 RoomLeftEvt
└─ LobbyCore.OnRoomLeft(roomId, playerId, newOwnerId)
├─ 移除离开的玩家 players.Remove(playerId)
│
├─ 更新房主（如果需要）
│   if (newOwnerId != null && newOwnerId != currentOwnerId):
│       currentOwnerId = newOwnerId
│       RoomOwnerChanged?.Invoke(currentOwnerId)
│
└─ 刷新UI
NotifyPlayersChanged()

流程5：房间设置更新（仅房主）

房主操作: 修改房间设置（如起始点数、规则等）
↓
LobbyCore.UpdateRoomSettingsAsync(newSettings)
├─ 验证权限
│   if (currentOwnerId != SelfPlayerId):
│       return (false, "只有房主可以修改设置")
│
├─ 调用 ClientNetworkFacade.UpdateRoomSettingsAsync(settings)
│   ├─ 构造 RoomSettingsUpdateReq {RoomId, Settings}
│   ├─ 发送到路由: RoutesDefs.Lobby.RoomSettingsUpdate
│   └─ 等待 RoomSettingsUpdateResp {Ok, Msg}
│
├─ [服务器处理]
│   ├─ RoomSettingsUpdateHandler 接收请求
│   ├─ ServerNetworkFacade.UpdateRoomSettings()
│   │   └─ ServerRoomCore.UpdateRoomSettings(playerId, roomId, settings)
│   │       └─ GameRoom.UpdateSettings(requesterId, newSettings)
│   │           ├─ 验证房主权限
│   │           │   if (requesterId != OwnerId): return false
│   │           │
│   │           ├─ 验证房间状态
│   │           │   if (State != WaitingForPlayers && State != Finished):
│   │           │       return false → 游戏中不可修改
│   │           │
│   │           └─ 更新设置 Settings = newSettings.Clone()
│   │
│   ├─ 广播 RoomSettingsChangedEvt 给房间内所有玩家
│   │   └─ 路由: RoutesDefs.Events.RoomSettingsChanged
│   │       包含: {RoomId, Settings}
│   │
│   └─ 返回 RoomSettingsUpdateResp {Ok=true, Msg="OK"}
│
├─ 客户端接收 RoomSettingsUpdateResp
│   └─ (不立即更新本地settings，等待广播事件)
│
└─ 所有玩家接收 RoomSettingsChangedEvt
└─ LobbyCore.OnRoomSettingsChanged(roomId, settings)
├─ currentSettings = settings.Clone()
│
├─ 触发事件
│   RoomSettingsChanged?.Invoke(currentSettings)
│
└─ (View可订阅此事件刷新设置UI)

流程6：游戏开始触发

[触发条件: 4人全部准备]
↓
服务器检测: ServerRoomCore.SetPlayerReady()
if (room.IsFull() && ReadyPlayers.Count == 4):
↓
服务器准备游戏
├─ room.AssignInGameIds()
│   ├─ 生成 GameId = Guid.NewGuid()
│   ├─ 随机打乱玩家顺序
│   └─ 分配 inGameId (0-3)
│       playerIdToInGameId[pid] = inGameId
│       inGameIdToPlayerId[inGameId] = pid
│
├─ room.KickOff()
│   ├─ 初始化 Game 实例
│   │   game = new Game {
│   │       Seed = GenerateSeed(),
│   │       Scores = [25000, 25000, 25000, 25000],  // 从Settings获取
│   │       Settings = Settings.Clone()
│   │   }
│   │
│   ├─ 设置房间状态
│   │   State = ReadyToStart
│   │   kickoffPending = true
│   │   CurSeq = -1
│   │
│   └─ 初始化动作收集机制
│       canActs = [true, true, true, true]
│       currentReactions.Clear()
│
└─ 广播 GameStartedEvt
├─ 路由: RoutesDefs.Events.GameStarted
└─ 负载: {RoomId, GameId, PlayerInGameIds}
↓
客户端接收 GameStartedEvt
└─ ClientNetworkFacade.OnGameStarted()
├─ LobbyCore.OnGameStarted(roomId, gameId)
│   ├─ 显示提示 view.ShowMessage("对局开始")
│   ├─ 重置准备状态
│   │   ReadyPlayers.Clear()
│   │   isReady = false
│   │   view.SetReadyState(false)
│   └─ NotifyPlayersChanged()
│
├─ MatchCore.OnGameStarted(roomId, gameId, playerInGameIds)
│   └─ [进入Match对局流程]
│
└─ ClientGameCore.OnGameStarted(...)
└─ [切换到对局界面]

  ---
三、服务端架构详解

3.1 服务端组件职责

ServerNetworkFacade (服务端网络抽象层)

- 文件: Assets/Scripts/Server/Networking/ServerNetworkFacade.cs (512行)
- 职责:
  a. 维护 ClientId ↔ PlayerId 双向映射
  b. 接收客户端请求，调用 ServerRoomCore 处理业务逻辑
  c. 广播事件给房间内玩家

核心数据结构:
private ConcurrentDictionary<ulong, string> clientIdToPlayerId;  // 网络ID → 玩家ID
private ConcurrentDictionary<string, ulong> playerIdToClientId;  // 玩家ID → 网络ID
private IServerGameCore serverCore;                               // 游戏核心引用

核心方法:
// 玩家映射管理
public void BindPlayer(ulong clientId, string playerId);
public void RemovePlayer(string playerId);

// Request处理（由Handler调用）
public RoomJoinResp RoomJoin(int clientId, RoomJoinReq req);
public RoomLeaveResp RoomLeave(int clientId, RoomLeaveReq req);
public RoomReadyResp RoomReady(int clientId, RoomReadyReq req);
public async Task<RoomCreateResp> CreateRoomAsync(RoomCreateReq req, int ownerClientId, CancellationToken ct);
public RoomSettingsUpdateResp UpdateRoomSettings(int clientId, RoomSettingsUpdateReq req);

// Event广播
public void BroadcastRoomReady(string roomId, string playerId, bool ready);
public void BroadcastGameStarted(RoomStartInfo info);
public void BroadcastRoomSettingsChanged(string roomId, MahjongSettings settings);
public void SendRoomInfo(string playerId, string roomId);
public void BroadcastRoomLeft(string roomId, string leftPlayerId, string newOwnerId);

// 辅助方法
private List<int> ResolveClientIds(IEnumerable<string> playerIds);  // PlayerId → ClientId批量转换

ServerRoomCore (房间管理核心)

- 文件: Assets/Scripts/Server/ServerRoomCore.cs (529行)
- 接口实现: IServerRoomCore
- 职责:
  a. 管理所有游戏房间的生命周期
  b. 处理玩家房间加入/离开逻辑
  c. 管理准备状态，触发游戏开始
  d. 处理Mjai对局事件分发

核心数据结构:
private readonly object _roomLock = new();                         // 线程锁
private readonly Dictionary<string, GameRoom> _roomsById;          // 房间ID → 房间实例
private readonly Dictionary<string, string> _playerToRoom;         // 玩家ID → 房间ID
private int _nextRoomId = 1;                                       // 自增房间号生成器
private ServerAgentCore _agentCore;                                // Agent AI系统

核心方法:
// 房间管理
public string CreateRoom(string ownerPlayerId, MahjongSettings settings);
public bool JoinRoom(string playerId, string roomId);
public string LeaveRoomWithOwnerTransfer(string playerId, out string newOwnerId);
public bool UpdateRoomSettings(string playerId, string roomId, MahjongSettings newSettings);

// 玩家状态查询
public string GetRoomIdForPlayer(string playerId);
public bool IsMemberOfRoom(string playerId, string roomId);
public List<string> GetRoomMembers(string roomId);
public int GetSeatInRoom(string playerId, string roomId);
public List<string> GetReadyPlayers(string roomId);

// 房间设置查询
public MahjongSettings GetRoomSettings(string roomId);
public string GetRoomOwnerId(string roomId);

// 准备状态管理
public bool SetPlayerReady(string playerId, bool isReady);
└─ 内部逻辑：检查开局条件，触发 KickOff()

// 对局事件处理
public void OnMjaiAction(string playerId, MjaiEvent mjaiEvent, long expectedSeq, string roomId);
public void DistributeGameReactions(string roomId, List<MjaiEvent> reactions);
public void CheckAllMoveOn();  // 检查所有房间是否可推进

GameRoom (单个房间实体)

- 文件: Assets/Scripts/Server/GameRoom.cs (540行)
- 职责:
  a. 管理单个房间的玩家、座位、准备状态
  b. 维护游戏状态机 (等待→准备→进行中→结束)
  c. 管理对局Game实例和Mjai事件流
  d. 处理玩家动作收集和事件过滤

核心数据结构:
// 房间基础信息
public string RoomId { get; }                       // 房间号
public string GameId { get; set; }                  // 对局ID (开局后生成)
public string OwnerId { get; private set; }         // 房主ID
public MahjongSettings Settings { get; }            // 房间规则设置
public GameRoomState State { get; }                 // 房间状态枚举

// 玩家管理
public HashSet<string> Players { get; }             // 房间内玩家列表
public HashSet<string> ReadyPlayers { get; }        // 已准备玩家列表
private bool[] seatOccupied = new bool[4];          // 座位占用状态
private Dictionary<string, int> playerSeats;        // PlayerId → Seat映射

// 对局管理
private Game game;                                  // Mjai游戏核心实例
private Dictionary<string, int> playerIdToInGameId; // PlayerId → InGameId(0-3)
private Dictionary<int, string> inGameIdToPlayerId; // InGameId → PlayerId
public int CurSeq { get; }                          // 当前事件序号

// 动作收集机制
private bool[] canActs;                             // 哪些玩家可以行动
private Dictionary<string, MjaiEvent> currentReactions;  // 收集的动作
private bool kickoffPending;                        // 开局等待标志
private InGameState __ss;                           // 状态: Collecting/Processing
public bool lock_moveon;                            // 推进锁

房间状态机:
public enum GameRoomState {
WaitingForPlayers,  // 等待玩家加入
ReadyToStart,       // 房间已满，准备开始
InProgress,         // 游戏进行中
Finished            // 游戏结束
}

核心方法:
// 玩家管理
public bool AddPlayer(string playerId);                    // 分配座位并加入
public bool RemovePlayer(string playerId);                 // 释放座位并移除
public bool SetPlayerReady(string playerId, bool isReady); // 设置准备状态

// 房间设置
public bool UpdateSettings(string requesterId, MahjongSettings newSettings);
public string TransferOwnership();                         // 转移房主权限

// 开局流程
public void AssignInGameIds();                             // 分配InGameId(0-3)
public void KickOff();                                     // 初始化Game实例

// 对局事件处理
public void UpdatePlayerAction(string playerId, MjaiEvent ev, long expectedSeq);
public bool ValidateInputAction(string playerId, MjaiEvent ev, long expectedSeq);
public List<MjaiEvent> Poll();                             // 收集并处理玩家动作
public void CheckMoveOn();                                 // 检查是否所有人已响应
public List<List<MjaiEvent>> EventsFilter(List<MjaiEvent> mjais);  // 过滤事件（隐藏他人手牌）

// ID转换
public int GetInGameId(string playerId);
public string GetPlayerId(int inGameId);
public int GetSeat(string playerId);

  ---
3.2 服务端核心流程详解

玩家加入房间的完整处理

1. 客户端发送 RoomJoinReq
   ↓
2. RoomJoinHandler.HandleAsync()
   ├─ 解析请求 JObject → RoomJoinReq
   ├─ 调用 ServerNetworkFacade.RoomJoin(clientId, req)
   └─ 返回 RoomJoinResp
   ↓
3. ServerNetworkFacade.RoomJoin()
   ├─ clientIdToPlayerId[clientId] → playerId  // 获取玩家ID
   │
   ├─ serverCore.Room.JoinRoom(playerId, roomId)  // 调用房间逻辑
   │   └─ [进入 ServerRoomCore.JoinRoom]
   │
   ├─ 获取座位号
   │   seat = serverCore.Room.GetSeatInRoom(playerId, roomId)
   │
   ├─ 广播 RoomJoinedEvt 给房间内其他玩家
   │   ├─ 获取房间成员 members = GetRoomMembers(roomId)
   │   ├─ 过滤掉新加入玩家自己
   │   ├─ ResolveClientIds(members) → 将PlayerId转换为ClientId
   │   └─ ServerTransportHost.BroadcastListEvent(clients, route, evt)
   │       └─ 路由: RoutesDefs.Events.RoomJoined
   │
   ├─ 发送 RoomInfoEvt 给新玩家（完整房间信息）
   │   └─ SendRoomInfo(playerId, roomId)
   │       ├─ 收集房间信息
   │       │   ownerId = GetRoomOwnerId(roomId)
   │       │   settings = GetRoomSettings(roomId)
   │       │   members = GetRoomMembers(roomId)
   │       │   readyPlayers = GetReadyPlayers(roomId)
   │       │
   │       ├─ 构造 RoomInfoEvt
   │       │   players = members.Select(pid => new RoomPlayerInfo {
   │       │       PlayerId = pid,
   │       │       Seat = GetSeatInRoom(pid, roomId),
   │       │       IsReady = readyPlayers.Contains(pid)
   │       │   })
   │       │
   │       └─ SendEventToClient(clientId, route, evt)
   │           └─ 路由: RoutesDefs.Events.RoomInfo
   │
   └─ 返回 RoomJoinResp {RoomId, Seat}
   ↓
4. ServerRoomCore.JoinRoom()
   ├─ lock (_roomLock)  // 线程安全
   │
   ├─ 检查玩家是否已在目标房间
   │   if (_playerToRoom[playerId] == roomId):
   │       return true  // 幂等性
   │
   ├─ 检查房间是否存在
   │   if (!_roomsById.TryGetValue(roomId, out room)):
   │       return false
   │
   ├─ 如果玩家在其他房间，先离开旧房间
   │   if (_playerToRoom.TryGetValue(playerId, out oldRid)):
   │       oldRoom.RemovePlayer(playerId)
   │       _playerToRoom.Remove(playerId)
   │       if (oldRoom.Players.Count == 0):
   │           _roomsById.Remove(oldRid)  // 删除空房间
   │
   ├─ 尝试将玩家添加到目标房间
   │   room.AddPlayer(playerId)
   │   └─ [进入 GameRoom.AddPlayer]
   │
   ├─ 更新玩家→房间映射
   │   _playerToRoom[playerId] = roomId
   │
   └─ return true
   ↓
5. GameRoom.AddPlayer()
   ├─ 验证玩家ID有效性
   │   if (playerId == null || playerId == ""): return false
   │
   ├─ 检查玩家是否已在房间
   │   if (Players.Contains(playerId)): return true
   │
   ├─ 检查房间是否已满
   │   if (IsFull()): return false  // Players.Count >= 4
   │
   ├─ 寻找可用座位
   │   for (seat = 0; seat < 4; seat++):
   │       if (!seatOccupied[seat]):
   │           selectedSeat = seat
   │           break
   │
   ├─ 分配座位
   │   seatOccupied[selectedSeat] = true
   │   playerSeats[playerId] = selectedSeat
   │   Players.Add(playerId)
   │
   └─ return true

准备状态触发游戏开始

1. SetPlayerReady() 完整流程
   ↓
   ServerRoomCore.SetPlayerReady(playerId, isReady)
   ├─ lock (_roomLock)
   │
   ├─ 获取玩家所在房间
   │   if (!_playerToRoom.TryGetValue(playerId, out roomId)): return false
   │   if (!_roomsById.TryGetValue(roomId, out room)): return false
   │
   ├─ 更新准备状态
   │   room.SetPlayerReady(playerId, isReady)
   │   └─ if (isReady):
   │           ReadyPlayers.Add(playerId)
   │       else:
   │           ReadyPlayers.Remove(playerId)
   │
   ├─ 检查开局条件
   │   if (room.IsFull() && ReadyPlayers.Count == 4 &&
   │       (State == WaitingForPlayers || State == Finished)):
   │       └─ [触发开局流程]
   │           ↓
   │       ┌─────────────────────────────────────┐
   │       │  开局流程 (KickOff)                  │
   │       ├─────────────────────────────────────┤
   │       │ 1. room.AssignInGameIds()           │
   │       │    ├─ GameId = Guid.NewGuid()       │
   │       │    ├─ 随机打乱玩家顺序               │
   │       │    └─ 分配 inGameId (0-3)           │
   │       │        playerIdToInGameId[pid] = id  │
   │       │        inGameIdToPlayerId[id] = pid  │
   │       │                                      │
   │       │ 2. room.KickOff()                   │
   │       │    ├─ 生成种子 seed = GenerateSeed()│
   │       │    ├─ 初始化 game = new Game {      │
   │       │    │     Length = 8,                 │
   │       │    │     Seed = seed,                │
   │       │    │     Kyoku = 0, Honba = 0,      │
   │       │    │     Scores = [25000, 25000,    │
   │       │    │               25000, 25000],   │
   │       │    │     Settings = Settings.Clone()│
   │       │    │   }                             │
   │       │    ├─ 初始化状态                     │
   │       │    │   State = ReadyToStart         │
   │       │    │   CurSeq = -1                   │
   │       │    │   kickoffPending = true         │
   │       │    │   __ss = Collecting             │
   │       │    └─ 初始化动作收集                 │
   │       │        canActs = [true,true,true,true]│
   │       │        currentReactions.Clear()      │
   │       │                                      │
   │       │ 3. 构造 RoomStartInfo                │
   │       │    startInfo = {                     │
   │       │        RoomId = roomId,              │
   │       │        GameId = room.GameId,         │
   │       │        PlayerInGameIds = mapping     │
   │       │    }                                 │
   │       └─────────────────────────────────────┘
   │           ↓
   ├─ 广播准备状态给所有玩家（同步）
   │   ServerNetworkFacade.BroadcastRoomReady(roomId, playerId, isReady)
   │   └─ 路由: RoutesDefs.Events.RoomReady
   │
   ├─ 如果开局，广播游戏开始事件（同步）
   │   if (startInfo != null):
   │       ServerNetworkFacade.BroadcastGameStarted(startInfo)
   │       ├─ 获取房间成员 members = GetRoomMembers(roomId)
   │       ├─ ResolveClientIds(members) → clientIds
   │       └─ ServerTransportHost.BroadcastListEvent(clients, route, evt)
   │           └─ 路由: RoutesDefs.Events.GameStarted
   │               负载: GameStartedEvt {
   │                   RoomId, GameId, PlayerInGameIds
   │               }
   │
   └─ return true

  ---
四、网络协议与路由定义

4.1 路由常量定义

文件: Assets/Scripts/Shared/Networking/Protocol/Routes.cs

public static class RoutesDefs {
// Request路由（需要Response）
public static class Lobby {
public const string RoomCreate = "lobby/room/create";
public const string RoomJoin = "lobby/room/join";
public const string RoomLeave = "lobby/room/leave";
public const string RoomReady = "lobby/room/ready";
public const string RoomSettingsUpdate = "lobby/room/settings/update";
}

      // Event路由（Fire-and-Forget）
      public static class Events {
          public const string RoomJoined = "lobby/room/joined";
          public const string RoomReady = "lobby/room/ready/state";
          public const string RoomSettingsChanged = "lobby/room/settings/changed";
          public const string RoomInfo = "lobby/room/info";
          public const string RoomLeft = "lobby/room/left";
          public const string GameStarted = "match/started";
      }
}

4.2 DTO定义

文件: Assets/Scripts/Shared/Networking/Protocol/LobbyDtos.cs

Request/Response DTOs

// 创建房间
public sealed class RoomCreateReq {
public string Name { get; set; }        // 房间名称
public string Settings { get; set; }    // MahjongSettings.ToJson()
}
public sealed class RoomCreateResp {
public string RoomId { get; set; }
public string Name { get; set; }
public string Settings { get; set; }
public string OwnerId { get; set; }     // 房主ID
}

// 加入房间
public sealed class RoomJoinReq {
public string RoomId { get; set; }
}
public sealed class RoomJoinResp {
public string RoomId { get; set; }
public int Seat { get; set; }           // 分配的座位号(0-3)，-1表示失败
}

// 离开房间
public sealed class RoomLeaveReq {
public string RoomId { get; set; }
}
public sealed class RoomLeaveResp {
public bool Ok { get; set; }
public string Msg { get; set; }
}

// 准备状态
public sealed class RoomReadyReq {
public string RoomId { get; set; }
public bool Ready { get; set; }
}
public sealed class RoomReadyResp {
public bool Ok { get; set; }
public string Msg { get; set; }
public bool Ready { get; set; }
}

// 房间设置更新（仅房主）
public sealed class RoomSettingsUpdateReq {
public string RoomId { get; set; }
public string Settings { get; set; }    // MahjongSettings.ToJson()
}
public sealed class RoomSettingsUpdateResp {
public bool Ok { get; set; }
public string Msg { get; set; }
}

Event DTOs

// 玩家加入房间事件（广播给房间内其他玩家）
public sealed class RoomJoinedEvt {
public string RoomId { get; set; }
public string PlayerId { get; set; }
public int Seat { get; set; }
}

// 准备状态变更事件（广播给房间内所有玩家）
public sealed class RoomReadyEvt {
public string RoomId { get; set; }
public string PlayerId { get; set; }
public bool Ready { get; set; }
}

// 房间设置变更事件（广播给房间内所有玩家）
public sealed class RoomSettingsChangedEvt {
public string RoomId { get; set; }
public string Settings { get; set; }
}

// 房间完整信息事件（发送给新加入的玩家）
public sealed class RoomInfoEvt {
public string RoomId { get; set; }
public string OwnerId { get; set; }
public string Settings { get; set; }
public List<RoomPlayerInfo> Players { get; set; }
}
public sealed class RoomPlayerInfo {
public string PlayerId { get; set; }
public int Seat { get; set; }
public bool IsReady { get; set; }
}

// 玩家离开房间事件（广播给房间内剩余玩家）
public sealed class RoomLeftEvt {
public string RoomId { get; set; }
public string PlayerId { get; set; }
public string NewOwnerId { get; set; }  // 如果房主离开，返回新房主ID
}

// 游戏开始事件（广播给房间内所有玩家）
public sealed class GameStartedEvt {
public string RoomId { get; set; }
public string GameId { get; set; }
public Dictionary<string, int> PlayerInGameIds { get; set; }  // PlayerId → InGameId(0-3)
}

  ---
五、关键设计模式与机制

5.1 MVP架构模式

Model (数据层)
├─ GameRoom (房间实体)
├─ MahjongSettings (游戏设置)
└─ LobbyPlayerInfo (玩家信息)

View (视图层)
├─ ILobbyView (接口)
│   ├─ 事件：ReadyButtonClicked, LeaveButtonClicked, ...
│   └─ 方法：RenderPlayers(), SetReadyState(), ShowMessage()
└─ 实际UI实现类（具体Unity组件）

Presenter (表示层)
└─ LobbyCore (ILobbyService)
├─ BindView(ILobbyView) → 绑定视图
├─ HandleXxxClicked() → 处理UI事件
├─ OnXxxReceived() → 处理网络事件
└─ NotifyPlayersChanged() → 通知View更新

优势:
- 解耦: View不依赖具体数据结构，只通过接口通信
- 可测试: Presenter可独立测试（Mock View）
- 可复用: 同一Presenter可绑定不同View实现

5.2 事件驱动架构

客户端事件流:
用户操作 → View事件 → Presenter处理 → 网络请求 →
→ 服务器响应 → Presenter更新Model → 触发事件 → View刷新

服务器事件流:
客户端请求 → Handler处理 → Facade委托 → Core业务逻辑 →
→ 广播事件 → 所有客户端接收 → 各自更新本地状态

事件订阅机制:
// LobbyCore提供的事件
public event Action<IReadOnlyList<LobbyPlayerInfo>> LobbyPlayersChanged;
public event Action<MahjongSettings> RoomSettingsChanged;
public event Action<string> RoomOwnerChanged;

// View可订阅这些事件实现自动刷新
lobbyCore.LobbyPlayersChanged += (players) => {
UpdatePlayerList(players);
};

5.3 Request/Event双协议模式

Request (需要响应)
├─ 特点：需要等待服务器返回结果
├─ 实现：async/await + RouterClient.RequestAsync()
├─ 超时：5-8秒
└─ 用途：创建房间、加入房间、准备状态设置、设置更新

Event (即发即弃)
├─ 特点：单向推送，不等待响应
├─ 实现：TransportHost.SendEventToServer/Client()
├─ 超时：无
└─ 用途：状态广播、玩家加入通知、游戏开始通知

设计原则:
- 需要确认的操作 → Request（如加入房间需要知道座位号）
- 状态同步 → Event（如其他玩家准备状态变化）

5.4 线程安全机制

// ServerRoomCore使用锁保护共享数据
private readonly object _roomLock = new();

public bool JoinRoom(string playerId, string roomId) {
lock (_roomLock) {
// 所有房间操作都在锁内进行
if (_roomsById.TryGetValue(roomId, out var room)) {
// ...
}
}
}

主线程调度:
// 服务器收到Mjai动作后，调度到主线程处理
MainThreadDispatcher.Post(() =>
serverCore.Room.OnMjaiAction(playerId, mjaiEvent, expectedSeq, roomId)
);

5.5 幂等性设计

// 玩家重复加入同一房间返回成功（幂等）
public bool JoinRoom(string playerId, string roomId) {
if (_playerToRoom[playerId] == roomId) {
return true;  // 已经在房间内
}
// ...
}

// 玩家重复添加到房间返回成功
public bool AddPlayer(string playerId) {
if (Players.Contains(playerId)) {
return true;  // 已经在玩家列表中
}
// ...
}

5.6 房主转移机制

// 房主离开时自动转移权限
public string TransferOwnership() {
if (Players.Count == 0) {
OwnerId = null;
return null;
}

      var newOwner = Players.First();  // 选择第一个玩家
      OwnerId = newOwner;
      return newOwner;
}

广播新房主:
// RoomLeftEvt包含NewOwnerId字段
public sealed class RoomLeftEvt {
public string RoomId { get; set; }
public string PlayerId { get; set; }
public string NewOwnerId { get; set; }  // 如果房主离开，返回新房主
}

  ---
六、数据流图

6.1 玩家加入房间数据流

┌─────────┐  RoomJoinReq    ┌──────────────┐  JoinRoom()   ┌───────────────┐
│ Client  │ ───────────────>│  Facade      │ ─────────────>│  RoomCore     │
│ (UI)    │                 │ (Network)    │               │  (Business)   │
└─────────┘                 └──────────────┘               └───────────────┘
▲                             │                               │
│ RoomJoinResp                │ BroadcastRoomJoined          │ AddPlayer()
│ + RoomInfoEvt               │ + SendRoomInfo               │
└─────────────────────────────┴──────────────────────────────┘
│
▼
┌───────────────┐
│  GameRoom     │
│  (Entity)     │
└───────────────┘

6.2 准备触发开局数据流

┌─────────┐  SetReadyAsync  ┌──────────────┐  SetPlayerReady  ┌───────────────┐
│ Client  │ ───────────────>│  Facade      │ ────────────────>│  RoomCore     │
│ (UI)    │                 │ (Network)    │                  │  (Business)   │
└─────────┘                 └──────────────┘                  └───────────────┘
▲                             │                                  │
│ RoomReadyResp               │                                  │ if (4人全准备)
│ + RoomReadyEvt              │ BroadcastRoomReady               │
│ + GameStartedEvt            │ + BroadcastGameStarted           ▼
└─────────────────────────────┴──────────────────────────────────────────┐
│
┌───────────────┐   │
│  GameRoom     │◄──┘
│  - KickOff()  │
│  - AssignIds  │
│  - Init Game  │
└───────────────┘

  ---
七、关键时序图

7.1 完整房间流程时序图

客户端A                 客户端B                 服务器                  GameRoom
│                       │                       │                       │
│ CreateRoom            │                       │                       │
├──────────────────────────────────────────────>│ CreateRoom            │
│                       │                       ├──────────────────────>│
│                       │                       │                   new Room
│<──────────────────────────────────────────────┤                   AddPlayer(A)
│ RoomCreateResp        │                       │                       │
│                       │                       │                       │
│ JoinRoom(自动)        │                       │                       │
├──────────────────────────────────────────────>│ JoinRoom              │
│<──────────────────────────────────────────────┤                       │
│ RoomJoinResp          │                       │                       │
│ RoomInfoEvt           │                       │                       │
│                       │                       │                       │
│                       │ JoinRoom              │                       │
│                       ├──────────────────────>│ JoinRoom              │
│                       │                       ├──────────────────────>│
│                       │                       │                   AddPlayer(B)
│<────────────[广播]────┤<──────────────────────┤                       │
│ RoomJoinedEvt(B)      │ RoomJoinResp          │                       │
│                       │ RoomInfoEvt           │                       │
│                       │                       │                       │
│ SetReady(true)        │                       │                       │
├──────────────────────────────────────────────>│ SetPlayerReady        │
│                       │                       ├──────────────────────>│
│<──────────[广播]──────┼<──────────────────────┤                   ReadyPlayers.Add(A)
│ RoomReadyEvt(A,true)  │                       │                       │
│ RoomReadyResp         │                       │                       │
│                       │                       │                       │
│                       │ SetReady(true)        │                       │
│                       ├──────────────────────>│ SetPlayerReady        │
│                       │                       ├──────────────────────>│
│<──────────[广播]──────┼<──────────────────────┤                   ReadyPlayers.Add(B)
│ RoomReadyEvt(B,true)  │ RoomReadyResp         │                   if(IsFull && AllReady)
│                       │                       │                       ├─ AssignInGameIds
│                       │                       │                       ├─ KickOff
│                       │                       │                       └─ InitGame
│<──────────[广播]──────┼<──────────────────────┤                       │
│ GameStartedEvt        │ GameStartedEvt        │                       │
│                       │                       │                       │
[进入对局Match流程]      [进入对局Match流程]      │                       │

  ---
八、异常处理与边界情况

8.1 房间满员处理

// GameRoom.AddPlayer()
if (IsFull()) {
Debug.LogError("Room is full (4/4 players)");
return false;
}
客户端表现: 显示"房间已满"错误消息

8.2 重复加入处理

// GameRoom.AddPlayer()
if (Players.Contains(playerId)) {
return true;  // 幂等：已在房间内，返回成功
}

8.3 房主离开处理

// ServerRoomCore.LeaveRoomWithOwnerTransfer()
if (wasOwner && room.Players.Any()) {
newOwnerId = room.TransferOwnership();
BroadcastRoomLeft(roomId, playerId, newOwnerId);
}
客户端表现:
- 接收RoomLeftEvt
- 更新currentOwnerId
- 触发RoomOwnerChanged事件
- UI显示新房主

8.4 空房间删除

// ServerRoomCore.LeaveRoom()
if (!room.Players.Any()) {
_roomsById.Remove(rid);  // 自动删除空房间
}

8.5 断线重连处理

// ServerNetworkFacade.OnClientDisconnected()
public void OnClientDisconnected(ulong clientId) {
if (clientIdToPlayerId.TryGetValue(clientId, out var playerId)) {
RemovePlayer(playerId);
serverCore.Room.PlayerDisconnect(playerId);
BroadcastPlayerStatus(new PlayerStatusDto {
PlayerId = playerId,
Online = false
});
}
}
ServerRoomCore.PlayerDisconnect():
if (room.State == WaitingForPlayers || room.State == ReadyToStart) {
room.RemovePlayer(playerId);  // 等待中直接移除
} else {
// 对局中保留玩家（预留重连逻辑）
}

8.6 非房主修改设置

// LobbyCore.UpdateRoomSettingsAsync()
if (currentOwnerId != status.SelfPlayerId) {
return (false, "只有房主可以修改设置");
}

// GameRoom.UpdateSettings()
if (requesterId != OwnerId) {
return false;
}

8.7 游戏中修改设置

// GameRoom.UpdateSettings()
if (State != WaitingForPlayers && State != Finished) {
return false;  // 游戏中不可修改
}

  ---
九、性能优化与设计亮点

9.1 性能优化

1. 线程锁粒度控制: ServerRoomCore只在必要的房间操作时加锁
2. 事件批量处理: BroadcastListEvent批量发送给多个客户端
3. 快照机制: LobbyCore.snapshot避免每次都重新构造列表
4. 主线程调度: 网络事件通过MainThreadDispatcher.Post调度，避免线程冲突

9.2 设计亮点

1. 完整的房主转移机制: 房主离开自动转移给第一个玩家
2. 幂等性设计: 重复加入房间、重复准备等操作安全
3. 事件驱动UI更新: View订阅事件自动刷新，无需手动调用
4. Request/Event分离: 根据需求选择协议，提高网络效率
5. 完整的房间信息推送: 新玩家加入时立即获得完整房间状态
6. 座位自动分配: 服务器自动管理座位，客户端无需关心
7. 防重复请求: readyRequestInFlight标志防止连点准备按钮
8. 房间设置克隆: MahjongSettings.Clone()防止引用修改污染

  ---
十、总结

10.1 系统特点

- 完整的MVP架构: View、Presenter、Model职责清晰
- 双协议网络设计: Request用于确认性操作，Event用于状态同步
- 线程安全: 服务器核心数据有锁保护
- 事件驱动: UI自动响应数据变化
- 幂等性: 重复操作安全可靠
- 房主转移: 房间管理完整流畅
- 完整的生命周期: 从创建房间到游戏开始全流程覆盖

10.2 调用链路总结

用户操作 → ILobbyView事件 → LobbyCore.HandleXxx()
→ ClientNetworkFacade.XxxAsync()
→ RouterClient.RequestAsync()
→ [网络传输]
→ XxxHandler.HandleAsync()
→ ServerNetworkFacade.Xxx()
→ ServerRoomCore.Xxx()
→ GameRoom.Xxx()
→ [广播Event]
→ ClientNetworkFacade.OnXxx()
→ LobbyCore.OnXxx()
→ NotifyPlayersChanged()
→ View.RenderPlayers()

10.3 关键文件清单

客户端:
- LobbyCore.cs (420行) - 核心Presenter+Service
- ILobbyView.cs - View接口定义
- ILobbyService.cs - Service接口定义
- ClientNetworkFacade.cs (282行) - 网络抽象层

服务端:
- ServerNetworkFacade.cs (512行) - 服务端网络抽象
- ServerRoomCore.cs (529行) - 房间管理核心
- GameRoom.cs (540行) - 单个房间实体
- RoomHandlers.cs (103行) - Request处理器集合
- CreateRoomHandler.cs (68行) - 创建房间处理器

共享:
- LobbyDtos.cs (203行) - 所有DTO定义
- Routes.cs (49行) - 路由常量定义

这套Lobby系统设计完整、健壮，支持房间管理、玩家准备、房主转移、设置修改等全部功能，并通过事件驱动实现了流畅的UI响应机制。

