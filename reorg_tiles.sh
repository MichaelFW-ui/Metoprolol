#!/usr/bin/env zsh
set -euo pipefail

ROOT="Assets/Scripts"

# 小工具：登记一条迁移
typeset -a MOVES
plan_move() {
  local src="$1" dst="$2"
  MOVES+=("$src|$dst")
}

# 小工具：安全移动（优先 git mv）
safe_move() {
  local src="$1" dst="$2"
  local dstdir
  dstdir="$(dirname "$dst")"
  [[ -d "$dstdir" ]] || mkdir -p "$dstdir"

  if [[ -d .git ]] && command -v git >/dev/null 2>&1; then
    if git ls-files --error-unmatch "$src" >/dev/null 2>&1; then
      git mv -v "$src" "$dst"
      return
    fi
  fi
  mv -vn "$src" "$dst"
}

# ---------- 目标目录（只创建，不移动） ----------
TARGETS=(
  "$ROOT/Shared/Domain/Mahjong/Tiles"
  "$ROOT/Shared/Domain/Mahjong/Shanten"
  "$ROOT/Shared/Domain/Mahjong/Agari"
  "$ROOT/Shared/Domain/Mahjong/Rules"
  "$ROOT/Shared/Domain/Mahjong/Tehai"
  "$ROOT/Shared/Domain/Points"
  "$ROOT/Shared/Protocol/Mjai"
  "$ROOT/Shared/Protocol/Lobby"
  "$ROOT/Shared/Protocol/TopLevel"
  "$ROOT/Shared/Abstractions"
  "$ROOT/Shared/Utils"
  "$ROOT/Gameflow/State"
  "$ROOT/Client/Bootstrap"
  "$ROOT/Client/Networking"
  "$ROOT/Client/UI"
  "$ROOT/Client/Rendering"
  "$ROOT/Client/Timers"
  "$ROOT/Client/Data"
  "$ROOT/Client/Utils"
  "$ROOT/Server/Bootstrap"
  "$ROOT/Server/Networking"
  "$ROOT/Server/Timers"
  "$ROOT/Server/Persistence"
  "$ROOT/Editor/Testers"
)

# ---------- 迁移计划（按你的现有文件逐一规划） ----------

# 1) Client 侧
plan_move "$ROOT/Client/ClientGameCore.cs"      "$ROOT/Client/Bootstrap/ClientGameCore.cs"
plan_move "$ROOT/Client/ClientLogin.cs"         "$ROOT/Client/Bootstrap/ClientLogin.cs"
plan_move "$ROOT/Client/ClientLobby.cs"         "$ROOT/Client/Bootstrap/ClientLobby.cs"
plan_move "$ROOT/Client/ClientInGame.cs"        "$ROOT/Client/Bootstrap/ClientInGame.cs"
plan_move "$ROOT/DontDestroy.cs"                "$ROOT/Client/Bootstrap/DontDestroy.cs"
plan_move "$ROOT/Client/PlayerProfile.cs"       "$ROOT/Client/Data/PlayerProfile.cs"

# Timers
plan_move "$ROOT/Client/MahjongTimer/ClientTimerManager.cs" "$ROOT/Client/Timers/ClientTimerManager.cs"
plan_move "$ROOT/Client/MahjongTimer/PlayerTimer.cs"        "$ROOT/Client/Timers/PlayerTimer.cs"
plan_move "$ROOT/Client/MahjongTimer/TimerUIManager.cs"     "$ROOT/Client/Timers/TimerUIManager.cs"
plan_move "$ROOT/Client/MahjongTimer/ServerTimerManager.cs" "$ROOT/Server/Timers/ServerTimerManager.cs" # 移到服务端

# 2) Editor
for f in "$ROOT/Editor/"*.cs; do
  [[ -e "$f" ]] && plan_move "$f" "$ROOT/Editor/Testers/$(basename "$f")"
done

# 3) Gameflow 层
plan_move "$ROOT/GameLogic/GameCoreHost.cs"     "$ROOT/Gameflow/GameCoreHost.cs"
plan_move "$ROOT/GameLogic/GameRecord.cs"       "$ROOT/Gameflow/GameRecord.cs"
plan_move "$ROOT/GameLogic/PlayerState.cs"      "$ROOT/Gameflow/State/PlayerState.cs"
plan_move "$ROOT/GameLogic/PlayerLobbyState.cs" "$ROOT/Gameflow/State/PlayerLobbyState.cs"

# 4) 领域（Mahjong）
# Tiles
plan_move "$ROOT/GameLogic/Mahjong/Tile.cs"         "$ROOT/Shared/Domain/Mahjong/Tiles/Tile.cs"
plan_move "$ROOT/GameLogic/Mahjong/TileConverter.cs" "$ROOT/Shared/Domain/Mahjong/Tiles/TileConverter.cs"
plan_move "$ROOT/GameLogic/Mahjong/TileDefs.cs"      "$ROOT/Shared/Domain/Mahjong/Tiles/TileDefs.cs"
plan_move "$ROOT/GameLogic/Mahjong/TileUtils.cs"     "$ROOT/Shared/Domain/Mahjong/Tiles/TileUtils.cs"
plan_move "$ROOT/GameLogic/Mahjong/whatname/KawaItem.cs" "$ROOT/Shared/Domain/Mahjong/Tiles/KawaItem.cs"
plan_move "$ROOT/GameLogic/Mahjong/whatname/Sutehai.cs"  "$ROOT/Shared/Domain/Mahjong/Tiles/Sutehai.cs"

# Shanten
plan_move "$ROOT/GameLogic/Mahjong/Shanten.cs" "$ROOT/Shared/Domain/Mahjong/Shanten/Shanten.cs"

# Agari / 役种计分
plan_move "$ROOT/GameLogic/Mahjong/AgariCalculator.cs" "$ROOT/Shared/Domain/Mahjong/Agari/AgariCalculator.cs"
plan_move "$ROOT/GameLogic/Mahjong/AgariTableLoader.cs" "$ROOT/Shared/Domain/Mahjong/Agari/AgariTableLoader.cs"
plan_move "$ROOT/GameLogic/Mahjong/whatname/Agari.cs"       "$ROOT/Shared/Domain/Mahjong/Agari/Agari.cs"
plan_move "$ROOT/GameLogic/Mahjong/whatname/AgariPoint.cs"  "$ROOT/Shared/Domain/Mahjong/Agari/AgariPoint.cs"
plan_move "$ROOT/GameLogic/Mahjong/YakuResult.cs"           "$ROOT/Shared/Domain/Mahjong/Rules/YakuResult.cs"
plan_move "$ROOT/GameLogic/Mahjong/YakuResultCompressed.cs" "$ROOT/Shared/Domain/Mahjong/Rules/YakuResultCompressed.cs"
plan_move "$ROOT/GameLogic/Mahjong/MahjongSettings.cs"      "$ROOT/Shared/Domain/Mahjong/Rules/MahjongSettings.cs"

# Tehai / 面子
plan_move "$ROOT/GameLogic/Mahjong/Tehai.cs"                    "$ROOT/Shared/Domain/Mahjong/Tehai/Tehai.cs"
plan_move "$ROOT/GameLogic/Mahjong/TehaiMentsu/Fuuro.cs"        "$ROOT/Shared/Domain/Mahjong/Tehai/Fuuro.cs"
plan_move "$ROOT/GameLogic/Mahjong/TehaiMentsu/FuuroAnkan.cs"   "$ROOT/Shared/Domain/Mahjong/Tehai/FuuroAnkan.cs"
plan_move "$ROOT/GameLogic/Mahjong/TehaiMentsu/FuuroChi.cs"     "$ROOT/Shared/Domain/Mahjong/Tehai/FuuroChi.cs"
plan_move "$ROOT/GameLogic/Mahjong/TehaiMentsu/FuuroKan.cs"     "$ROOT/Shared/Domain/Mahjong/Tehai/FuuroKan.cs"
plan_move "$ROOT/GameLogic/Mahjong/TehaiMentsu/FuuroPon.cs"     "$ROOT/Shared/Domain/Mahjong/Tehai/FuuroPon.cs"
plan_move "$ROOT/GameLogic/Mahjong/TehaiMentsu/Menzen.cs"       "$ROOT/Shared/Domain/Mahjong/Tehai/Menzen.cs"
# Mentsu.cs 靠近 Tehai
plan_move "$ROOT/GameLogic/Mahjong/Mentsu.cs"                   "$ROOT/Shared/Domain/Mahjong/Tehai/Mentsu.cs"

# 杂项（仍属领域）
plan_move "$ROOT/GameLogic/Mahjong/whatname/ChiPon.cs"      "$ROOT/Shared/Domain/Mahjong/ChiPon.cs"
plan_move "$ROOT/GameLogic/Mahjong/whatname/KyokuResult.cs" "$ROOT/Shared/Domain/Mahjong/KyokuResult.cs"
plan_move "$ROOT/GameLogic/Mahjong/whatname/Rankings.cs"    "$ROOT/Shared/Domain/Mahjong/Rankings.cs"

# 暂不迁 Board/BoardState/game.cs（看你是否想进 Gameflow）
# 如果你希望一起迁移，取消注释下三行：
# plan_move "$ROOT/GameLogic/Mahjong/Board.cs"      "$ROOT/Gameflow/Board.cs"
# plan_move "$ROOT/GameLogic/Mahjong/BoardState.cs" "$ROOT/Gameflow/State/BoardState.cs"
# plan_move "$ROOT/GameLogic/Mahjong/game.cs"       "$ROOT/Gameflow/game.cs"

# 5) Points（纯算法尽量下沉 Shared）
plan_move "$ROOT/GameLogic/PointSticks/DebtPointsTransferRule.cs"   "$ROOT/Shared/Domain/Points/DebtPointsTransferRule.cs"
plan_move "$ROOT/GameLogic/PointSticks/NormalPointsTransferRule.cs" "$ROOT/Shared/Domain/Points/NormalPointsTransferRule.cs"
plan_move "$ROOT/GameLogic/PointSticks/PlayerPoints.cs"             "$ROOT/Shared/Domain/Points/PlayerPoints.cs"
plan_move "$ROOT/GameLogic/PointSticks/PointStick.cs"               "$ROOT/Shared/Domain/Points/PointStick.cs"
plan_move "$ROOT/GameLogic/PointSticks/PointsTransferContext.cs"    "$ROOT/Shared/Domain/Points/PointsTransferContext.cs"
plan_move "$ROOT/GameLogic/PointSticks/SimplePriorityQueue.cs"      "$ROOT/Shared/Domain/Points/SimplePriorityQueue.cs"
# 这两个若偏流程也可留在 Gameflow；先下沉，有需要你再挪回：
plan_move "$ROOT/GameLogic/PointSticks/KyoutakuManager.cs"          "$ROOT/Shared/Domain/Points/KyoutakuManager.cs"
plan_move "$ROOT/GameLogic/PointSticks/TablePointsTransfer.cs"      "$ROOT/Shared/Domain/Points/TablePointsTransfer.cs"
plan_move "$ROOT/GameLogic/PointSticks/TablePointsTransferWithDebt.cs" "$ROOT/Shared/Domain/Points/TablePointsTransferWithDebt.cs"

# 6) 协议 / 事件
# Mjai
plan_move "$ROOT/MjaiEvents/MjaiEvent.cs" "$ROOT/Shared/Protocol/Mjai/MjaiEvent.cs"
for f in "$ROOT/MjaiEvents/allevents/"*.cs; do
  [[ -e "$f" ]] && plan_move "$f" "$ROOT/Shared/Protocol/Mjai/$(basename "$f")"
done

# Lobby & TopLevel DTO
for f in "$ROOT/Network/Messages/LobbyMessage/"*.cs; do
  [[ -e "$f" ]] && plan_move "$f" "$ROOT/Shared/Protocol/Lobby/$(basename "$f")"
done
plan_move "$ROOT/Network/Messages/MessageConstants.cs" "$ROOT/Shared/Protocol/TopLevel/MessageConstants.cs"
for f in "$ROOT/Network/Messages/TopLevelMessage/"*.cs; do
  [[ -e "$f" ]] && plan_move "$f" "$ROOT/Shared/Protocol/TopLevel/$(basename "$f")"
done

# Abstractions (接口)
plan_move "$ROOT/Network/IClientNetworkHandler.cs" "$ROOT/Shared/Abstractions/IClientNetworkHandler.cs"
plan_move "$ROOT/Network/IServerNetworkHandler.cs" "$ROOT/Shared/Abstractions/IServerNetworkHandler.cs"
plan_move "$ROOT/Interfaces/IPointsTransferRule.cs" "$ROOT/Shared/Abstractions/IPointsTransferRule.cs"

# 7) Networking 实现（Client/Server 分家）
plan_move "$ROOT/Network/ClientNetworkBridge.cs" "$ROOT/Client/Networking/ClientNetworkBridge.cs"
plan_move "$ROOT/Network/ServerNetworkBridge.cs" "$ROOT/Server/Networking/ServerNetworkBridge.cs"
plan_move "$ROOT/Network/ClientNetworkFacade.cs" "$ROOT/Client/Networking/ClientNetworkFacade.cs"
plan_move "$ROOT/Network/ServerNetworkFacade.cs" "$ROOT/Server/Networking/ServerNetworkFacade.cs"

# 8) 渲染 / 测试器
plan_move "$ROOT/TileRendering/TileAtlasDB.cs" "$ROOT/Client/Rendering/TileAtlasDB.cs"
plan_move "$ROOT/TileRendering/TileFace.cs"    "$ROOT/Client/Rendering/TileFace.cs"
plan_move "$ROOT/TileRendering/TileMesh.cs"    "$ROOT/Client/Rendering/TileMesh.cs"
plan_move "$ROOT/InGameTester/CameraFit.cs"    "$ROOT/Client/Rendering/CameraFit.cs"
plan_move "$ROOT/InGameTester/TilePlayground.cs" "$ROOT/Client/Rendering/TilePlayground.cs"

# 9) UI（保持 Client/UI，不变）
# 已在目标目录表中创建，不做移动

# 10) Utils：尽量把“纯工具”下沉 Shared；含 Unity API 的留 Client/Utils
plan_move "$ROOT/utils/ArrayUtils.cs"   "$ROOT/Shared/Utils/ArrayUtils.cs"
plan_move "$ROOT/utils/HashUtil.cs"     "$ROOT/Shared/Utils/HashUtil.cs"
plan_move "$ROOT/utils/LocalStorage.cs" "$ROOT/Client/Utils/LocalStorage.cs"
plan_move "$ROOT/utils/NetworkUtil.cs"  "$ROOT/Client/Utils/NetworkUtil.cs"

# ---------- 打印计划 ----------
echo "Planned directory creation:"
for d in $TARGETS; do
  echo "  - $d"
done
echo
echo "Planned moves:"
for pair in $MOVES; do
  src="${pair%%|*}"
  dst="${pair##*|}"
  if [[ -e "$src" ]]; then
    echo "  $src  ->  $dst"
  else
    echo "  [SKIP: not found] $src"
  fi
done

read -r "ans?确认执行这些移动吗？按回车确认，输入 q 取消： "
if [[ "$ans" == "q" ]]; then
  echo "已取消，未做任何改动。"
  exit 0
fi


# ---------- 真正执行 ----------
echo "Creating target directories..."
for d in $TARGETS; do
  [[ -d "$d" ]] || mkdir -p "$d"
done

echo "Moving files..."
for pair in $MOVES; do
  src="${pair%%|*}"
  dst="${pair##*|}"
  if [[ -e "$src" ]]; then
    safe_move "$src" "$dst"
  else
    echo "Skip (missing): $src"
  fi
done

echo "完成。建议你现在执行一次全量编译/运行测试，并逐步修复命名空间/using。"
