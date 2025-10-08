# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## CRITICAL: Always Read Design Documentation First

**Before starting any task, you MUST read the relevant design documentation in `Assets/DesignNotes/`**. This contains critical architectural decisions, implementation patterns, and requirements that must be followed.

### Required Reading Areas:

1. **Network Architecture** (`Assets/DesignNotes/Networking.md`)
   - Network layer architecture and responsibilities
   - Request vs Event message patterns
   - Reliable event flow implementation
   - Facade vs TransportHost usage patterns
   - Multi-room implementation details

### Implementation Mandates:

- **Never skip design documentation review**
- **Follow established patterns from design notes**
- **Use specified routes, DTOs, and message flows**
- **Adhere to architectural separation (Facade → Host → Router → Transport)**
- **Implement proper error handling and reliability mechanisms**

### Task Workflow:

1. **READ** relevant design documentation first
2. **UNDERSTAND** the established patterns and requirements
3. **IMPLEMENT** following the documented approach
4. **VERIFY** compliance with design specifications

## Language Preference

**When communicating with users, prefer using Chinese (中文)** for all conversations, explanations, and documentation unless specifically requested otherwise in English.

- Use Chinese when communicating with users
- Code comments and documentation should also be in Chinese
- Technical terms can remain in English with explanations in Chinese
- If users explicitly request English, follow their requirements

## Project Overview

This is a Unity 6000.0.48f1 project implementing a Japanese Mahjong (Riichi Mahjong) game. The project follows a client-server architecture with MVP pattern implementation and uses a custom WebSocket-based networking layer.

## Development Environment

- **Unity Version**: 6000.0.48f1
- **Language**: C#
- **Build Target**: Windows (currently)
- **Networking**: Custom WebSocket-based networking layer with Request/Event message patterns
- **UI Framework**: Unity UGUI
- **Pipeline**: Universal Render Pipeline (URP)

## Key Packages and Dependencies

From `Packages/manifest.json`:
- `com.unity.netcode.gameobjects`: 2.4.3 (Available but not used - custom WebSocket implementation used instead)
- `com.unity.inputsystem`: 1.14.0 (Modern input handling)
- `com.unity.render-pipelines.universal`: 17.0.4 (URP)
- `com.unity.test-framework`: 1.5.1 (Unit testing)
- `com.unity.ai.navigation`: 2.0.7 (NavMesh for pathfinding)
- `com.unity.cinemachine`: 3.1.4 (Camera system)

## Architecture Overview

### Project Structure

```
Assets/Scripts/
├── Client/                 # Client-side code
│   ├── Bootstrap/         # Client initialization and game state
│   │   ├── AuthCore.cs           # Authentication service and presenter (merged)
│   │   ├── ClientGameStatus.cs  # Game state management
│   │   └── DontDestroy.cs       # Persistent object management
│   ├── UI/               # User interface components
│   │   ├── Objects/      # UI objects (PlayerTehaiView, TileView, TableView, etc.)
│   │   │   ├── Interfaces/ # UI interface definitions
│   │   │   │   ├── IPlayerTehaiView.cs  # Player hand view interface
│   │   │   │   ├── ITableView.cs         # Table view interface
│   │   │   │   ├── IKawaView.cs          # Discard area view interface
│   │   │   │   ├── IYamaView.cs          # Wall view interface
│   │   │   │   └── IMeldStripLayout3D.cs # Meld layout interface
│   │   │   ├── FuuroView/ # Meld view components
│   │   │   │   ├── AnKanView.cs     # Concealed kan view
│   │   │   │   ├── MinKanView.cs    # Melded kan view
│   │   │   │   └── PonView.cs       # Pon meld view
│   │   │   ├── PlayerTehaiView.cs   # Main player hand display (MVP View)
│   │   │   ├── TileView.cs          # Individual tile component
│   │   │   ├── TableView.cs          # Main table view managing all UI
│   │   │   ├── KawaView.cs          # Discard tile area
│   │   │   ├── YamaView.cs          # Wall (draw pile) view
│   │   │   ├── TileFace.cs          # Tile face orientation management
│   │   │   ├── TileAtlasDB.cs       # Tile sprite database
│   │   │   ├── WorldMeasureUtil.cs  # World space measurement utilities
│   │   │   ├── MeldView3D.cs        # 3D meld view base
│   │   │   └── MeldStripLayout3D.cs # Meld strip layout manager
│   │   └── Timers/       # Timer management
│   │       ├── ClientTimerManager.cs  # Client-side timer coordination
│   │       ├── PlayerTimer.cs         # Individual player timer
│   │       └── TimerUIManager.cs      # Timer UI management
│   ├── Networking/       # Client networking layer
│   │   ├── ClientNetworkFacade.cs    # Network abstraction layer
│   │   ├── ClientForwardHandlers.cs  # Message forwarding handlers
│   │   └── ClientTransportHost.cs    # Transport layer host
│   ├── Data/            # Client data structures
│   │   └── PlayerProfile.cs          # Player profile data
│   ├── Rendering/       # Client rendering utilities
│   │   └── CameraFit.cs             # Camera fitting utilities
│   └── Utils/           # Client utilities
│       ├── LocalStorage.cs          # Local storage management
│       └── NetworkUtil.cs           # Network utilities
├── Server/               # Server-side code
│   ├── GameRoom.cs      # Game room management
│   ├── ServerLobby.cs   # Lobby management
│   ├── Handlers/        # Message handlers
│   │   ├── CreateRoomHandler.cs     # Room creation requests
│   │   ├── ForwardHandlers.cs        # Message forwarding
│   │   ├── LoginHandler.cs           # Login authentication
│   │   ├── MjaiReliableHandlers.cs   # Mjai protocol handlers
│   │   ├── RoomHandlers.cs           # Room management
│   │   ├── RegisterHandler.cs        # Player registration
│   │   └── ToggleHandlers.cs         # Toggle state management (Li/Hu/Ming/Qie)
│   ├── Networking/      # Server networking layer
│   │   ├── ServerNetworkFacade.cs    # Server network abstraction
│   │   └── ServerTransportHost.cs    # Server transport host
│   ├── OnlinePlayer.cs  # Online player representation
│   ├── ServerGameCore.cs # Server game core logic
│   ├── ServerStoredInfo.cs # Server persistent data
│   ├── GameRecord.cs    # Game record management
│   └── Timers/          # Server timers
│       └── ServerTimerManager.cs    # Server timer coordination
├── Shared/              # Shared domain logic
│   ├── Domain/Mahjong/  # Mahjong game logic
│   │   ├── Tiles/       # Tile representation
│   │   │   ├── Tile.cs              # Core tile representation
│   │   │   ├── TileDefs.cs         # Static tile definitions
│   │   │   ├── TileConverter.cs     # Tile conversion utilities
│   │   │   ├── TileUtils.cs         # Tile utility functions
│   │   │   ├── KawaItem.cs          # Discard tile item
│   │   │   └── Sutehai.cs           # Discarded tile representation
│   │   ├── Tehai/       # Hand management
│   │   │   ├── Tehai.cs             # Main hand class (IEnumerable<Tile>)
│   │   │   ├── Fuuro.cs             # Base meld class
│   │   │   ├── FuuroChi.cs          # Chi meld implementation
│   │   │   ├── FuuroPon.cs          # Pon meld implementation
│   │   │   ├── FuuroKan.cs          # Kan meld base
│   │   │   ├── FuuroAnkan.cs        # Concealed kan implementation
│   │   │   ├── Mentsu.cs            # Mentsu (completed set) logic
│   │   │   └── Menzen.cs            # Menzen (concealed) hand logic
│   │   ├── Agari/       # Winning logic
│   │   │   ├── Agari.cs             # Winning hand determination
│   │   │   ├── AgariCalculator.cs   # Point calculation
│   │   │   ├── AgariPoint.cs        # Point representation
│   │   │   └── AgariTableLoader.cs  # Agari table data loading
│   │   ├── Shanten/     # Hand efficiency calculation
│   │   │   └── Shanten.cs           # Shanten (efficiency) calculation
│   │   ├── Game/        # Game state management
│   │   │   ├── Game.cs              # Main game logic
│   │   │   ├── Board.cs             # Game board state
│   │   │   └── BoardState.cs        # Board state representation
│   │   ├── Player/       # Player-related logic
│   │   │   ├── PlayerState.cs       # Player state management
│   │   │   ├── ActionCandidate.cs   # Available actions for player
│   │   │   └── AgentContext.cs      # AI/Agent context
│   │   ├── Rules/       # Game rules and scoring
│   │   │   ├── MahjongSettings.cs   # Game settings
│   │   │   ├── YakuResult.cs        # Yaku (pattern) results
│   │   │   └── YakuResultCompressed.cs # Compressed yaku results
│   │   ├── ChiPon.cs     # Chi/Pon logic utilities
│   │   ├── KyokuResult.cs # Round result handling
│   │   └── Rankings.cs   # Player rankings and scoring
│   ├── Points/          # Points and scoring system
│   │   ├── PlayerPoints.cs          # Individual player points
│   │   ├── PointStick.cs           # Point stick representation
│   │   ├── PointsTransferContext.cs # Points transfer context
│   │   ├── TablePointsTransfer.cs   # Table-level points transfer
│   │   ├── TablePointsTransferWithDebt.cs # Points transfer with debt
│   │   ├── NormalPointsTransferRule.cs    # Standard points transfer
│   │   ├── DebtPointsTransferRule.cs      # Debt-based points transfer
│   │   ├── KyoutakuManager.cs      # Kyoutaku (riichi stick) management
│   │   └── SimplePriorityQueue.cs   # Priority queue for ordering
│   ├── Abstractions/    # Interface definitions
│   │   ├── IAuthService.cs          # Authentication service & presenter interface
│   │   ├── INetworkTransport.cs      # Network transport interface
│   │   ├── IClientNetworkHandler.cs # Client network handler interface
│   │   ├── IServerNetworkHandler.cs # Server network handler interface
│   │   └── IPointsTransferRule.cs   # Points transfer rule interface
│   ├── Networking/      # Shared networking utilities
│   │   ├── Protocol/             # Protocol definitions
│   │   │   ├── Envelope.cs        # Message envelope
│   │   │   ├── LobbyDtos.cs       # Lobby data transfer objects
│   │   │   ├── MjaiDtos.cs        # Mjai protocol DTOs
│   │   │   ├── ToggleDtos.cs      # Toggle state management DTOs
│   │   │   ├── MessageRouter.cs   # Message routing
│   │   │   ├── RouterClient.cs    # Client-side routing
│   │   │   └── Routes.cs           # Route definitions
│   │   └── WebSocketTransport.cs   # WebSocket transport implementation
│   ├── Protocol/Mjai/  # Mjai protocol event definitions
│   │   ├── MjaiEvent.cs           # Base Mjai event
│   │   ├── StartGameEvent.cs      # Game start event
│   │   ├── StartKyokuEvent.cs     # Round start event
│   │   ├── EndKyokuEvent.cs       # Round end event
│   │   ├── EndGameEvent.cs        # Game end event
│   │   ├── TsumoEvent.cs          # Tile draw event
│   │   ├── DahaiEvent.cs          # Tile discard event
│   │   ├── ChiEvent.cs            # Chi meld event
│   │   ├── PonEvent.cs            # Pon meld event
│   │   ├── KanEvent.cs            # Kan meld events
│   │   │   ├── KakanEvent.cs      # Melded kan
│   │   │   ├── DaiminkanEvent.cs  # Great concealed kan
│   │   │   └── AnkanEvent.cs      # Concealed kan
│   │   ├── ReachEvent.cs          # Riichi declaration event
│   │   ├── ReachAcceptedEvent.cs  # Riichi acceptance event
│   │   ├── HoraEvent.cs           # Winning hand event
│   │   ├── RyukyokuEvent.cs       # Exhaustive draw event
│   │   ├── DoraEvent.cs           # Dora indicator event
│   │   └── NoneEvent.cs           # No action event
│   ├── GameCoreHost.cs # Shared game core host
│   └── Utils/           # Shared utilities
│       └── ArrayUtils.cs          # Array manipulation utilities
└── Editor/              # Editor tools and test utilities
    ├── Testers/         # Test tools for game logic
    │   ├── TileTestEditor.cs           # Tile system testing
    │   ├── TehaiEditorTester.cs        # Hand system testing
    │   ├── ShantenEditorTest.cs        # Shanten calculation testing
    │   ├── AgariCalculatorTester.cs    # Winning calculation testing
    │   ├── AgariTableLoaderTester.cs   # Agari table testing
    │   └── PointsTransferRuleTester.cs  # Points transfer testing
    └── Helpers/         # Editor utilities
        └── PivotTools.cs              # Pivot manipulation tools
```

### Key Components

#### Tile System (`Shared/Domain/Mahjong/Tiles/`)
- `Tile.cs`: Core tile representation with 136-index and 34-index support
- `TileDefs.cs`: Static tile definitions (e.g., `_1m`, `_5p`, `0p` for red dora)
- Supports both string notation (`"1m"`, `"0p"`) and object construction

#### Hand Management (`Shared/Domain/Mahjong/Tehai/`)
- `Tehai.cs`: Main hand class with support for different index systems
- `Tehai_34`: 34-index representation (34 tile types, counts per type)
- `Tehai_136`: 136-index representation (individual tile instances)
- `Fuuro.cs`: Meld (Chi, Pon, Kan) management

#### UI System (`Client/UI/Objects/`)
- `PlayerTehaiView.cs`: MVP view for displaying player hands
- `TileView.cs`: Individual tile display component
- `TableView.cs`: Main table view managing all UI components
- `IPlayerTehaiView.cs`, `ITableView.cs`: Interface definitions
- `FuuroView/`: Subdirectory for meld (Chi, Pon, Kan) views
- `KawaView.cs`: Discard tile area view
- `YamaView.cs`: Wall (draw pile) view

#### Networking Architecture
- Uses custom WebSocket-based networking layer (not Netcode for GameObjects)
- `ClientNetworkFacade.cs` and `ServerNetworkFacade.cs` provide abstraction
- WebSocket transport implementation with Request/Event message patterns
- Mjai protocol support for compatibility with existing mahjong servers
- Message routing system with envelope-based protocol
- Request/Response and Event (fire-and-forget) message types

## Development Commands

### Unity Editor Testing
- Use Unity Test Framework for unit tests
- Run tests via Unity Editor: `Window > General > Test Runner`
- Custom test tools available in `Editor/Testers/` with menu items under `Tools/Mahjong/`

### Build Commands
Standard Unity build process through Unity Editor:
- `File > Build Settings` to configure build targets
- Currently configured for Windows platform

### Code Quality
- No external linting configuration found
- Use Unity's built-in C# compilation for syntax checking
- Code follows standard C# conventions with some Unity-specific patterns

## Important Implementation Details

### Tile Notation
- **String format**: `{number}{type}` where type is 'm' (man), 'p' (pin), 's' (sou), 'z' (honor)
- **Red dora**: Represented as `0{type}` (e.g., `"0p"` for red 5-pin)
- **Honor tiles**: 1-4 are winds (East, South, West, North), 5-7 are dragons

### Index Systems
- **34-index**: Compact representation counting each tile type (0-33)
- **136-index**: Individual tile identification (4 instances of each tile type)
- Conversion methods available in `Tile.cs`

### UI Components Features
- **PlayerTehaiView**: 14-tile hand display and management
  - Automatic tile arrangement direction detection
  - Local and world coordinate system support
  - Tile lay-down direction control (Forward/Backward)
  - Last tile special handling mechanism
- **TileFace**: Tile face orientation management
  - Face direction control through rotation
  - Support for different player perspectives tile flipping
- **TableView**: Overall table view management
  - Management of 4 players' hands, rivers, and meld areas
  - Dealer position and dice roll management

### MVP Pattern
The UI follows MVP (Model-View-Presenter) pattern with clear separation of concerns:

**View Components:**
- `PlayerTehaiView.cs`, `LoginUIScreen.cs` - Unity UI components implementing view interfaces
- `IPlayerTehaiView.cs`, `ILoginView.cs` - View interface definitions
- Responsible for UI display and user input handling

**Presenter Components:**
- `AuthCore.cs` - 统一的认证服务与Presenter，合并了Service和Presenter职责
  - 实现IAuthService接口，包含网络调用方法和UI交互方法
  - 管理View绑定（BindView）、用户输入处理（OnInputChanged）、登录注册流程
  - 通过ClientNetworkFacade统一处理网络调用，避免直接API调用
- `MatchMjaiPresenter.cs` - Mjai事件处理的核心Presenter，负责游戏事件与UI的同步（1320行）
  - 接收MjaiBatchDto事件批次，解析并更新游戏状态和UI
  - 实现UI坐标转换，将服务器事件转换为当前玩家视角
  - 管理手牌视图、听牌提示、按钮面板等UI组件
  - 实现复杂的听牌分析和动作候选生成逻辑（Chi/Pon/Kan/Riichi/Tsumo/Ron）
  - 完整实现所有Mjai事件处理，包括Tsumo、Dahai、Chi、Pon、Kan、Reach、Hora等
  - 包含立直上下文管理、流局听牌上下文、手牌展示等复杂逻辑
- `PlayerTehaiTenpaiPresenter.cs` - 听牌显示专用Presenter
  - 根据手牌Hover状态展示听牌列表和振听状态
  - 管理听牌信息的映射和显示逻辑
  - 支持立直模式下的手牌交互状态管理
- `MatchHandPresenter.cs` - 手牌展示专用Presenter
  - 负责手牌的显示、排序、动画等展示逻辑
  - 与PlayerTehaiView协作管理手牌UI状态
- `MatchCore.cs` / `LobbyCore.cs` - 客户端游戏状态管理核心
  - 统一管理对应模块的Presenter和View绑定
  - 提供服务接口实现，协调多个Presenter的工作
  - MatchCore管理Mjai事件序号、玩家ID映射、动作分发等核心逻辑
- View通过接口与Presenter交互，符合MVP模式设计原则

**Model Components:**
- `PlayerState.cs` - Core game state management with complex business logic (1539 lines)
  - Manages player hands, game state, action validation
  - Handles all mahjong rules and calculations
  - Event-driven state updates via `Update()` method
  - Action candidate computation and agari (winning) calculation
  - 包含完整的麻将游戏逻辑：摸牌、打牌、吃碰杠、立直、和牌等
  - 支持听牌分析、役种判定、点数计算等高级功能
- `ActionCandidate.cs` - Available actions for players
- `AgentContext.cs` - AI/Agent context data
- Domain objects like `Tehai`, `Tile`, `Board` - Data structures (part of Model)
- Service interfaces like `IAuthService`, `ILobbyService`, `IMatchService` and their implementations
- Business logic, data management, and game rule enforcement
- 服务器端：`ServerGameCore`, `ServerAuthCore`, `ServerRoomCore`提供对应的服务实现

**Assembly Pattern:**
- Presenters are independent classes (not MonoBehaviour)，除了`PlayerTehaiTenpaiPresenter`
- Dependency injection used for component assembly
- `ClientGameCore.cs` acts as entry point for MVP setup
- 服务层架构：ClientGameCore创建并管理各个Core（AuthCore/LobbyCore/MatchCore）
- 各Core负责管理对应的Presenter和View绑定，实现模块化设计
- 接口驱动设计：通过IAuthService、ILobbyService、IMatchService接口实现解耦
- 自动绑定机制：ClientGameCore在Awake中自动查找并绑定对应的UI视图组件

### Current Development Focus
Based on git history and recent commits:
- UI/UX improvements and refactoring
  - Fuuro (meld) view components completion (AnKanView, MinKanView, PonView)
  - TableView main table view implementation with 4-player management
  - TileFace orientation issue resolution
  - 听牌系统和立直按钮UI逻辑完成
  - 动画系统完善：DahaiAnimController打牌动画、TehaiRotator手牌旋转
- Multiplayer networking implementation (基础架构已完成)
  - 网络层核心组件已实现：WebSocketTransport、MessageRouter、NetworkFacade、TransportHost
  - Mjai事件处理框架已就绪，支持事件批次和同步机制，包含序号保证
  - 认证和房间管理系统已实现，支持玩家加入/离开、准备状态管理
  - Toggle状态管理系统已实现（Li/Hu/Ming/Qie四种状态）
  - 心跳机制和断线处理框架完成
- Game logic implementation (tiles, hands, scoring)
  - PlayerState核心游戏逻辑已完整实现（1539行复杂业务逻辑）
  - 听牌分析和动作候选生成算法完成，支持Chi/Pon/Kan/Riichi/Tsumo/Ron
  - Agari和牌系统完成，包含点数计算和役种判定
  - 点数转移系统完成，支持普通点数转移和债务点数转移
- MVP架构系统完善
  - MatchMjaiPresenter已完整实现（1320行），负责Mjai事件处理和UI同步
  - PlayerTehaiTenpaiPresenter听牌显示系统完成
  - MatchHandPresenter手牌展示Presenter完成
  - 服务层Core架构（AuthCore/LobbyCore/MatchCore）已建立并完整实现
  - ClientGameCore统一管理客户端状态和Presenter绑定
  - ServerGameCore统一管理服务端认证、房间和对局逻辑
- Scene setup and prefabs
- Table UI component architecture design (MVP pattern)

## Testing Strategy
- Editor test tools available via `Tools/Mahjong/` menu
  - 传输层联通测试：直接测试WebSocketTransport连接和消息收发
  - 网络层联通测试：使用MockNetworkTransport验证Facade/Host/Router
  - 网络层真实传输测试：创建真实客户端/服务器进行端到端测试
- Test files in `Editor/Testers/` provide quick validation of core game logic
  - `TileTestEditor.cs` - 牌系统测试
  - `TehaiEditorTester.cs` - 手牌系统测试
  - `ShantenEditorTest.cs` - 向听计算测试
  - `AgariCalculatorTester.cs` - 和牌计算测试
  - `AgariTableLoaderTester.cs` - 和牌表数据测试
  - `PointsTransferRuleTester.cs` - 点数转移规则测试
- No external test runner configuration - use Unity Test Framework

## Development Standards and Patterns

### Network Implementation Standards

**CRITICAL**: Always follow `Assets/DesignNotes/Networking.md` specifications:

#### Architecture Flow
```
出站: Facade → Host → Router → Transport → (Wire)
入站: Transport → Router → Handler → Facade → Core
```

#### Network Component Responsibilities
- **WebSocketTransport**: Pure IO layer (connection, send/receive, heartbeat)
- **MessageRouter**: Request/Response matching and route dispatch
- **RouterClient**: Client-side Request/Response API wrapper
- **TransportHost**: Lifecycle management and cross-cutting concerns
- **NetworkFacade**: Business gateway with player mapping and broadcasting
- **Handlers**: Message payload processing and Facade delegation

#### Message Types
- **Request**: Requires response, uses `requestId`, handled by RouterClient
- **Event**: Fire-and-forget, no response, uses TransportHost methods

#### Mjai Events (当前实现状态)
- **MjaiActionHandler**: 已实现，处理客户端Mjai动作事件 (`RoutesDefs.InGame.MjaiAction`)
- **MjaiSyncHandler**: 已实现，处理Mjai同步请求 (`RoutesDefs.InGame.MjaiSync`)
- **ServerNetworkFacade.SendMjaiBatch**: 已实现，向指定玩家发送Mjai事件批次
- **序列支持**: 支持事件序号机制，保证事件顺序性
- **MatchMjaiPresenter**: 完整实现所有Mjai事件处理逻辑（1320行），包括Tsumo、Dahai、Chi、Pon、Kan、Reach、Hora、Ryukyoku等
- **MatchCore**: 管理Mjai事件序号、玩家ID映射、动作分发等核心逻辑
- **ServerGameCore**: 预留了Mjai相关接口，核心游戏逻辑待完善

#### 已实现的Handler类型
- **认证相关**: `LoginHandler`, `RegisterHandler`
- **房间管理**: `CreateRoomHandler`, `RoomJoinHandler`, `RoomLeaveHandler`
- **游戏事件**: `MjaiActionHandler`, `MjaiSyncHandler`, `HeartbeatHandler`
- **Toggle状态管理**: `ToggleHandlers.cs` 包含Li/Hu/Ming/Qie状态处理器（Set/Get各8个处理器）
- **事件处理**: `EventHandlers.cs` 包含Mjai和心跳事件处理器
- **转发处理**: `ForwardHandlers.cs` 包含消息转发和同步处理器
- 总计超过20个Handler完整实现网络消息处理

#### Usage Patterns
```csharp
// Client Request (login, register, room operations)
// 统一通过IAuthService接口处理（AuthCore实现）
var (ok, err) = await authService.LoginAsync(username, password);
var (ok, err) = await authService.RegisterAsync(username, password);

// UI交互通过IAuthService接口的Presenter方法
authService.BindView(loginView);
await authService.OnLoginClicked();
await authService.OnRegisterClicked();
authService.OnInputChanged();

// Client Event (heartbeat, status updates)
ClientTransportHost.Instance.SendEventToServer(route, payload);

// Server Broadcasting (through Facade)
ServerNetworkFacade.Instance.BroadcastPlayerStatus(status);

// NEVER call MessageRouter methods directly - use Host/RouterClient
// NEVER call ClientNetworkFacade.Instance.Api.RequestAsync directly - use IAuthService interface
// NEVER call ClientNetworkFacade login/register methods directly - use IAuthService interface
```


## Unity-Specific Development Rules

### File Management
- **NEVER modify `.meta` files**: These files are automatically generated and managed by Unity
- **DO NOT manually create or edit `.meta` files**: Unity handles all meta file generation automatically
- **Avoid editing files in `Library/` directory**: These are Unity cache files that get regenerated
- **Be careful with `ProjectSettings/`**: Only modify settings files when absolutely necessary

### Unity Asset Management
- When creating new C# scripts, Unity will automatically generate the corresponding `.meta` file
- When moving or renaming files, let Unity handle the meta file updates
- If you encounter meta file conflicts, use Unity's `Assets > Reimport All` to regenerate them

### Git Configuration
- Add `*.meta` files to git tracking when Unity creates them
- Don't manually edit meta file contents in commits
- Unity meta files should be committed to version control to maintain asset references

### Code Quality Standards
- **Route Constants**: Use `RoutesDefs` constants, never hardcode route strings
- **Handler Registration**: Implement in Facade's `RegisterHandlers()` method
- **Error Handling**: Always implement proper error handling and timeout management
- **Async Patterns**: Use CancellationToken for all async operations
- **Message Serialization**: Use existing DTOs and Newtonsoft.Json for serialization