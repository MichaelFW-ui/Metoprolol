# Table UI API 速查

> 本文档整理桌面相关组件提供的核心 API，方便在逻辑/Presenter 或调试脚本中调用。所有类型均位于 `Assets/Scripts/Client/UI/Objects/` 与 `Assets/Scripts/Client/UI/Panels/` 目录。

## 1. PlayerTehaiView（3D 手牌）

### 1.1 手牌布局
- `void SetTehai(TehaiUIViewState state, Tehai hand, bool hasTsumo)`：切换指定玩家的 3D 手牌，`hasTsumo=true` 代表最后一张是自摸牌，会放在末位。
- `void ConformLast()`：根据当前状态重新排布末牌（自摸位 / 副露后归位等）。
- `void ResetAll()`：复位初始快照位置并重新启用交互。

### 1.2 访问辅助
- `List<TileView> GetTileViews()`：返回当前持有的牌视图列表。
- `TehaiRotator GetRotator()`：获取挂载的 `TehaiRotator`，可用于牌组放倒。

## 2. TehaiRotator

- `void RotateRange(int start, int end, LayDownDirection target, LayDownDirection? restore = null)`：将指定区间的牌翻转到 `target`，可选 `restore` 用于回位。

## 3. DahaiAnimController

- `void Play(TileView source, Transform endAnchor, Action onComplete = null)`：执行出牌动画，将 `source` 牌从手牌飞向终点锚点。

## 4. TableView（桌面总控）

### 4.1 基础状态
- `void SetTehai(int playerId, Tehai hand)`：刷新指定玩家手牌（使用 `PlayerTehaiView` 内部逻辑）。
- `PlayerTehaiView GetPlayerTehaiView(int playerId)`、`KawaView GetKawaView(int playerId)`、`MeldStripLayout3D GetMeldStrip(int playerId)`：获取对应视图组件。

### 4.2 出牌/摸牌
- `void TsumoTile(int playerId, Tehai hand, Tile tsumo)`：设置指定玩家摸牌后的手牌（3N+2）。
- `void DahaiTehai(int playerId, int tileIndex, bool tsumoGiri, bool riichi)`：播放打牌动画。`tsumoGiri` 表示是否自摸切牌，`riichi` 控制牌河立直标记。
- `void RemoveLastPai(int playerId)`：从牌河移除最后一张牌（用于吃碰杠还原）。

### 4.3 和牌动画
- `void PlayerTsumoAgari(int playerId, Tehai hand, Tile tsumo)` / `void PlayerRonAgari(int playerId, Tehai hand)`：触发和牌演出。
- `UnityEvent<int> PlayerTsumoAgariCompleted` / `PlayerRonAgariCompleted`：和牌演出完成后的回调。

### 4.4 福露 & 河牌
- `void AddFuuro(int playerId, FuuroBase fuuro)`：向指定玩家添加福露，并刷新 `MeldStripLayout3D`。
- `void ClearMelds(int playerId)`：清空福露。
- `KawaView` 支持 `AddTile(Tile tile, bool riichi)`、`TakeLastTile()` 等操作。

### 4.5 山牌/Yama
- `void SetOya(int oya)`、`void SetDice(int dice)`：设定庄家、骰点（同 `YamaView` 联动）。
- `void YamaDrawInitialTiles()`、`void YamaDrawOneTile()`、`void YamaDrawOneTileFromRinnshan()`：驱动山牌演出。
- `void RevealDoraIndicator(int index, Tile tile)`：翻开宝牌指示牌。

## 5. Tenpai 相关组件

### 5.1 PlayerTehaiTenpaiPresenter
- `void SetTenpaiInformation(Dictionary<Tile, TenpaiInfo>)`：设置听牌映射（含 `furiten` 标记）。
- `void ClearTenpaiInformation()`、`void SetRiichi()`、`void UnsetRiichi()`：管理听牌展示和立直限制。
- `void HandleMjaiBatch(...)`、`HandleGameStarted(...)` 等将在 Presenter 逻辑中实现。

### 5.2 TenpaiListView / TenpaiUnitView
- `TenpaiListView.SetData(List<TenpaiCandidate>, bool isFuriten)`：刷新听牌列表，`TenpaiCandidate` 包含 `Tile tile`、剩余张数和是否有役。
- `TenpaiUnitView.SetData(Tile tile, int remain, bool isFuriten, bool hasYaku)`：展示单个听牌，支持无役状态显示，`furiten` 或无役时调用 `TileColorTint.SetDisabled()`。

## 6. TileColorTint

- `void SetColor(Color)`、`SetDisabled()`、`ResetColor()`：快速控制牌面颜色（用于禁牌/振听等状态提示）。

## 7. PlayerTehaiUIView（2D UI 手牌）

- `SetHand` / `SetHandNoAnim` / `InitialHandWithDrawAnim` / `SetTsumoWithoutHand`：UI 层直接控制。
- `DiscardAt` / `FuuroAt` / `ConformLast` / `ResetAll`：与手牌操作相关的基础 API。
- `SetBannedByRulesForCode` / `ClearAllBan`：禁用/恢复牌交互。
- `SetAllInteractableState(TileInteractable.InteractionState state)`：批量设置所有手牌的交互状态（Active/HoverOnly/Banned/Disabled）。
- `SetFuritenIndicatorVisible(bool)`：控制振听提示。

## 8. ButtonPanelLayout & InfoButtonListView

- `ButtonPanelLayout.SetActions(List<ButtonActionOption>)`：刷新操作按钮。`ButtonActionOption.candidateTiles` 个数 >1 时进入二次选择界面。
- `ButtonPanelLayout.OnActionInvoked`：监听最终按钮确认。
- `InfoButtonListView.SetButtonGroups(List<List<Tile>>)`：构造候选按钮；`OnInfoButtonClicked` 返回按钮索引与牌数组。

## 9. TileInteractable

- `enum InteractionState { Active, HoverOnly, Banned, Disabled }`：定义牌的交互状态。
- `void SetInteractable(bool)`、`SetHoverOnly(bool)`、`SetFullyDisabled(bool)`：设置不同的交互状态。
- `InteractionState CurrentState`：获取当前交互状态。

## 10. MatchMjaiPresenter

- `void HandleMjaiBatch(MjaiBatchDto batch)`：处理Mjai事件批次。
- `void HandleRiichiButtonClicked()`：处理立直按钮点击事件。
- `void ApplyPlayerSelection(string tileCode, int orderIndex)`：应用玩家选择。
- `PlayerState Model`、`PlayerTehaiUIView TehaiView`、`PlayerTehaiTenpaiPresenter TenpaiPresenter` 等：访问各个组件。

## 11. 其它基础类型

- `Tile` / `Tehai` / `FuuroBase`（`FuuroPon/Kan/Ankan`）均在 `Assets/Scripts/Shared/Domain/Mahjong` 下，提供 Mahjong 领域模型。
- `PlayerState.CanDiscardAndHasYaku(Tile discardTile, Tile ronTile)`：检查弃牌后是否有役。

---

通过上述 API，可以快速操作桌面 UI（发牌、打牌、和牌、福露、听牌提示等）。测试脚本只是示例，正式逻辑可直接调用这些方法/事件实现实际的网络/游戏流程。
