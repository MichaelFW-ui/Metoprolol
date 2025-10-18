# Bugs

| 中文阶段        | 英文阶段        | 建议标签（Markdown tag） |
| ----------- | ----------- | ------------------ |
| 待处理         | To Do       | `#todo`            |
| 已定位         | Diagnosed   | `#diagnosed`       |
| 修复中         | In Progress | `#inprogress`      |
| 待测试         | To Verify   | `#verify`          |
| 已完成         | Done        | `#done`            |
| 无法复现 / 暂不修复 | Won’t Fix   | `#wontfix`         |



## 前后设计不一致(To Verify)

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

## 振听没有常态化显示(TO DO)

## 倒牌方向不对(TO DO)

## 倒牌桌面牌河丢失(TO DO)

## 倒牌没有隐藏UI(TO DO)

## 食替没有传递禁止弃牌信息(TO DO)

## Agent打牌太快(TO DO)

## LazyVim有严重的Spell Check问题（好像和项目没有关系？）(TO DO)

## Tile 过多(Done)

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