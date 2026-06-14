# Bugs

| 中文阶段        | 英文阶段        | 建议标签（Markdown tag） |
| ----------- | ----------- | ------------------ |
| 待处理         | To Do       | `#todo`            |
| 已定位         | Diagnosed   | `#diagnosed`       |
| 修复中         | In Progress | `#inprogress`      |
| 待测试         | To Verify   | `#verify`          |
| 已完成         | Done        | `#done`            |
| 无法复现 / 暂不修复 | Won't Fix   | `#wontfix`         |

## 有红5的时候，吃牌没有跳出来选项，导致用普通5吃了  (To Do)

## 部分情况下倒牌依然会出现埋进桌面的情况。 (To Do)

## 打牌过程中出现的报错(Won't Fix)


ArgumentOutOfRangeException: Index was out of range. Must be non-negative and less than the size of the collection.
Parameter name: index
System.Collections.Generic.List`1[T].get_Item (System.Int32 index) (at <314938d17f3848e8ac683e11b27f62ee>:0)
TableView.FuuroTehai (System.Int32 playerIdUIDomain, FuuroType fuuroType, System.Collections.Generic.List`1[T] tiles, System.Int32 consumedFrom) (at Assets/Scripts/Client/UI/Objects/TableView.cs:461)
TableView.AddFuuro (System.Int32 playerIdUIDomain, Fuuro fuuroTranslated) (at Assets/Scripts/Client/UI/Objects/TableView.cs:491)
MatchMjaiPresenter.HandleMjaiUIOnTable (MjaiEvent evui) (at Assets/Scripts/Client/Bootstrap/MatchMjaiPresenter.cs:340)
MatchMjaiPresenter.HandleMjaiEventUI (MjaiEvent ev, MjaiEvent uiEvent) (at Assets/Scripts/Client/Bootstrap/MatchMjaiPresenter.cs:316)
MatchMjaiPresenter.HandleMjaiEventPlayerState (MjaiEvent ev) (at Assets/Scripts/Client/Bootstrap/MatchMjaiPresenter.cs:1290)
MatchMjaiPresenter.HandleMjaiBatch (Networking.Protocol.MjaiBatchDto batch, System.Collections.Generic.IReadOnlyList`1[T] events) (at Assets/Scripts/Client/Bootstrap/MatchMjaiPresenter.cs:163)
MatchCore.OnMjaiBatchReceived (Networking.Protocol.MjaiBatchDto batch) (at Assets/Scripts/Client/Bootstrap/MatchCore.cs:191)
ClientNetworkFacade+<>c__DisplayClass11_0.<OnMjaiBatchReceived>b__0 () (at Assets/Scripts/Client/Networking/ClientNetworkFacade.cs:86)
MainThreadDispatcher.Update () (at Assets/Scripts/Shared/Utils2/MainThreadDispatcher.cs:20)
UnityEngine.Debug:LogException(Exception)
MainThreadDispatcher:Update() (at Assets/Scripts/Shared/Utils2/MainThreadDispatcher.cs:24)


## 结束对局后并没有显示任何信息 (To Do)

可能是因为，做到一半没做完吧。

## Agent打牌太快 (To Do)

## ClearAllViews表现和预期不一致 (To Do)
他一直都是用错误的方式展示的。我操了。
应该解决掉Rotator的问题这个会自然解决。

## 倒牌没有隐藏UI (Done)

## 动画抢占逻辑复杂。之后需要重构 (To Do)

## 场风盘没有轮换自风，只旋转了 (To Do)

## 对局中断开网络连接会卡死 (To Do)

## 手牌的Rotator可能有事实错误 (To Do)
应当提供自动恢复机制。最直接的问题，他妈的，ClearAllViews不会旋转回来；

## 振听没有常态化显示 (To Do)

## 食替没有传递禁止弃牌信息 (To Do)

## 任何情况下都没有和牌键和自摸键 (Done)
怀疑PlayerState有问题。CalculateNextShantenNeeds?这个吗？

## 按钮没有显示完整。Pon+Ron情况。 (To Verify)
和没有办法和牌是一个问题。

## 最左边的手牌会被振听标志影响发生抖动 (To Verify)

振听标志被蹭到会消失，消失之后又会回到手牌，重新出现振听标志，然后循环。

## 流局无法计算听牌 (Done)

我认为是流局的时候，默认传入了太多的tsumohai。导致都以为有呢。
```
Assertion failed
UnityEngine.Debug:Assert (bool)
Shanten:CalculateShanten (Tehai,bool,bool) (at Assets/Scripts/Shared/Domain/Mahjong/Shanten/Shanten.cs:33)
RyukyokuTenpaiContext:ComputeWaits (Tehai) (at Assets/Scripts/Client/Bootstrap/RyukyokuTenpaiContext.cs:100)
RyukyokuTenpaiContext:UpdateSeat (int,System.Collections.Generic.IEnumerable`1<string>,string) (at Assets/Scripts/Client/Bootstrap/RyukyokuTenpaiContext.cs:52)
MatchMjaiPresenter:UpdateRyukyokuContext (RevealAllPlayerTehaiEvent) (at Assets/Scripts/Client/Bootstrap/MatchMjaiPresenter.cs:1147)
MatchMjaiPresenter:HandleMjaiUIOnTable (MjaiEvent) (at Assets/Scripts/Client/Bootstrap/MatchMjaiPresenter.cs:341)
MatchMjaiPresenter:HandleMjaiEventUI (MjaiEvent) (at Assets/Scripts/Client/Bootstrap/MatchMjaiPresenter.cs:253)
MatchMjaiPresenter:HandleMjaiEventPlayerState (MjaiEvent) (at Assets/Scripts/Client/Bootstrap/MatchMjaiPresenter.cs:1218)
MatchMjaiPresenter:HandleMjaiBatch (Networking.Protocol.MjaiBatchDto,System.Collections.Generic.IReadOnlyList`1<MjaiEvent>) (at Assets/Scripts/Client/Bootstrap/MatchMjaiPresenter.cs:100)
MatchCore:OnMjaiBatchReceived (Networking.Protocol.MjaiBatchDto) (at Assets/Scripts/Client/Bootstrap/MatchCore.cs:187)
ClientNetworkFacade/<>c__DisplayClass11_0:<OnMjaiBatchReceived>b__0 () (at Assets/Scripts/Client/Networking/ClientNetworkFacade.cs:83)
MainThreadDispatcher:Update () (at Assets/Scripts/Shared/Utils2/MainThreadDispatcher.cs:20)
```

## Tile 过多 (Done)

```
ArgumentException: Too many tiles 15
Shanten.CalculateShantenRegular (System.Int32[] tiles34) (at
<8668975a403b4601a4ca12f3cb6bbe87>:0)
Shanten.CalculateShanten (System.Int32[] tiles34, System.Boolean useChiitoitsu, System.Boolean
useKokushi) (at <8668975a403b4601a4ca12f3cb6bbe87>:0)
Shanten.CalculateShanten (Tehai tehai, System.Boolean useChiitoitsu, System.Boolean
useKokushi) (at <8668975a403b4601a4ca12f3cb6bbe87>:0)
PlayerState.UpdateShantenDiscards () (at <8668975a403b4601a4ca12f3cb6bbe87>:0)
PlayerState.Tsumo (MjaiEvent e) (at <8668975a403b4601a4ca12f3cb6bbe87>:0)
PlayerState.UpdateInner (MjaiEvent mjaiEvent, System.Boolean keepCansOnAnnounce) (at
<8668975a403b4601a4ca12f3cb6bbe87>:0)
PlayerState.UpdateWithKeepCans (MjaiEvent mjaiEvent, System.Boolean keepCansOnAnnounce) (at
<8668975a403b4601a4ca12f3cb6bbe8:7>:0)
Rethrow as Exception: on event TsumoEvent
PlayerState.UpdateWithKeepCans (MjaiEvent mjaiEvent, System.Boolean keepCansOnAnnounce) (at
<8668975a403b4601a4ca12f3cb6bbe87>:0)
PlayerState.Update (MjaiEvent mjaiEvent) (at <8668975a403b4601a4ca12f3cb6bbe87>:0)
BoardState.Broadcast (MjaiEvent ev) (at <8668975a403b4601a4ca12f3cb6bbe87>:0)
BoardState.Step (MjaiEvent[] reactions) (at <8668975a403b4601a4ca12f3cb6bbe87>:0)
BoardState.Poll (MjaiEvent[] reactions, System.Boolean[]& actionCandidate) (at
<8668975a403b4601a4ca12f3cb6bbe87>:0)
Game.Poll (MjaiEvent[] reactions, System.Boolean[]& actionCandidate) (at
<8668975a403b4601a4ca12f3cb6bbe87>:0)
GameRoom.Poll () (at <8668975a403b4601a4ca12f3cb6bbe87>:0)
ServerRoomCore.OnPlayerActionCollectionCompleted (CollectionsCompletedArgs args) (at
<8668975a403b4601a4ca12f3cb6bbe87>:0)
GameRoom.CheckMoveOn () (at <8668975a403b4601a4ca12f3cb6bbe87>:0)
ServerRoomCore.CheckAllMoveOn () (at <8668975a403b4601a4ca12f3cb6bbe87>:0)
ServerGameCore.Update () (at <8668975a403b4601a4ca12f3cb6bbe87>:0)
```

## 倒牌后多余手牌被SetActive了 (Done)

过早ClearAllViews导致的。

## 倒牌方向不对 (Done)

难道又是动画冲突吗？
两种可能性，第一种是流局动画冲突，第二种是服务器发送的流局信息错误，修复了第二个之后，才解决问题。
应该是assertion导致的程序序列不对，或者什么情况。总之现在LayBackward能看，标一个Done吧。

## 倒牌桌面牌河丢失 (Done)

过早ClearAllViews导致的。

## 前后设计不一致 (Done)

```
Assertion failed
UnityEngine.Debug:Assert (bool)
Shanten:CalculateShanten (Tehai,bool,bool) (at Assets/Scripts/Shared/Domain/Mahjong/Shanten/Shanten.cs:33)
Shanten:CalculateNextShantenNeeds (Tehai,bool,bool) (at Assets/Scripts/Shared/Domain/Mahjong/Shanten/Shanten.cs:70)
PlayerState:UpdateWaitsAndFuriten () (at Assets/Scripts/Shared/Domain/Mahjong/Player/PlayerState.cs:1262)
PlayerState:Dahai (MjaiEvent) (at Assets/Scripts/Shared/Domain/Mahjong/Player/PlayerState.cs:745)
PlayerState:UpdateInner (MjaiEvent,bool) (at Assets/Scripts/Shared/Domain/Mahjong/Player/PlayerState.cs:290)
PlayerState:UpdateWithKeepCans (MjaiEvent,bool) (at Assets/Scripts/Shared/Domain/Mahjong/Player/PlayerState.cs:250)
PlayerState:Update (MjaiEvent) (at Assets/Scripts/Shared/Domain/Mahjong/Player/PlayerState.cs:243)
MatchMjaiPresenter:HandleMjaiEventPlayerState (MjaiEvent) (at Assets/Scripts/Client/Bootstrap/MatchMjaiPresenter.cs:1214)
MatchMjaiPresenter:HandleMjaiBatch (Networking.Protocol.MjaiBatchDto,System.Collections.Generic.IReadOnlyList`1<MjaiEvent>) (at Assets/Scripts/Client/Bootstrap/MatchMjaiPresenter.cs:100)
MatchCore:OnMjaiBatchReceived (Networking.Protocol.MjaiBatchDto) (at Assets/Scripts/Client/Bootstrap/MatchCore.cs:187)
ClientNetworkFacade/<>c__DisplayClass11_0:<OnMjaiBatchReceived>b__0 () (at Assets/Scripts/Client/Networking/ClientNetworkFacade.cs:83)
MainThreadDispatcher:Update () (at Assets/Scripts/Shared/Utils2/MainThreadDispatcher.cs:20)
```


## 对局开始时整理手牌没有等待动画完成 (Done)
经典动画抢占问题。需要重构动画的部分。

## 按下立直不能取消 (Done)

## 服务器事实上没有记录玩家注册信息 (Done)

## 牌山有时候少几张。 (Done)
 BYD牌山多摸一张。而且，摸完了也报错，纯神经病。

## 立直之后仍能自由切牌 (Done)

诡异啊我不是设计了吗。
设计了手牌上的Override。拆东墙补西墙。

## 第一次切牌不能摸切 (Done)
是动画抢占问题。

## 门清听牌报错 (Done)

原因是错误将index当成手牌。

```
ArgumentException: 不能从此牌构成顺子
Menzen.FromShuntsu (Tile tile) (at Assets/Scripts/Shared/Domain/Mahjong/Tehai/Menzen.cs:14)
DivWorker+<>c.<.ctor>b__8_1 (System.Byte i) (at Assets/Scripts/Shared/Domain/Mahjong/Agari/AgariCalculator.cs:429)
System.Linq.Enumerable+SelectListIterator`2[TSource,TResult].ToList () (at <5aebfe1c65ec4623a20c903ee295186d>:0)
System.Linq.Enumerable.ToList[TSource] (System.Collections.Generic.IEnumerable`1[T] source) (at <5aebfe1c65ec4623a20c903ee295186d>:0)
DivWorker..ctor (AgariCalculator calc, System.Int32[] tile14, Div div, YakuResult yaku) (at Assets/Scripts/Shared/Domain/Mahjong/Agari/AgariCalculator.cs:429)
AgariCalculator+<>c__DisplayClass45_0.<SearchYakusImpl>b__0 (Div div) (at Assets/Scripts/Shared/Domain/Mahjong/Agari/AgariCalculator.cs:201)
System.Linq.Utilities+<>c__DisplayClass2_0`3[TSource,TMiddle,TResult].<CombineSelectors>b__0 (TSource x) (at <5aebfe1c65ec4623a20c903ee295186d>:0)
System.Linq.Enumerable+SelectListIterator`2[TSource,TResult].MoveNext () (at <5aebfe1c65ec4623a20c903ee295186d>:0)
System.Linq.Enumerable.TryGetFirst[TSource] (System.Collections.Generic.IEnumerable`1[T] source, System.Func`2[T,TResult] predicate, System.Boolean& found) (at <5aebfe1c65ec4623a20c903ee295186d>:0)
System.Linq.Enumerable.FirstOrDefault[TSource] (System.Collections.Generic.IEnumerable`1[T] source, System.Func`2[T,TResult] predicate) (at <5aebfe1c65ec4623a20c903ee295186d>:0)
AgariCalculator.SearchYakusImpl (System.Boolean returnIfAny) (at Assets/Scripts/Shared/Domain/Mahjong/Agari/AgariCalculator.cs:200)
AgariCalculator.HasYaku () (at Assets/Scripts/Shared/Domain/Mahjong/Agari/AgariCalculator.cs:172)
PlayerState.CanDiscardAndRonWaitTileWhileHasYaku (Tile discardTile, Tile ronTile) (at Assets/Scripts/Shared/Domain/Mahjong/Player/PlayerState.cs:1617)
MatchHandPresenter.TryCreateTenpaiInfo (Tile discardTile, System.Int32 discard34Index, System.Boolean riichi, Shanten shanten, PlayerTehaiTenpaiPresenter+TenpaiInfo& info) (at Assets/Scripts/Client/Bootstrap/MatchHandPresenter.cs:249)
MatchHandPresenter.BuildMenzenTenpaiInfo (Tehai tehai, System.Boolean riichi) (at Assets/Scripts/Client/Bootstrap/MatchHandPresenter.cs:191)
MatchHandPresenter.ApplyTenpaiMapping (System.Boolean hasYakuRiichi, System.Boolean setTenpaiPresenterRiichi) (at Assets/Scripts/Client/Bootstrap/MatchHandPresenter.cs:136)
MatchHandPresenter.BuildHandOptions (ActionCandidate lastCans) (at Assets/Scripts/Client/Bootstrap/MatchHandPresenter.cs:88)
MatchMjaiPresenter.HandleUICans (ActionCandidate lastCans, MjaiEvent ev) (at Assets/Scripts/Client/Bootstrap/MatchMjaiPresenter.cs:455)
MatchMjaiPresenter.HandleMjaiEventPlayerState (MjaiEvent ev) (at Assets/Scripts/Client/Bootstrap/MatchMjaiPresenter.cs:1227)
MatchMjaiPresenter.HandleMjaiBatch (Networking.Protocol.MjaiBatchDto batch, System.Collections.Generic.IReadOnlyList`1[T] events) (at Assets/Scripts/Client/Bootstrap/MatchMjaiPresenter.cs:100)
MatchCore.OnMjaiBatchReceived (Networking.Protocol.MjaiBatchDto batch) (at Assets/Scripts/Client/Bootstrap/MatchCore.cs:187)
ClientNetworkFacade+<>c__DisplayClass11_0.<OnMjaiBatchReceived>b__0 () (at Assets/Scripts/Client/Networking/ClientNetworkFacade.cs:83)
MainThreadDispatcher.Update () (at Assets/Scripts/Shared/Utils2/MainThreadDispatcher.cs:20)
UnityEngine.Debug:LogException(Exception)
MainThreadDispatcher:Update() (at Assets/Scripts/Shared/Utils2/MainThreadDispatcher.cs:24)
```

## LazyVim有严重的Spell Check问题（好像和项目没有关系？） (Won't Fix)

## 配牌出现bug，无法稳定复现 (Won't Fix)

```
IndexOutOfRangeException: Index was outside the bounds of the array.
PlayerState.AddDoraIndicator (Tile tile) (at <cbf0ba71cbd84e0d833b93095303eea6>:0)
PlayerState.StartKyoku (MjaiEvent e) (at <cbf0ba71cbd84e0d833b93095303eea6>:0)
PlayerState.UpdateInner (MjaiEvent mjaiEvent, System.Boolean keepCansOnAnnounce) (at
<cbf0ba71cbd84e0d833b93095303eea6>:0)
PlayerState.UpdateWithKeepCans (MjaiEvent mjaiEvent, System.Boolean keepCansOnAnnounce) (at
<cbf0ba71cbd84e0d833b93095303eea6>:0)
Rethrow as Exception: on event StartKyokuEvent
PlayerState.UpdateWithKeepCans (MjaiEvent mjaiEvent, System.Boolean keepCansOnAnnounce) (at
<cbf0ba71cbd84e0d833b93095303eea6>:0)
PlayerState.Update (MjaiEvent mjaiEvent) (at <cbf0ba71cbd84e0d833b93095303eea6>:0)
BoardState.Broadcast (MjaiEvent ev) (at <cbf0ba71cbd84e0d833b93095303eea6>:0)
BoardState.Haipai () (at <cbf0ba71cbd84e0d833b93095303eea6>:0)
BoardState.Step (MjaiEvent[] reactions) (at <cbf0ba71cbd84e0d833b93095303eea6>:0)
BoardState.Poll (MjaiEvent[] reactions, System.Boolean[]& actionCandidate) (at
<cbf0ba71cbd84e0d833b93095303eea6>:0)
Game.Poll (MjaiEvent[] reactions, System.Boolean[]& actionCandidate) (at
<cbf0ba71cbd84e0d833b93095303eea6>:0)
GameRoom.Poll () (at <cbf0ba71cbd84e0d833b93095303eea6>:0)
ServerRoomCore.OnPlayerActionCollectionCompleted (CollectionsCompletedArgs args) (at
<cbf0ba71cbd84e0d833b93095303eea6>:0)
GameRoom.CheckMoveOn () (at <cbf0ba71cbd84e0d833b93095303eea6>:0)
ServerRoomCore.CheckAllMoveOn () (at <cbf0ba71cbd84e0d833b93095303eea6>:0)
ServerGameCore.Update () (at <cbf0ba71cbd84e0d833b93095303eea6>:0)
```
