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
    - 职责：持有 `WebSocketTransport` 与 `MessageRouter`；注册断线回调；统一事件上行入口；断线时转发到 Facade，由 Core 切回登录界面（不自动重连）。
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
    - 服务端：`Assets/Scripts/Server/Handlers/` （多个独立处理器文件）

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

备注：`MsgType.Response` 仅用于完成请求配对（pending），不再分发给 handlers；handlers 只处理 Request 和 Event。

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

## Mjai事件

Mjai 事件以 `MjaiBatchDto` 形式通过 `RoutesDefs.Events.Mjai` 下行，批次包含 `FromSeq`、`ToSeq` 及 `JsonEvents`。
客户端在应用完批次后取 `ToSeq = P`，并通过 `RoutesDefs.InGame.MjaiAction` 发送 `MjaiActionReq`（`ExpectedSeq = P+1`）。
服务器收齐四家 `P+1` 后交由核心处理，可能生成连续 `MjaiBatchDto` 并通过 `BroadcastMjaiBatch(roomId, batch)` 分别下发给房间内玩家。
无需 ACK，TCP 已保证可靠性；断线时可向 `RoutesDefs.InGame.MjaiSync` 发送 `MjaiSyncReq` 请求从指定序号补发。

#### 当前实现状态：
- **MjaiActionHandler**：已实现，处理客户端Mjai动作事件
- **MjaiSyncHandler**：已实现，处理Mjai同步请求  
- **ServerNetworkFacade.SendMjaiBatch**：已实现，向指定玩家发送Mjai事件批次
- **ServerGameCore**：预留了Mjai相关接口，核心逻辑待完善
- **序列支持**：支持事件序号机制，保证事件顺序性

## Toggle状态管理

新增了麻将游戏中的玩家toggle状态管理功能，支持理（Li）、和（Hu）、鸣（Ming）、切（Qie）四种状态的设置和获取。

### Toggle路由和DTO
- **路由定义**：在`RoutesDefs.InGame`中定义
  - `{Type}Set`: 设置状态（如`match/li/set`）
  - `{Type}Get`: 获取状态（如`match/li/get`）
- **DTO定义**：`ToggleDto`包含简单的`On`布尔属性

### Toggle处理器
每个状态都有对应的Set和Get处理器：
- **Set处理器**：如`LiSetHandler`，接收`ToggleDto`，调用`ServerGameCore`设置状态
- **Get处理器**：如`LiGetHandler`，查询状态并通过`MessageRouter.Reply`返回响应

### 服务端实现
- **ServerGameCore**：维护四个`Dictionary<string, bool>`字段存储每个玩家的toggle状态
  - `_li`: 理状态（立直相关）
  - `_hu`: 和状态（胡牌相关）  
  - `_ming`: 鸣状态（鸣牌/副露相关）
  - `_qie`: 切状态（切牌相关）
- **ServerNetworkFacade**：提供统一的Set/Get接口，处理playerId映射

### 使用示例
```csharp
// 客户端设置理状态
var req = new ToggleDto { On = true };
await ClientNetworkFacade.Instance.Api.RequestAsync<ToggleDto, ToggleResp>(
    RoutesDefs.InGame.LiSet, req, timeout, ct);

// 客户端查询理状态  
var (ok, data, err) = await ClientNetworkFacade.Instance.Api.RequestAsync<EmptyReq, ToggleDto>(
    RoutesDefs.InGame.LiGet, new EmptyReq(), timeout, ct);
```

## 断线处理（客户端）

- 断线回调：`ClientTransportHost` 在 `Awake` 中注册 `RegisterDisconnectHandler(OnDisconnected)`。
- 处理逻辑：不自动重连；转发到 `ClientNetworkFacade.OnTransportDisconnected()`，再由 `ClientGameCore.OnNetworkDisconnected()` 切回登录界面，等待网络恢复与用户重新登录。

注：应用层心跳目前尚无业务实现；传输层心跳负责连接保活与超时裁决。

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
- 服务端处理器：
  - `Assets/Scripts/Server/Handlers/LoginHandler.cs` - 登录认证
  - `Assets/Scripts/Server/Handlers/RegisterHandler.cs` - 用户注册
  - `Assets/Scripts/Server/Handlers/CreateRoomHandler.cs` - 房间创建
  - `Assets/Scripts/Server/Handlers/RoomHandlers.cs` - 房间加入/离开
  - `Assets/Scripts/Server/Handlers/EventHandlers.cs` - Mjai和心跳事件
  - `Assets/Scripts/Server/Handlers/ForwardHandlers.cs` - Mjai同步处理器
  - `Assets/Scripts/Server/Handlers/ToggleHandlers.cs` - Toggle状态管理处理器（Li/Hu/Ming/Qie）
- 协议常量与 DTO：`Assets/Scripts/Shared/Networking/Protocol/*.cs`

---
如需在项目中新增网络能力，请先阅读本指南并按照“编码规范”与“示例”进行落地；如需调整架构职责或引入新消息类型，请先与维护者评审达成一致。
