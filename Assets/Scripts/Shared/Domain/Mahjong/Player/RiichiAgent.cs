using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Random = System.Random;

public class RiichiAgent
{
    private readonly System.Random _random;
    public PlayerState _playerState;
    private readonly byte _agentPlayerId;

    public RiichiAgent(byte agentPlayerId = 0)
    {
        _random = new Random();
        _agentPlayerId = agentPlayerId;
        _playerState = new PlayerState(agentPlayerId);
    }

    public MjaiEvent DecideAction(MjaiEvent mjaiEvent)
    {
        
        // 更新PlayerState
        _playerState.Update(mjaiEvent);

        // 检查是否能和牌
        if (_playerState.lastCans.canTsumoAgari)
        {
            return CreateTsumoAgariEvent();
        }
        if (_playerState.lastCans.canRonAgari)
        {
            return CreateRonAgariEvent(mjaiEvent);
        }

        // 检查是否能立直
        if (_playerState.lastCans.canRiichi)
        {
            return CreateReachEvent();
        }

        // 检查是否在lastCans范围内能碰白发中
        if (CanPonWhiteDragon())
        {
            return CreatePonEvent(mjaiEvent);
        }

        // 如果能打牌，根据nextshantendiscard随机打出进向听的牌
        if (_playerState.lastCans.canDiscard)
        {
            return CreateDiscardEvent();
        }

        // 其他情况返回NoneEvent
        return new NoneEvent();
    }

    private bool CanPonWhiteDragon()
    {
        if (!_playerState.lastCans.canPon || _playerState.lastKawaTile == null)
            return false;

        // 白发中分别是：5z(白), 6z(发), 7z(中)
        return _playerState.lastKawaTile.ToString() == "5z" ||
               _playerState.lastKawaTile.ToString() == "6z" ||
               _playerState.lastKawaTile.ToString() == "7z";
    }

    private MjaiEvent CreateTsumoAgariEvent()
    {
        // 自摸和牌，计算点数
        var points = _playerState.GetAgariPoints(false, new List<Tile>(), out var yakuResult);

        // 构建deltas数组
        var deltas = new int[4];
        if (_playerState.relOya == 0) // 如果是亲家
        {
            // 亲家自摸：子家各支付点数
            for (int i = 1; i < 4; i++)
            {
                deltas[i] = -points.TsumoKo;
                deltas[0] += points.TsumoKo;
            }
        }
        else // 如果是子家
        {
            // 子家自摸：亲家支付较多，其他子家支付较少
            deltas[0] = points.TsumoOya;
            deltas[_playerState.relOya] = -points.TsumoOya;
            for (int i = 1; i < 4; i++)
            {
                if (i != _playerState.relOya)
                {
                    deltas[i] = -points.TsumoKo;
                }
            }
        }

        _playerState.GetTehaiAndFuuroOverview(out string tehaiStr, out string fuuroStr);

        return new HoraEvent
        {
            actor = _playerState.playerId,
            target = _playerState.playerId,
            deltas = deltas,
            ura_markers = new List<string>(), // 里宝牌通常在立直后才会有
            yaku = AgariYakuAndDoraResultCompressed.Compress(yakuResult),
            tehai = tehaiStr,
            fuuro = fuuroStr,
            winningTile = _playerState.lastSelfTsumo?.ToString() ?? ""
        };
    }

    private MjaiEvent CreateRonAgariEvent(MjaiEvent triggerEvent)
    {
        // 荣和，计算点数
        var points = _playerState.GetAgariPoints(true, new List<Tile>(), out var yakuResult);

        // 构建deltas数组
        var deltas = new int[4];
        byte targetPlayer = triggerEvent.Actor() ?? 0;
        int targetRel = _playerState.Rel(targetPlayer);

        // 荣和：放铳的玩家支付全部点数
        deltas[targetRel] = -points.Ron;
        deltas[0] = points.Ron;

        _playerState.GetTehaiAndFuuroOverview(out string tehaiStr, out string fuuroStr);

        return new HoraEvent
        {
            actor = _playerState.playerId,
            target = targetPlayer,
            deltas = deltas,
            ura_markers = new List<string>(), // 里宝牌通常在立直后才会有
            yaku = AgariYakuAndDoraResultCompressed.Compress(yakuResult),
            tehai = tehaiStr,
            fuuro = fuuroStr,
            winningTile = _playerState.lastKawaTile?.ToString() ?? ""
        };
    }

    private MjaiEvent CreateReachEvent()
    {
        return new ReachEvent
        {
            actor = _playerState.playerId
        };
    }

    private MjaiEvent CreatePonEvent(MjaiEvent triggerEvent)
    {
        if (_playerState.lastKawaTile == null)
            return new NoneEvent();

        // target是打出那张牌的玩家
        byte targetPlayer = triggerEvent.Actor() ?? 0;
        string pai = _playerState.lastKawaTile.ToString();

        // 构建consumed列表（从手牌中找出两张相同的牌）
        var consumed = new List<string>();
        for (int i = 0; i < 2; i++)
        {
            consumed.Add(pai);
        }

        return new PonEvent
        {
            actor = _playerState.playerId,
            target = targetPlayer,
            pai = pai,
            consumed = consumed
        };
    }

    private MjaiEvent CreateDiscardEvent()
    {
        if (_playerState.riichiAccepted[0] && _playerState.lastSelfTsumo != null)
        {
            return new DahaiEvent
            {
                actor = _playerState.playerId,
                pai = _playerState.lastSelfTsumo.ToString(),
                tsumogiri = true
            };
        }

        // 获取所有进向听的牌
        var nextShantenTiles = new List<Tile>();
        var tehaiCounts = _playerState.tehai.To34Counts();

        for (int i = 0; i < 34; i++)
        {
            if (_playerState.nextShantenDiscards[i] && tehaiCounts[i] > 0)
            {
                nextShantenTiles.Add(Tile.From34Index(i));
            }
        }

        Tile tileToDiscard;

        if (nextShantenTiles.Count > 0)
        {
            // 随机选择一张进向听的牌打出
            tileToDiscard = nextShantenTiles[_random.Next(nextShantenTiles.Count)];
        }
        else
        {
            // 如果没有进向听的牌，随机选择一张手牌打出
            var allTiles = _playerState.tehai.GetTiles().ToList();
            tileToDiscard = allTiles[_random.Next(allTiles.Count)];
        }

        var resolvedTile = ResolveActualTileToDiscard(tileToDiscard);
        bool tsumogiri = resolvedTile != null && resolvedTile.Equals(_playerState.lastSelfTsumo);

        return new DahaiEvent
        {
            actor = _playerState.playerId,
            pai = (resolvedTile ?? tileToDiscard).ToString(),
            tsumogiri = tsumogiri
        };
    }

    private Tile ResolveActualTileToDiscard(Tile candidate)
    {
        var baseCode = candidate.Deaka().ToString();
        var matching = _playerState.tehai.GetCertainTileListIncludingAka(baseCode);
        var normal = matching.FirstOrDefault(t => !t.IsAka());
        return normal ?? matching[0];
    }
}
