# 网络系统设计与使用指南

本文档面向团队成员，用于快速理解并正确使用当前项目的网络层。内容覆盖架构角色、消息类型、端到端信息流、断线重连、以及编码规范与示例。

## 总览（Components）

- WebSocketTransport（实现 `INetworkTransport`）
  - 职责：纯粹的 IO 层，负责启动/连接、收发文本帧、心跳保活、断线回调。
  - 位置：`Assets/Scripts/Shared/Networking/WebSocketTransport.cs`

- MessageRouter（路由与请求-应答配对）
  - 职责：
    - 解析入站 JSON 为 `Envelope`，按 `route` 分发到 `IMessageHandler`。
    - 维护请求-应答配对（`requestId` 与 `_pending`）。
    - 提供内部事件发送辅助（已标注 EditorBrowsable(Never)）。
  - 位置：`Assets/Scripts/Shared/Networking/Protocol/MessageRouter.cs`

- RouterClient（客户端发起 Request 的轻量封装）
  - 职责：面向业务的 Request/Response API：`RequestAsync<TReq, TResp>`；事件简化：`PublishAsync`（fire-and-forget）。
  - 位置：`Assets/Scripts/Shared/Networking/Protocol/RouterClient.cs`

- TransportHost（承载层：MonoBehaviour）
  - 客户端：`ClientTransportHost`
    - 职责：持有 `WebSocketTransport` 与 `MessageRouter`；注册断线回调；断线重建与重注册；统一事件上行入口。
  - 服务端：`ServerTransportHost`
    - 职责：持有 `WebSocketTransport` 与 `MessageRouter`；统一事件下行的单播/广播入口；断线通知业务。
  - 位置：
    - `Assets/Scripts/Client/Networking/ClientTransportHost.cs`
    - `Assets/Scripts/Server/Networking/ServerTransportHost.cs`

- NetworkFacade（网关：MonoBehaviour）
  - 客户端：`ClientNetworkFacade`
    - 职责：
      - 对上层暴露 `Api`（`RouterClient`）。
      - 作为“入站终点”，实现 `IClientNetworkHandler`，将 Handler 的结果转发给 `ClientGameCore`。
      - 负责装配客户端 Handler（`RegisterHandlers`）。
  - 服务端：`ServerNetworkFacade`
    - 职责：
      - 维护 `playerId ↔ clientId` 映射。
      - 作为“入站终点”，被服务端 Handler 调用，再转业务核心 `ServerGameCore`。
      - 对上层（核心）暴露统一的下行广播/单播 API（通过 Host 发送）。
      - 负责装配服务端 Handler（`RegisterHandlers`）。

- Handlers（消息处理器）
  - 职责：解包 `Envelope.Payload`，调用 Facade 的业务入口（客户端/服务端对称）。
  - 位置：
    - 客户端：`Assets/Scripts/Client/Networking/ClientForwardHandlers.cs`
    - 服务端：`Assets/Scripts/Server/Handlers/*.cs`

- 游戏核心（Core）
  - 客户端：`ClientGameCore` 实现 `IClientNetworkHandler`，处理 UI/客户端游戏状态。
  - 服务端：`ServerGameCore` 实现具体领域逻辑（注册、登录、对局、房间等）。

- 协议与常量
  - `Envelope`、`MsgType`、`ErrObj`：`Assets/Scripts/Shared/Networking/Protocol/Envelope.cs`
  - `RoutesDefs`：统一路由常量，包含 `Events.Mjai`、`Events.Heartbeat` 等。
  - DTO：`Assets/Scripts/Shared/Networking/Protocol/*.cs`

## 消息类型（Request vs Event）

- Request（请求-应答）
  - 特性：有 `requestId`；Router 维护 `_pending`；服务端 Handler 通过 `MessageRouter.Reply(...)` 原路应答。
  - 使用场景：需要确定的业务结果/错误，如登录、注册、创建房间等。

- Event（单向事件）
  - 特性：无应答；只做通知或上报。
  - 使用场景：心跳、Mjai 事件、玩家在线状态广播等。

选择建议：能确定结果、需要超时控制 → Request；仅告知/同步 → Event。

### RouterClient 的“简化路线”（Request 专用）

- 定位：针对 Request/Response，提供最小依赖的调用方式。
- 路线与特点：
  - 只依赖 `MessageRouter + WebSocketTransport`，不经过 Host 与 Facade（因为不涉及会话映射、广播等）。
  - `RequestAsync<TReq,TResp>`：内部使用 `MessageRouter.SendRequestAsync`，自动生成 `requestId`、登记 `_pending`、处理超时与反序列化。
  - 适用：登录/注册/房间创建/查询等需要响应的数据类操作。
  - 不适用：
    - 服务器下行（Server → Client）不走 RouterClient；
    - 客户端上报事件（Event）建议用 `ClientTransportHost.SendEventToServer` 或 `Api.PublishAsync`；
    - 与 `clientId/playerId` 绑定、单播/广播等场景（交由 Facade/Host）。

示例：

```csharp
// 典型请求（带超时与取消）
using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(8));
var (ok, data, err) = await ClientNetworkFacade.Instance.Api
    .RequestAsync<LoginReq, LoginResp>(RoutesDefs.Lobby.Login, req, TimeSpan.FromSeconds(8), cts.Token);
if (!ok) Debug.LogError(err?.Msg);
```

## 端到端信息流（时序）

- 客户端 Request（UI → 业务请求 → 服务端应答）
  1) UI / Core → `ClientNetworkFacade.Api.RequestAsync(route, req)`
  2) `MessageRouter.SendRequestAsync` 生成 `Envelope{type=Request}`，登记 `_pending[requestId]`，经 `WebSocketTransport.SendToServer` 发送。
  3) 服务端 `Transport → Router → Handler`，执行业务 → `MessageRouter.Reply`。
  4) 客户端 `Transport → Router`，匹配 `_pending`，完成 await，返回数据/错误。

- 客户端 Event 上行（客户端 → 服务端）
  1) Core / Facade → `ClientTransportHost.SendEventToServer(route, payload)`（或 `RouterClient.PublishAsync`）。
  2) `MessageRouter.SendEventToServer` 包装 `Envelope{type=Event}`，经 `WebSocketTransport.SendToServer` 发送。
  3) 服务端 `Transport → Router → Handler → ServerNetworkFacade → ServerGameCore`（无应答）。

- 服务端 Event 下行（服务端 → 客户端）
  1) `ServerGameCore/ServerNetworkFacade` 触发 → `ServerTransportHost.SendEventToClient/BroadcastEvent`。
  2) `MessageRouter.SendEventToClient/BroadcastEvent` 包装 `Envelope{type=Event}`，经传输发送。
  3) 客户端 `Transport → Router → ClientForwardHandlers → ClientNetworkFacade → ClientGameCore`。

固定链路（对称性）
- 出站：`Facade → Host(TransportHost) → Router(MessageRouter) → Transport`
- 入站：`Transport → Router → Handler → Facade → Core`

### 时序图（Mermaid）

```mermaid
sequenceDiagram
  autonumber
  participant UI as UI / Core
  participant CFA as ClientNetworkFacade
  participant CH as ClientTransportHost
  participant MR as MessageRouter (Client)
  participant WT as WebSocketTransport (Client)
  participant WTS as WebSocketTransport (Server)
  participant MRS as MessageRouter (Server)
  participant HND as Server Handlers
  participant SFA as ServerNetworkFacade
  participant SC as ServerGameCore

  Note over UI,SC: Request（登录/注册/创建房间）
  UI->>CFA: Api.RequestAsync(route, req)
  CFA->>MR: SendRequestAsync(route, req)
  MR->>WT: SendToServer(Envelope{Request})
  WT-->>WTS: WS Send(Text)
  WTS->>MRS: OnRawMessageAsync(json)
  MRS->>HND: Dispatch by route
  HND->>SFA: 调用业务入口
  SFA->>SC: 领域处理
  HND-->>MRS: Reply(payload/err)
  MRS->>WTS: Send(Response)
  WTS-->>WT: WS Send(Text)
  WT->>MR: OnRawMessageAsync(json)
  MR-->>CFA: 完成 pending(requestId)
  CFA-->>UI: await 返回 TResp/Err

  Note over SC,UI: Event（心跳/Mjai/玩家状态）
  SC->>SFA: 触发事件
  SFA->>WTS: Broadcast/SendEvent(route, payload)
  WTS-->>WT: WS Send(Text)
  WT->>MR: OnRawMessageAsync(json)
  MR->>CFA: 派发到 ClientForwardHandlers
  CFA->>UI: 转发到 ClientGameCore
```

## 可靠事件流（Mjai，多房间）

- 目标：游戏事件强一致、不可丢、可补发，支持多房间并行。
- 语义：至少一次传输 + 客户端去重裁剪，达到“至多一次应用”。
- 基本规则：
  - 客户端动作上送必须是 Request，并携带 `ExpectedSeq = lastAppliedSeq + 1`。
  - 服务端按房间维护单调递增 `Seq` 与事件日志 `Log`（带 `BaseSeq` 作为日志偏移，避免无界增长）。
  - 服务端下行广播为批 `MjaiBatchDto{RoomId, FromSeq, ToSeq, JsonEvents}`。
  - 客户端处理批：
    - 若 `FromSeq == lastAppliedSeq + 1`，直接按序应用整个批；
    - 若 `FromSeq <= lastAppliedSeq < ToSeq`，自动裁剪前缀，应用未应用的尾部；
    - 若 `FromSeq > lastAppliedSeq + 1`，先发 `Sync(from=lastAppliedSeq)` 拉齐缺口；
    - 若 `ToSeq <= lastAppliedSeq`，视为重复包，丢弃。
  - 应用完成立即发送 `MjaiAck{LastSeq}`（当前不与心跳合并，不做节流）。
  - 至少一次送达：服务端按客户端 ACK 进行超时重发（当前每 2 秒扫描），重发批与 `ToSeq` 在同一锁内构造，避免载荷/元数据不一致。
  - 安全：`MjaiSync` 仅对房间成员返回增量，非成员返回空批。
  - 注意：房间与加入/离开（Join/Leave）路由存在（`RoutesDefs.Lobby.RoomJoin`、`RoutesDefs.Events.RoomJoined` 等），但 Handler 尚未实现；当前暂由首次动作/登录触发加入成员集合。

### 路由与 DTO

- Client → Server：
  - `RoutesDefs.InGame.MjaiAction`（Request）: `MjaiActionReq{RoomId, ExpectedSeq, ActionJson}` → `MjaiActionResp{Ok, Msg, NewSeq}`
  - `RoutesDefs.InGame.MjaiAck`（Publish）：`MjaiAckReq{RoomId, LastSeq}`
  - `RoutesDefs.InGame.MjaiSync`（Request）：`MjaiSyncReq{RoomId, FromSeq}` → `MjaiBatchDto`
- Server → Client：
  - `RoutesDefs.Events.Mjai`（Event）：`MjaiBatchDto{RoomId, FromSeq, ToSeq, List<string> JsonEvents}`

### 多房间实现要点

- 服务端按 `roomId` 维护 `RoomState{Seq, BaseSeq, Log, Members, AckSeq, Status}`；其中 `Members` 与 `AckSeq` 基于 `playerId` 维护（而非 `clientId`）。
- 广播与补发：按房间成员列表（playerId），映射到当前在线的 `clientId` 发送；离线玩家被跳过但不移除。
- 断线处理：
  - 若房间 `Status=Waiting`（等待阶段）：掉线玩家将从 `Members` 与 `AckSeq` 移除（被踢出房间）。
  - 若房间 `Status=InGame`（进行阶段）：不移除，保留成员与 ACK，重连后可继续；房间按 `playerId → clientId` 映射向在线端补发。
- 清理策略：当所有“在线成员”的 ACK 均 ≥ 某序号 `minAck` 时，执行
  - `removeCount = minAck - BaseSeq`，从 `Log` 头部 `RemoveRange(0, removeCount)`；
  - 将 `BaseSeq += removeCount`，维持 `Log[0]` 对应序号 `BaseSeq + 1`；
  - 所有切片索引统一使用 `start = from - BaseSeq`。

### 客户端处理要点

- 维护 `lastAppliedSeq` 与 `currentRoomId`。
- 批处理三分支：相邻 → 全量应用；部分重叠 → 裁剪尾部应用；缺口 → 先 Sync。
- 重复包丢弃；应用完成立即发送 `MjaiAckReq`（当前不与心跳合并，不做节流）。

### 重连逻辑

- 客户端：`ClientTransportHost` 自动重连后会重新注册处理器，并主动调用 `TriggerMjaiSyncAsync()` 发起 `MjaiSyncReq{FromSeq=lastAppliedSeq}` 拉齐缺失事件。
- 服务端：由于房间成员与 ACK 按 `playerId` 维持，断线期间成员状态保留；玩家重新登录后 `playerId → clientId` 映射刷新，房间定时重发即可把缺失事件推送给该玩家（若尚未登录，客户端的主动 Sync 亦可拿到增量）。

### 领域校验

- 动作先由 `ServerGameCore.ValidateAndApplyAction(...)` 校验，合法才分配序号并广播，且返回 `MjaiActionResp.Ok=true`；否则拒绝。
- 后续可在该方法中实现完整麻将规则、回放事件生成等。

> 说明：客户端也保持对称结构（Handler 调 Facade，再转 Core），尽管理论上可以直接调 Core。

### 可靠性与安全性补充

- 可靠性：
  - 传输层采用“至少一次”语义；
  - 客户端基于 `FromSeq/ToSeq` 与 `lastAppliedSeq` 的裁剪与去重，保证“至多一次应用”；
  - 服务端重发批构造在同一锁内完成，确保 `JsonEvents.Count == ToSeq - (FromSeq - 1)` 对齐。
- 安全性：
  - `MjaiSync` 仅对房间成员返回增量（服务端校验 `senderId → playerId ∈ room.Members`）；
  - ACK 为事件（无应答），服务器不回包，降低噪声。

## 断线重连与处理器重注册（客户端）

- 断线回调：`ClientTransportHost` 在 `Awake` 中注册 `RegisterDisconnectHandler(OnDisconnected)`。
- 重连流程：
  1) Dispose 旧 Transport；
  2) 重建 Transport 并挂回现有 Router；
  3) `router.ClearHandlers()` → `ClientNetworkFacade.RegisterHandlers(router)` 重新注册；
  4) 刷新 `Api = new RouterClient(transport, router)`；
  5) `StartClient(uri)` 重新连接。

## 编码规范（Do & Don’t）

- 路由常量：
  - 使用 `RoutesDefs`，禁止硬编码字符串（如 `"mjai/events"`）。

- 处理器注册：
  - 统一在 Facade 中实现 `RegisterHandlers(...)`，由 Host 调用。

- Request 使用：
  - 客户端通过 `ClientNetworkFacade.Api.RequestAsync<TReq,TResp>(route, req, timeout, ct)`。
  - 服务端 Handler 使用 `MessageRouter.Reply(transport, senderId, reqEnv, respObj, ok: true/false)`。

- Event 使用：
  - 客户端上行：`ClientTransportHost.SendEventToServer(route, payload)` 或 `RouterClient.PublishAsync(route, payload)`。
  - 服务端下行：`ServerTransportHost.SendEventToClient(clientId, route, payload)` 或 `BroadcastEvent(route, payload)`。
  - 注意：`MessageRouter.SendEventToXxx` 方法已标注 `EditorBrowsable(Never)`，请只通过 Host/RouterClient 间接调用。

- Facade 职责：
  - 服务端 Facade 维护 `playerId ↔ clientId` 映射；作为入站终点与下行 API 的网关。
  - 客户端 Facade 对称存在：作为入站终点与装配者，对上暴露 `Api`，对下装配 Handler 与转发至 Core。

- Host 职责：
  - 不承载业务处理。仅：生命周期、断线重连、处理器装配、统一事件发送入口。

## 示例（代码片段）

- 客户端：登录（Request）

```csharp
// AuthCore.cs
var req = new LoginReq { Username = u, PasswordMD5 = HashUtil.Md5(pwd) };
var api = ClientNetworkFacade.Instance.Api;
var (ok, data, err) = await api.RequestAsync<LoginReq, LoginResp>(
    RoutesDefs.Lobby.Login, req, TimeSpan.FromSeconds(8), ct);
if (!ok) { /* 显示 err.Msg */ }
```

- 客户端：发送心跳（Event）

```csharp
ClientNetworkFacade.Instance.SendHeartbeat(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
// 或：await ClientNetworkFacade.Instance.Api.PublishAsync(RoutesDefs.Events.Heartbeat, ts);
```

- 服务端：Login 处理并应答（Handler + Facade + Reply）

```csharp
// LoginHandler.cs
var req = ((env.Payload as JObject) ?? new JObject()).ToObject<LoginReq>() ?? new LoginReq();
var resp = facade.Login(senderId, req);
MessageRouter.Reply(transport, senderId, env, resp, ok: true);
```

- 服务端：广播玩家状态（Event）

```csharp
// ServerNetworkFacade.cs
public void BroadcastPlayerStatus(PlayerStatusDto status)
{
    ServerTransportHost.Instance.BroadcastEvent(
        RoutesDefs.Events.PlayerStatus, JToken.FromObject(status));
}
```

- 客户端：入站事件处理（Handler → Facade → Core）

```csharp
// ClientForwardHandlers.cs
public IEnumerable<string> Routes => new[] { RoutesDefs.Events.Heartbeat };
public Task<bool> HandleAsync(int senderId, Envelope env, CancellationToken ct)
{
    if (long.TryParse(env.Payload?.ToString(), out var ts))
        facade?.OnHeartbeatReceived(ts);
    return Task.FromResult(true);
}
```

## 结构与依赖关系（简图）

```
出站: Facade → Host → Router → Transport → (Wire)
入站:        Transport → Router → Handler → Facade → Core
```

- Client/Server 对称：
  - Client 出站：`ClientNetworkFacade → ClientTransportHost` …
  - Server 入站：`ServerTransportHost → Router → Server Handlers → ServerNetworkFacade → ServerGameCore`

## 常见问题（FAQ）

- Q: 为什么需要 Host？
  - A: 它是 Transport 的生命周期与跨切面承载层，负责断线重连、处理器重注册、统一事件入口；避免把这些非功能性逻辑散落到 Facade/Router/业务代码里。

- Q: 为什么客户端也保留 Facade？
  - A: 保障对称与可维护性：入站终点一致，装配位置一致，对上统一暴露 Api；虽然客户端可以直达 Core，但统一经 Facade 更清晰。

- Q: 能否直接调用 `MessageRouter.SendEventToXxx`？
  - A: 不建议。它们标注了 `EditorBrowsable(Never)`，请通过 Host/RouterClient 使用（团队规范要求）。

## 参考文件

- 传输：`Assets/Scripts/Shared/Networking/WebSocketTransport.cs`
- 路由：`Assets/Scripts/Shared/Networking/Protocol/MessageRouter.cs`
- 请求客户端：`Assets/Scripts/Shared/Networking/Protocol/RouterClient.cs`
- 客户端承载：`Assets/Scripts/Client/Networking/ClientTransportHost.cs`
- 服务端承载：`Assets/Scripts/Server/Networking/ServerTransportHost.cs`
- 客户端网关：`Assets/Scripts/Client/Networking/ClientNetworkFacade.cs`
- 服务端网关：`Assets/Scripts/Server/Networking/ServerNetworkFacade.cs`
- 客户端处理器：`Assets/Scripts/Client/Networking/ClientForwardHandlers.cs`
- 服务端处理器：`Assets/Scripts/Server/Handlers/*.cs`
- 协议常量与 DTO：`Assets/Scripts/Shared/Networking/Protocol/*.cs`

---
如需在项目中新增网络能力，请先阅读本指南并按照“编码规范”与“示例”进行落地；如需调整架构职责或引入新消息类型，请先与维护者评审达成一致。
