# Table UI 测试工具与 API 速查

> 桌面组件（TableView、PlayerTehaiView 等）配套了多支测试脚本，方便验证动画、放倒、福露等交互。本说明文档总结这些脚本的用途及核心 API，便于美术/策划/程序快速自测。

## 1. PlayerTehai 系列测试

### 1.1 TestTehaiUIAnim
- **位置**：`Assets/Scripts/Client/Utils/utils/TestTehaiUIAnim.cs`
- **用途**：验证 `PlayerTehaiUIView` 的基本流程（发牌、摸牌、打牌、副露、禁牌）。
- **操作**：Play 模式下按空格；脚本会依次调用：
  1. `PlayerTehaiUIView.InitialHandWithDrawAnim`（13 张发牌动画）
  2. `SetTsumoWithoutHand`
  3. `DiscardAt`
  4. `ConformLast`
  5. `FuuroAt`
  6. `SetBannedByRulesForCode`

### 1.2 TestTehaiAnim
- **位置**：`Assets/Scripts/Client/Utils/utils/TestTehaiAnim.cs`
- **用途**：演示 `PlayerTehaiView`（3D 手牌）在 Tehai 状态切换时的动画。
- **重点 API**：
  - `PlayerTehaiView.SetTehai(TehaiUIViewState state, Tehai tehai, bool hasTsumo)`
  - `PlayerTehaiView.ConformLast()`

### 1.3 TestTehaiLayDownAnim
- **位置**：`Assets/Scripts/Client/Utils/utils/TestTehaiLayDownAnim.cs`
- **用途**：测试 `TehaiRotator` 使若干张牌放倒/恢复的效果。
- **操作**：空格循环触发 5 步骤：摸牌、向前放倒、翻回、向后放倒、复位。
- **关键 API**：
  - `TehaiRotator.RotateRange(start, end, LayDownDirection target, LayDownDirection? restore)`

## 2. Dahai（出牌）动画

### TestDahaiAnim
- **位置**：`Assets/Scripts/Client/Utils/utils/TestDahaiAnim.cs`
- **用途**：单次触发 `DahaiAnimController`，模拟手牌飞向河牌的动画。
- **API**：
  - `DahaiAnimController.Play(TileView source, Transform targetAnchor, Action onComplete)`
- **操作**：点击脚本上的 `Test One Shot` 或运行时按空格。

## 3. TableView 全局动画

### 3.1 TestTableAnim
- **位置**：`Assets/Scripts/Client/Utils/utils/TestTableAnim.cs`
- **用途**：检验 `TableView` 的以下行为：
  - 打牌：`ITableView.DahaiTehai(playerId, tileIndex, tsumoGiri, riichi)`
  - 自摸和和了动画：`ITableView.PlayerTsumoAgari(...)`、`ITableView.PlayerRonAgari(...)`
  - 抓牌、复位：`TableView.TsumoTile()`、`TableView.SetTehai()`
- **快捷键**：
  - `1` 打牌
  - `2` 自摸和
  - `3` 荣和
  - `4` 立直打牌
- **注意**：脚本在 Start 时调用 `ResetToInitialHand()`，确保手牌统一状态。

### 3.2 TestTableFuuro
- **位置**：`Assets/Scripts/Client/Utils/utils/TestTableFuuro.cs`
- **用途**：测试福露添加/清理。
- **API**：`TableView.AddFuuro(playerId, fuuro)`、`TableView.ClearMelds(playerId)`
- **快捷键**：
  - `1/2/3`：从不同方碰 `Pon`
  - `4/5/6`：从不同方杠 `Kan`
  - `7`：暗杠 `Ankan`
  - `8`：清除 melds

## 4. 集成建议

- 测试脚本默认依赖场景里已经布置好的 `TableView` / `PlayerTehaiView` / `TileView` 等对象，请在调试场景中挂载，避免污染正式场景。
- 建议先执行 `ResetToInitialHand()` 或脚本提供的初始化方法，确保测试可重复。
- 测试脚本均支持键盘触发，便于快速验证动画顺序与状态切换。

## 5. 相关底层 API（简列）

| 组件 | 常用方法 |
| --- | --- |
| `TableView` | `SetTehai`, `TsumoTile`, `DahaiTehai`, `AddFuuro`, `ClearMelds`, `PlayerTsumoAgari`, `PlayerRonAgari` |
| `PlayerTehaiView` | `SetTehai`, `ResetAll`, `GetTileViews`, `ConformLast` |
| `MeldStripLayout3D` | 由 `TableView.GetMeldStrip(playerId)` 获取，供福露摆放 |
| `DahaiAnimController` | `Play` |
| `TehaiRotator` | `RotateRange`

使用这些测试脚本/方法可以快速验证桌面 UI 是否符合预期，并为后续 Presenter 填写逻辑提供对照。
