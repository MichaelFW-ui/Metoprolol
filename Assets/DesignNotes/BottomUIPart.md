# BottomUIPart 使用说明

> 底部 UI 主要由手牌视图（`PlayerTehaiUIView`）、操作面板（`ButtonPanelLayout`）、候选按钮列表（`InfoButtonListView`）、听牌提示（`PlayerTehaiTenpaiPresenter` + `TenpaiListView`）组成。本文件整理这些脚本的对外 API、内部协作方式，以及仓库内提供的调试脚本。默认语言为中文。

## 1. PlayerTehaiUIView（手牌区）

**脚本位置**：`Assets/Scripts/Client/UI/Panels/PlayerTehaiUIView.cs`

### 1.1 对外 API

| 方法/属性 | 说明 |
| --- | --- |
| `void SetHand(List<string> codes, bool lastIsTsumo)` | 直接刷新手牌，`codes` 为从左到右的牌码，`lastIsTsumo` 为末牌是否自摸牌。内部会重算布局。 |
| `void SetHandNoAnim(List<string> codes, bool lastIsTsumo)` | 同上，但跳过动画。适合 UI 初始化或测试场景。 |
| `void InitialHandWithDrawAnim(List<string> codes)` | 13 张开局发牌动画（4+4+4+1）。确保参数长度 ≥ 13。 |
| `void SetTsumoWithoutHand(string tsumoCode)` | 在当前手牌基础上追加自摸牌并刷新布局。 |
| `void DiscardAt(int idx)` | 将第 `idx` 张牌移至末尾并隐藏，实际数量减一。配合 `ConformLast()` 完成打牌动画后归位。 |
| `void FuuroAt(List<Tile> tiles)` | 根据传入的 `Tile` 列表（副露消耗的牌）隐藏对应 UI。 |
| `void ConformLast()` | 根据当前状态重新排布手牌，在 AfterDahai 状态下执行整体归位动画。 |
| `void ResetAll()` | 重置为初始快照位置，同时重新启用交互。 |
| `List<TileImage> GetTileImages()` | 返回内部持有的 `TileImage` 列表，供其他系统（如测试、悬停逻辑）访问。 |
| `void SetBannedByRulesForCode(string code, bool banned)` / `void ClearAllBan()` | 设置/清除某牌码的“规则禁止”状态，会同步影响 `TileInteractable`。 |
| `void SetFuritenIndicatorVisible(bool visible)` | 控制序列化的 `furitenIndicator`（UI 节点）显隐，用于提醒玩家“当前振听”。 |

### 1.2 内部协作点

- 每张牌使用 `TileImage + TileInteractable` 组合。`PlayerTehaiUIView` 在 `OnEnable` 时自动绑定点击事件（`onClickCodeWithIndex`）。
- `TileInteractable.OrderIndex` 用于悬停映射，由 `UpdateTileOrderMetadata` 维护。
- 布局逻辑依赖 `TileImage.currentUIWidth`，若 UI 在隐藏状态下刷新，可结合 `TileImage.SafeApply()`。

### 1.3 调试脚本

- `Assets/Scripts/Client/Utils/utils/TestTehaiUIAnim.cs`
  - 空格键依次执行开局、抓牌、打牌、副露、禁牌等操作，展示核心 API 的配套使用方式。

## 2. ButtonPanelLayout（操作按钮面板）

**脚本位置**：`Assets/Scripts/Client/UI/Panels/ButtonPanelLayout.cs`

### 2.1 对外 API

| 成员 | 说明 |
| --- | --- |
| `ButtonActionEvent OnActionInvoked` | UnityEvent`<ButtonType, Tile[]>`。按钮被确认时触发。`Tile[]` 为候选选择结果（若无候选则为空数组）。 |
| `void SetActions(List<ButtonActionOption> options)` | 设定当前可用的按钮及候选。传入空列表时自动进入 Hidden 状态。 |
| `void SetRiichi()` / `void UnsetRiichi()` | 对 `TileInteractable` 施加“只有听牌可点”的约束/解除约束，同时清理振听指示。通常由 `PlayerTehaiTenpaiPresenter` 间接调用。 |

`ButtonActionOption` 结构：

```csharp
public class ButtonActionOption
{
    public ButtonType type;                     // 对应按钮类型
    public List<List<Tile>> candidateTiles;     // 候选组合（0/1：直接触发；>1：进入 InfoButtonListView）
}
```

### 2.2 状态机说明

| 状态 | 触发方式 | UI 表现 |
| --- | --- | --- |
| Hidden | `SetActions(null)` / `SetActions(empty)` / `TriggerAndHide` | 所有按钮隐藏。 |
| Standard | `SetActions` 启用普通按钮 | 使用布局配置（`ButtonLayoutDatabase` 或 fallback）摆放按钮。 |
| CandidateSelection | 某按钮的 `candidateTiles.Count > 1` | 第 2 个锚点显示 `InfoButtonListView`，第 4 个锚点显示 Cancel。候选点击后回到 Standard。 |

### 2.3 调试脚本

- `Assets/Scripts/Client/Utils/utils/TestButtonPanelLayout.cs`
  - 自动注入 Riichi/Chi/Pon/Cancel 四键，Chi 带两组候选。空格键可重置布局。
- `Assets/Scripts/Client/Utils/utils/TestRiichiButtonAndTenpai.cs`
  - 结合听牌逻辑演示 Riichi → 候选 → Cancel 的完整流程。Riichi 后仅保留 Cancel 按钮。

## 3. InfoButtonListView（候选按钮列表）

**脚本位置**：`Assets/Scripts/Client/UI/Panels/InfoButtonListView.cs`

### 3.1 对外 API

| 成员 | 说明 |
| --- | --- |
| `InfoButtonClickEvent OnInfoButtonClicked` | UnityEvent`<int, Tile[]>`。`int` 为按钮序号，`Tile[]` 为该按钮的听牌组合。 |
| `void SetButtonGroups(List<List<Tile>> tileGroups)` | 根据牌组生成按钮，每个按钮实例化 `InfoTileListView` 预制体。 |
| `void Clear()` | 手动释放当前实例。内部已有 `SetButtonGroups` 自动清理。 |

### 3.2 内部协作

- 预制体必须同时挂 `InfoTileListView` 与 `Button`。
- `tileSlots`（在 `InfoTileListView` 内）通过 `SetTiles` 接收最多 4 张牌，缺失槽位自动 `SetActive(false)`。

### 3.3 调试脚本

- `Assets/Scripts/Client/Utils/utils/TestInfoButtonListView.cs`
  - 传入多组牌码，监听 `OnInfoButtonClicked`，用于验证 UI 构建及事件输出。

## 4. Tenpai 展示链路

组件关系：`PlayerTehaiTenpaiPresenter`（桥接手牌与 UI） → `TenpaiListView` → `TenpaiUnitView`/`TileColorTint`

### 4.1 PlayerTehaiTenpaiPresenter

**位置**：`Assets/Scripts/Client/UI/Panels/PlayerTehaiTenpaiPresenter.cs`

| 对外 API | 说明 |
| --- | --- |
| `void SetTenpaiInformation(Dictionary<Tile, TenpaiInfo> mapping)` | 设定听牌映射，键为具体牌面（通过 `Tile.ToString()` 区分）。 |
| `void ClearTenpaiInformation()` | 清空映射并隐藏 UI。 |
| `void SetRiichi()` / `void UnsetRiichi()` | 仅允许映射内的牌交互，并与 `PlayerTehaiUIView.SetFuritenIndicatorVisible(false)` 配合。 |

`TenpaiInfo` 结构：

```csharp
public struct TenpaiInfo
{
    public List<TenpaiListView.TenpaiCandidate> candidates; // 听牌列表（牌面+剩余枚数）
    public bool isNoYaku;                                   // 是否“无役”提示
    public bool furiten;                                    // 是否振听
}
```

内部行为：
- 绑定 `PlayerTehaiUIView` 中每张牌的 `TileInteractable.onHoverEnterCode`/`onHoverExitCode`。
- 悬停时根据牌面字符串查表，调用 `TenpaiListView.SetData(...)` 并同步 `PlayerTehaiUIView.SetFuritenIndicatorVisible(furiten)`。
- 移出悬停即隐藏列表并关闭振听指示。

### 4.2 TenpaiListView & TenpaiUnitView

| 类 | 主要职责 |
| --- | --- |
| `TenpaiListView.SetData(List<TenpaiCandidate> candidates, bool isNoYaku, bool isFuriten)` | 根据听牌种类刷新子项，`isFuriten` 会传递给单元格。宽度按 `133.33f * count + 166.67f` 计算（最少按 2 种牌处理，避免过窄）。 |
| `TenpaiListView.UpdateNoYaku(bool)` | 手动控制“无役”提示（presenter 在隐藏时会传 `false`）。 |
| `TenpaiUnitView.SetData(Tile tile, int remain, bool isFuriten)` | 显示单张听牌及剩余枚数，若振听则调用 `TileColorTint.SetDisabled()`。 |
| `TenpaiUnitView.ResetVisual()` | 重置颜色，供列表隐藏冗余单元时调用。 |

### 4.3 TileColorTint

提供轻量级颜色调节：

```csharp
void SetColor(Color color);
void SetDisabled();      // 预设灰显色（默认 0.35f 灰度）
void ResetColor();
```

### 4.4 调试脚本

- `Assets/Scripts/Client/Utils/utils/TestRiichiButtonAndTenpai.cs`
  - 演示立直前后听牌映射的切换：初始 `3m` 标记 `furiten = true`，立直后重新设置映射将 `isNoYaku` 切换，悬停提示会同步更新。

## 5. TileImage 扩展说明

`TileImage` 是牌面渲染基础。最近补充了以下行为：

- `Apply()` 内若高度未准备好且物体处于激活状态，才会重新排队 `StartCoroutine(ApplyAfterLayoutPass())`，避免隐藏对象重复申请协程。
- `SafeApply()`/`ApplyAfterLayoutPass()` 用于在布局完成后再刷新材质，UI 初始化时注意保持物体激活。

## 6. 调试/测试脚本一览

| 脚本 | 作用 |
| --- | --- |
| `TestTehaiUIAnim` | 手牌动画 & 打牌动作演示。 |
| `TestButtonPanelLayout` | 操作面板布局与候选按钮验证。 |
| `TestInfoButtonListView` | 独立验证候选按钮列表及事件。 |
| `TestRiichiButtonAndTenpai` | 联动测试（手牌、听牌信息、立直按钮）。 |

> 建议在编辑器场景中单独挂载这些测试脚本验证 UI 逻辑，再与实际网络/游戏流程整合。

## 7. 集成建议

1. **初始化顺序**：
   - 先通过 `PlayerTehaiUIView.SetHandNoAnim()` 或 `InitialHandWithDrawAnim()` 初始化手牌。
   - 再调用 `PlayerTehaiTenpaiPresenter.SetTenpaiInformation()` 提供听牌映射。
   - 最后用 `ButtonPanelLayout.SetActions()` 渲染操作按钮。

2. **候选二次确认**：
   - 若 `ButtonActionOption.candidateTiles.Count > 1`，按钮会进入候选界面。监听 `InfoButtonListView.OnInfoButtonClicked` → `ButtonPanelLayout.OnActionInvoked` 链路即可获得最终确认的 `Tile[]`。

3. **立直/振听处理**：
   - 玩家进入立直：
     ```csharp
     tenpaiPresenter.SetTenpaiInformation(mappingAfterRiichi);
     tenpaiPresenter.SetRiichi();
     buttonPanel.SetActions(riichiOptions);  // 例如只保留 Cancel
     ```
   - 取消立直：
     ```csharp
     tenpaiPresenter.UnsetRiichi();
     tenpaiPresenter.SetTenpaiInformation(mappingBeforeRiichi);
     buttonPanel.SetActions(initialOptions);
     ```

4. **视觉一致性**：
   - 若需要手动禁用某些手牌，优先使用 `PlayerTehaiUIView.SetBannedByRulesForCode()`（会驱动交互与颜色）。
   - 听牌列表中的色调请通过 `TenpaiInfo.furiten` 控制，组件内部已处理。

通过以上 API，可在底部 UI 上实现“手牌展示 → 操作选择 → 听牌提示 → 立直限制”的完整流程。如需进一步定制，请以此文档为基础扩展。
