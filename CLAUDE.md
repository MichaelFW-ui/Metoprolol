# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Language Preference

**When communicating with users, prefer using Chinese (中文)** for all conversations, explanations, and documentation unless specifically requested otherwise in English.

- 使用中文与用户进行对话
- 代码注释和文档也建议使用中文
- 技术术语可以保留英文，但解释用中文
- 如果用户明确要求使用英文，则按用户要求执行

## Project Overview

This is a Unity 6000.0.48f1 project implementing a Japanese Mahjong (Riichi Mahjong) game. The project follows a client-server architecture with MVP pattern implementation and uses Netcode for GameObjects for multiplayer networking.

## Development Environment

- **Unity Version**: 6000.0.48f1
- **Language**: C#
- **Build Target**: Windows (currently)
- **Networking**: Unity Netcode for GameObjects (Unity.Netcode.GameObjects 2.4.3)
- **UI Framework**: Unity UGUI
- **Pipeline**: Universal Render Pipeline (URP)

## Key Packages and Dependencies

From `Packages/manifest.json`:
- `com.unity.netcode.gameobjects`: 2.4.3 (Multiplayer networking)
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
│   ├── UI/               # User interface components
│   │   ├── Objects/      # UI objects (PlayerTehaiView, TileView, etc.)
│   │   └── Timers/       # Timer management
│   ├── Networking/       # Client networking layer
│   ├── Data/            # Client data structures
│   └── Utils/           # Client utilities
├── Server/               # Server-side code
│   ├── GameRoom.cs      # Game room management
│   ├── ServerLobby.cs   # Lobby management
│   ├── Handlers/        # Message handlers
│   └── Networking/      # Server networking layer
├── Shared/              # Shared domain logic
│   ├── Domain/Mahjong/  # Mahjong game logic
│   │   ├── Tiles/       # Tile representation (Tile.cs, TileDefs.cs)
│   │   ├── Tehai/       # Hand management (Tehai.cs, Fuuro.cs)
│   │   ├── Agari/       # Winning logic
│   │   ├── Shanten/     # Hand efficiency calculation
│   │   ├── Game/        # Game state management
│   │   └── Rules/       # Game rules and scoring
│   ├── Points/          # Points and scoring system
│   ├── Abstractions/    # Interface definitions
│   └── Networking/      # Shared networking utilities
└── Editor/              # Editor tools and test utilities
    ├── Helpers/         # Editor utilities (PivotTools.cs)
    └── Testers/         # Test tools for game logic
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
- `IPlayerTehaiView.cs`: Interface for tile view implementations

#### Networking Architecture
- Uses Unity Netcode for GameObjects
- `ClientNetworkFacade.cs` and `ServerNetworkFacade.cs` provide abstraction
- WebSocket transport implementation available
- Mjai protocol support for compatibility with existing mahjong servers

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

### MVP Pattern
The UI follows MVP (Model-View-Presenter) pattern:
- **View**: `PlayerTehaiView.cs` and related UI components
- **Model**: Domain objects like `Tehai`, `Tile`
- **Presenter**: Implemented in UI components for business logic separation

### Current Development Focus
Based on git history and recent commits:
- UI/UX improvements and refactoring
- Multiplayer networking implementation
- Game logic implementation (tiles, hands, scoring)
- Scene setup and prefabs

## Testing Strategy
- Editor test tools available via `Tools/Mahjong/` menu
- Test files in `Editor/Testers/` provide quick validation of core game logic
- No external test runner configuration - use Unity Test Framework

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