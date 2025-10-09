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

**与用户交流时，除非特别要求使用英语，否则优先使用中文（中文）**进行所有对话、解释和文档编写。

- 与用户交流时使用中文
- 代码注释和文档也应使用中文
- 技术术语可以保留英文，但需提供中文解释
- 如果用户明确要求英语，则遵循其要求

## Project Overview

这是一个Unity 6000.0.48f1项目，实现了日本麻将（Riichi Mahjong）游戏。项目采用客户端-服务器架构，MVP模式实现，使用自定义的基于WebSocket的网络层。

## Development Environment

- **Unity版本**: 6000.0.48f1
- **开发语言**: C#
- **构建目标**: Windows (当前)
- **网络架构**: 自定义WebSocket网络层，支持Request/Event消息模式
- **UI框架**: Unity UGUI
- **渲染管线**: Universal Render Pipeline (URP)

## Key Packages and Dependencies

根据 `Packages/manifest.json`:
- `com.unity.netcode.gameobjects`: 2.4.3 (可用但未使用 - 使用自定义WebSocket实现)
- `com.unity.inputsystem`: 1.14.0 (现代输入处理)
- `com.unity.render-pipelines.universal`: 17.0.4 (URP)
- `com.unity.test-framework`: 1.5.1 (单元测试)
- `com.unity.ai.navigation`: 2.0.7 (导航网格寻路)
- `com.unity.cinemachine`: 3.1.4 (相机系统)

## Architecture Overview

### Project Structure

```
Assets/Scripts/
├── Client/                 # 客户端代码
│   ├── Bootstrap/         # 客户端初始化和游戏状态
│   │   ├── AuthCore.cs           # 认证服务与Presenter (IAuthService实现)
│   │   ├── ClientGameCore.cs     # 客户端游戏核心，管理所有Presenter
│   │   ├── ClientGameStatus.cs   # 游戏状态管理
│   │   ├── LobbyCore.cs          # 大厅核心，实现ILobbyService
│   │   ├── MatchCore.cs          # 对局核心，实现IMatchService
│   │   ├── MatchHandPresenter.cs # 手牌展示专用Presenter
│   │   ├── MatchMjaiPresenter.cs # Mjai事件处理核心Presenter (1320行)
│   │   ├── MatchRiichiContext.cs # 立直上下文管理
│   │   ├── PlayerTehaiTenpaiPresenter.cs # 听牌显示专用Presenter
│   │   ├── RyukyokuTenpaiContext.cs # 流局听牌上下文
│   │   └── DontDestroy.cs        # 持久化对象管理
│   ├── UI/               # 用户界面组件
│   │   ├── Objects/      # UI对象 (PlayerTehaiView, TileView, TableView等)
│   │   │   ├── Interfaces/ # UI接口定义
│   │   │   │   ├── IPlayerTehaiView.cs  # 玩家手牌视图接口
│   │   │   │   ├── ITableView.cs         # 桌面视图接口
│   │   │   │   ├── IKawaView.cs          # 河区域视图接口
│   │   │   │   └── IYamaView.cs          # 牌山视图接口
│   │   │   ├── FuuroView/ # 副露视图组件
│   │   │   │   ├── AnKanView.cs     # 暗杠视图
│   │   │   │   ├── MinKanView.cs    # 明杠视图
│   │   │   │   └── PonView.cs       # 碰牌视图
│   │   │   ├── DahaiAnimController.cs # 打牌动画控制器
│   │   │   ├── KawaLineView.cs      # 河线条视图
│   │   │   ├── KawaView.cs          # 河视图
│   │   │   ├── MeldStripLayout3D.cs # 副露条布局管理器
│   │   │   ├── MeldView3D.cs        # 3D副露视图基类
│   │   │   ├── PlayerTehaiView.cs   # 主玩家手牌显示 (MVP View, 430行)
│   │   │   ├── TableView.cs         # 主桌面视图，管理所有UI (1300行)
│   │   │   ├── TehaiRotator.cs      # 手牌旋转器
│   │   │   ├── TileAtlasDB.cs       # 牌图集数据库
│   │   │   ├── TileFace.cs          # 牌面朝向管理
│   │   │   ├── TileView.cs          # 单个牌组件
│   │   │   ├── WorldMeasureUtil.cs  # 世界空间测量工具
│   │   │   └── YamaView.cs          # 牌山(摸牌堆)视图
│   │   └── Panels/       # UI面板组件
│   │       ├── AlphaHitForButton.cs
│   │       ├── ButtonLayoutDatabase.cs
│   │       ├── ButtonPanelLayout.cs # 按钮面板布局 (393行)
│   │       ├── DoraIndicatorUI.cs   # 宝牌指示器UI
│   │       ├── InfoButtonListView.cs
│   │       ├── InfoTileListView.cs
│   │       ├── PlayerTehaiUIView.cs # 玩家手牌UI视图 (1107行)
│   │       ├── SettlementHandDisplay.cs # 结算手牌显示
│   │       ├── SettlementPointsView.cs  # 结算点数视图
│   │       ├── TenpaiListView.cs    # 听牌列表视图
│   │       ├── TenpaiUnitView.cs    # 听牌单元视图
│   │       ├── TileColorTint.cs     # 牌颜色着色
│   │       ├── TileImage.cs         # 牌图像
│   │       └── TileInteractable.cs  # 牌交互性 (448行)
│   ├── Networking/       # 客户端网络层
│   │   ├── ClientForwardHandlers.cs # 消息转发处理器
│   │   ├── ClientNetworkFacade.cs   # 网络抽象层
│   │   └── ClientTransportHost.cs   # 传输层主机
│   ├── Data/            # 客户端数据结构
│   │   └── PlayerProfile.cs          # 玩家档案数据
│   ├── Rendering/       # 客户端渲染工具
│   │   ├── CameraFit.cs             # 相机适配工具
│   │   ├── TilePlayground.cs        # 牌游乐场
│   │   └── BoardHudRenderer.cs      # 桌面HUD渲染器
│   ├── Utils/           # 客户端工具
│   │   ├── FrameLimiter.cs          # 帧率限制器
│   │   ├── LocalStorage.cs          # 本地存储管理
│   │   ├── NetworkUtil.cs           # 网络工具
│   │   └── utils/           # 测试工具
│   │       ├── TestAllUI.cs         # 全UI测试 (795行)
│   │       ├── TestDahaiAnim.cs     # 打牌动画测试
│   │       ├── TestInfoButtonListView.cs
│   │       ├── TestRiichiButtonAndTenpai.cs
│   │       ├── TestSettlementHandDisplay.cs
│   │       ├── TestTableAnim.cs     # 桌面动画测试
│   │       ├── TestTableAnkanKakan.cs
│   │       ├── TestTableFuuro.cs    # 桌面副露测试
│   │       ├── TestTableFuuroAnim.cs
│   │       ├── TestTehaiAnim.cs     # 手牌动画测试
│   │       ├── TestTehaiLayDownAnim.cs
│   │       ├── TestTehaiUIAnim.cs
│   │       └── TransportSmokeTest.cs
│   └── PlayerLobbyState.cs # 玩家大厅状态
├── Server/               # 服务端代码
│   ├── GameRoom.cs      # 游戏房间管理 (416行)
│   ├── ServerLobby.cs   # 大厅管理
│   ├── Handlers/        # 消息处理器
│   │   ├── CreateRoomHandler.cs     # 房间创建请求处理器
│   │   ├── EventHandlers.cs         # Mjai和心跳事件处理器
│   │   ├── ForwardHandlers.cs       # 消息转发和同步处理器
│   │   ├── LoginHandler.cs          # 登录认证处理器
│   │   ├── RegisterHandler.cs       # 玩家注册处理器
│   │   ├── RoomHandlers.cs          # 房间管理处理器
│   │   └── ToggleHandlers.cs        # Toggle状态管理处理器 (Li/Hu/Ming/Qie)
│   ├── Networking/      # 服务端网络层
│   │   ├── ServerNetworkFacade.cs   # 服务端网络抽象 (407行)
│   │   └── ServerTransportHost.cs   # 服务端传输主机
│   ├── OnlinePlayer.cs  # 在线玩家表示
│   ├── ServerAuthCore.cs # 服务端认证核心
│   ├── ServerGameCore.cs # 服务端游戏核心逻辑
│   ├── ServerRoomCore.cs # 服务端房间核心
│   ├── ServerStoredInfo.cs # 服务端持久化数据
│   ├── IServerAuthCore.cs # 服务端认证核心接口
│   ├── IServerGameCore.cs # 服务端游戏核心接口
│   ├── IServerRoomCore.cs # 服务端房间核心接口
│   └── Timers/          # 服务端计时器
│       └── ServerTimerManager.cs    # 服务端计时器管理
├── Shared/              # 共享领域逻辑
│   ├── Domain/Mahjong/  # 麻将游戏逻辑
│   │   ├── Tiles/       # 牌表示
│   │   │   ├── Tile.cs              # 核心牌表示 (支持136和34索引)
│   │   │   ├── TileDefs.cs         # 静态牌定义
│   │   │   ├── TileConverter.cs     # 牌转换工具
│   │   │   ├── TileUtils.cs         # 牌工具函数
│   │   │   ├── KawaItem.cs          # 河牌项
│   │   │   └── Sutehai.cs           # 打出的牌表示
│   │   ├── Tehai/       # 手牌管理
│   │   │   ├── Tehai.cs             # 主手牌类 (316行)
│   │   │   ├── Fuuro.cs             # 副露基类
│   │   │   ├── FuuroChi.cs          # 吃牌副露实现
│   │   │   ├── FuuroPon.cs          # 碰牌副露实现
│   │   │   ├── FuuroKan.cs          # 杠牌副露基类
│   │   │   ├── FuuroAnkan.cs        # 暗杠副露实现
│   │   │   ├── Mentsu.cs            # 面子(完成集合)逻辑
│   │   │   └── Menzen.cs            # 门清(暗牌)手牌逻辑
│   │   ├── Agari/       # 和牌逻辑
│   │   │   ├── Agari.cs             # 和牌判定
│   │   │   ├── AgariCalculator.cs   # 点数计算 (967行)
│   │   │   ├── AgariPoint.cs        # 点数表示
│   │   │   └── AgariTableLoader.cs  # 和牌表数据加载
│   │   ├── Game/        # 游戏状态管理
│   │   │   ├── Board.cs             # 游戏板状态
│   │   │   └── BoardState.cs        # 板状态表示 (912行)
│   │   ├── Player/       # 玩家相关逻辑
│   │   │   ├── PlayerState.cs       # 玩家状态管理 (1539行复杂业务逻辑)
│   │   │   └── AgentContext.cs      # AI/代理上下文
│   │   ├── Rules/       # 游戏规则和计分
│   │   │   ├── MahjongSettings.cs   # 游戏设置
│   │   │   ├── YakuResult.cs        # 役种结果
│   │   │   └── YakuResultCompressed.cs # 压缩役种结果
│   │   ├── ChiPon.cs     # 吃碰逻辑工具
│   │   ├── KyokuResult.cs # 局结果处理
│   │   └── Rankings.cs   # 玩家排名和计分
│   ├── Domain/Points/   # 点数和计分系统
│   │   ├── PlayerPoints.cs          # 个人玩家点数
│   │   ├── PointStick.cs           # 点棒表示
│   │   ├── PointsTransferContext.cs # 点数转移上下文
│   │   ├── TablePointsTransfer.cs   # 桌面级点数转移
│   │   ├── TablePointsTransferWithDebt.cs # 带债务的点数转移
│   │   ├── NormalPointsTransferRule.cs    # 标准点数转移规则
│   │   ├── DebtPointsTransferRule.cs      # 债务点数转移规则
│   │   ├── KyoutakuManager.cs      # 供托(立直棒)管理
│   │   ├── SimplePriorityQueue.cs   # 排序优先队列
│   │   └── IPointsTransferRule.cs   # 点数转移规则接口
│   ├── Abstractions/    # 接口定义
│   │   ├── IAuthService.cs          # 认证服务接口
│   │   ├── IClientNetworkHandler.cs # 客户端网络处理接口
│   │   ├── IInGameView.cs           # 游戏内视图接口
│   │   ├── ILobbyView.cs            # 大厅视图接口
│   │   ├── INetworkTransport.cs     # 网络传输接口
│   │   ├── IServerNetworkHandler.cs # 服务端网络处理接口
│   │   └── IPointsTransferRule.cs   # 点数转移规则接口
│   ├── Networking/      # 共享网络工具
│   │   ├── Protocol/             # 协议定义
│   │   │   ├── Envelope.cs        # 消息信封
│   │   │   ├── LobbyDtos.cs       # 大厅数据传输对象
│   │   │   ├── MjaiDtos.cs        # Mjai协议数据传输对象
│   │   │   ├── ToggleDtos.cs      # Toggle状态管理数据传输对象
│   │   │   ├── MessageRouter.cs   # 消息路由
│   │   │   ├── RouterClient.cs    # 客户端路由
│   │   │   └── Routes.cs           # 路由定义
│   │   └── WebSocketTransport.cs   # WebSocket传输实现 (328行)
│   ├── Protocol/Mjai/  # Mjai协议事件定义
│   │   ├── MjaiEvent.cs           # 基础Mjai事件
│   │   ├── AnkanEvent.cs          # 暗杠事件
│   │   ├── DaiminkanEvent.cs      # 大明杠事件
│   │   ├── DahaiEvent.cs          # 打牌事件
│   │   ├── DoraEvent.cs           # 宝牌指示器事件
│   │   ├── EndGameEvent.cs        # 游戏结束事件
│   │   ├── EndKyokuEvent.cs       # 局结束事件
│   │   ├── HoraEvent.cs           # 和牌事件
│   │   ├── KakanEvent.cs          # 加杠事件
│   │   ├── NoneEvent.cs           # 无动作事件
│   │   ├── PonEvent.cs            # 碰牌事件
│   │   ├── ReachAcceptedEvent.cs  # 立直接受事件
│   │   ├── ReachEvent.cs          # 立直宣言事件
│   │   ├── RevealAllPlayerTehaiEvent.cs # 揭示所有玩家手牌事件
│   │   ├── StartGameEvent.cs      # 游戏开始事件
│   │   ├── StartKyokuEvent.cs     # 局开始事件
│   │   ├── TsumoEvent.cs          # 摸牌事件
│   │   └── RyukyokuEvent.cs       # 流局事件
│   ├── GameCoreHost.cs # 共享游戏核心主机
│   └── Utils2/          # 共享工具
│       ├── ArrayUtils.cs          # 数组操作工具
│       ├── HashUtil.cs            # 哈希工具
│       └── MainThreadDispatcher.cs # 主线程调度器
└── Editor/              # 编辑器工具和测试工具
    ├── Testers/         # 游戏逻辑测试工具
    │   ├── AgariCalculatorTester.cs    # 和牌计算测试
    │   ├── AgariTableLoaderTester.cs   # 和牌表数据测试
    │   ├── NetworkLayerRealTransportTester.cs # 网络层真实传输测试 (316行)
    │   ├── PointsTransferRuleTester.cs  # 点数转移规则测试
    │   ├── ShantenEditorTest.cs        # 向听计算测试
    │   ├── TileTestEditor.cs           # 牌系统测试
    │   └── TransportLayerTester.cs     # 传输层测试 (310行)
    └── Helpers/         # 编辑器工具
        ├── PrefabReplacerWindow.cs # 预制体替换窗口
        ├── PivotTools.cs          # 轴心工具
        └── UVBaker.cs             # UV烘焙器
└── UI/                   # UI相关脚本
    ├── Login/             # 登录相关
    │   ├── ILoginView.cs          # 登录视图接口
    │   └── LoginUIScreen.cs       # 登录UI屏幕
    ├── Lobby/             # 大厅相关
    │   └── ILobbyView.cs          # 大厅视图接口
    └── PressContinueController.cs # 按继续控制器
```

### Key Components

#### 牌系统 (`Shared/Domain/Mahjong/Tiles/`)
- `Tile.cs`: 核心牌表示，支持136和34索引系统
- `TileDefs.cs`: 静态牌定义 (例如 `_1m`, `_5p`, `0p` 红宝牌)
- 支持字符串表示法 (`"1m"`, `"0p"`) 和对象构造

#### 手牌管理 (`Shared/Domain/Mahjong/Tehai/`)
- `Tehai.cs`: 主手牌类 (316行)，支持不同索引系统
- `Fuuro.cs`: 副露(吃碰杠)管理基类
- `FuuroChi.cs`, `FuuroPon.cs`, `FuuroKan.cs`, `FuuroAnkan.cs`: 各种副露实现
- `Mentsu.cs`: 面子(完成集合)逻辑

#### 游戏状态管理 (`Shared/Domain/Mahjong/Player/`)
- `PlayerState.cs`: 玩家状态管理 (1539行复杂业务逻辑)
  - 完整的麻将游戏逻辑：摸牌、打牌、吃碰杠、立直、和牌等
  - 听牌分析和动作候选生成算法，支持Chi/Pon/Kan/Riichi/Tsumo/Ron
  - Agari和牌系统，包含点数计算和役种判定
  - 事件驱动状态更新，通过`Update()`方法处理Mjai事件

#### UI系统 (`Client/UI/`)
- `PlayerTehaiView.cs`: 主玩家手牌显示 (MVP View, 430行)
  - 14张手牌显示和管理
  - 自动牌排列方向检测
  - 本地和世界坐标系支持
  - 最后一张牌特殊处理机制
- `TableView.cs`: 主桌面视图，管理所有UI (1300行)
  - 管理4个玩家的手牌、河、副露区域
  - 庄家位置和骰子管理
- `PlayerTehaiUIView.cs`: 玩家手牌UI视图 (1107行)
- `TileFace.cs`: 牌面朝向管理，支持不同玩家视角的牌翻转
- `FuuroView/`: 副露视图子目录 (AnKanView, MinKanView, PonView)

#### 网络架构
- 使用自定义基于WebSocket的网络层 (不是Netcode for GameObjects)
- `ClientNetworkFacade.cs` 和 `ServerNetworkFacade.cs` 提供抽象层
- WebSocket传输实现，支持Request/Event消息模式
- Mjai协议支持，与现有麻将服务器兼容
- 基于信封协议的消息路由系统
- Request/Response 和 Event (即发即弃) 消息类型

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

### MVP模式
UI遵循MVP (Model-View-Presenter) 模式，具有清晰的关注点分离：

**View组件:**
- `PlayerTehaiView.cs`, `LoginUIScreen.cs` - 实现视图接口的Unity UI组件
- `IPlayerTehaiView.cs`, `ILoginView.cs`, `ILobbyView.cs` - 视图接口定义
- 负责UI显示和用户输入处理

**Presenter组件:**
- `AuthCore.cs` - 统一的认证服务与Presenter，合并了Service和Presenter职责
  - 实现IAuthService接口，包含网络调用方法和UI交互方法
  - 管理View绑定（BindView）、用户输入处理（OnInputChanged）、登录注册流程
  - 通过ClientNetworkFacade统一处理网络调用，避免直接API调用
- `MatchMjaiPresenter.cs` - Mjai事件处理的核心Presenter (1320行)
  - 接收MjaiBatchDto事件批次，解析并更新游戏状态和UI
  - 实现UI坐标转换，将服务器事件转换为当前玩家视角
  - 管理手牌视图、听牌提示、按钮面板等UI组件
  - 实现复杂的听牌分析和动作候选生成逻辑（Chi/Pon/Kan/Riichi/Tsumo/Ron）
  - 完整实现所有Mjai事件处理，包括Tsumo、Dahai、Chi、Pon、Kan、Reach、Hora、Ryukyoku等
  - 包含立直上下文管理、流局听牌上下文、手牌展示等复杂逻辑
- `PlayerTehaiTenpaiPresenter.cs` - 听牌显示专用Presenter
  - 根据手牌Hover状态展示听牌列表和振听状态
  - 管理听牌信息的映射和显示逻辑
  - 支持立直模式下的手牌交互状态管理
- `MatchHandPresenter.cs` - 手牌展示专用Presenter
  - 负责手牌的显示、排序、动画等展示逻辑
  - 与PlayerTehaiView协作管理手牌UI状态

**Model组件:**
- `PlayerState.cs` - 核心游戏状态管理 (1539行复杂业务逻辑)
  - 管理玩家手牌、游戏状态、动作验证
  - 处理所有麻将规则和计算
  - 通过`Update()`方法进行事件驱动的状态更新
  - 动作候选计算和和牌计算
  - 包含完整的麻将游戏逻辑：摸牌、打牌、吃碰杠、立直、和牌等
  - 支持听牌分析、役种判定、点数计算等高级功能
- `ActionCandidate.cs` - 玩家可用动作
- `AgentContext.cs` - AI/代理上下文数据
- 领域对象如`Tehai`、`Tile`、`Board` - 数据结构 (Model的一部分)
- 服务接口如`IAuthService`、`ILobbyService`、`IMatchService`及其实现
- 业务逻辑、数据管理和游戏规则强制执行
- 服务端：`ServerGameCore`、`ServerAuthCore`、`ServerRoomCore`提供对应的服务实现

**Assembly Pattern:**
- Presenters是独立类 (不是MonoBehaviour)，除了`PlayerTehaiTenpaiPresenter`
- 使用依赖注入进行组件组装
- `ClientGameCore.cs` 作为MVP设置的入口点
- 服务层架构：ClientGameCore创建并管理各个Core（AuthCore/LobbyCore/MatchCore）
- 各Core负责管理对应的Presenter和View绑定，实现模块化设计
- 接口驱动设计：通过IAuthService、ILobbyService、IMatchService接口实现解耦
- 自动绑定机制：ClientGameCore在Awake中自动查找并绑定对应的UI视图组件

### Current Development Focus
基于git历史和最近提交：
- **UI/UX改进和重构**
  - 副露视图组件完成 (AnKanView, MinKanView, PonView)
  - TableView主桌面视图实现，支持4玩家管理
  - TileFace朝向问题解决
  - 听牌系统和立直按钮UI逻辑完成
  - 动画系统完善：DahaiAnimController打牌动画、TehaiRotator手牌旋转

- **多人网络游戏实现 (基础架构已完成)**
  - 网络层核心组件已实现：WebSocketTransport、MessageRouter、NetworkFacade、TransportHost
  - Mjai事件处理框架已就绪，支持事件批次和同步机制，包含序号保证
  - 认证和房间管理系统已实现，支持玩家加入/离开、准备状态管理
  - Toggle状态管理系统已实现（Li/Hu/Ming/Qie四种状态）
  - 心跳机制和断线处理框架完成

- **游戏逻辑实现 (牌、手牌、计分)**
  - PlayerState核心游戏逻辑已完整实现（1539行复杂业务逻辑）
  - 听牌分析和动作候选生成算法完成，支持Chi/Pon/Kan/Riichi/Tsumo/Ron
  - Agari和牌系统完成，包含点数计算和役种判定
  - 点数转移系统完成，支持普通点数转移和债务点数转移

- **MVP架构系统完善**
  - MatchMjaiPresenter已完整实现（1320行），负责Mjai事件处理和UI同步
  - PlayerTehaiTenpaiPresenter听牌显示系统完成
  - MatchHandPresenter手牌展示Presenter完成
  - 服务层Core架构（AuthCore/LobbyCore/MatchCore）已建立并完整实现
  - ClientGameCore统一管理客户端状态和Presenter绑定
  - ServerGameCore统一管理服务端认证、房间和对局逻辑

- **场景设置和预制体**
- **桌面UI组件架构设计 (MVP模式)**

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