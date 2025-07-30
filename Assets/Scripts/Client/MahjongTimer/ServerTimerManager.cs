using System;
using System.Collections.Generic;

public class ServerTimerManager
{
    // 每个房间配置自己的 X（固定秒） 和 Y（长考秒）
    private readonly Dictionary<int, (float xTime, float yTime)> roomTimeSettings = new();

    // 每个房间存储该房间内的 playerId → PlayerTimer
    private readonly Dictionary<int, Dictionary<int, PlayerTimer>> timers = new();

    // 添加房间（必须在添加玩家之前）
    public void AddRoom(int roomId, float xTime, float yTime)
    {
        if (!roomTimeSettings.ContainsKey(roomId))
        {
            roomTimeSettings[roomId] = (xTime, yTime);
            timers[roomId] = new Dictionary<int, PlayerTimer>();
        }
    }

    // 添加某个房间中的某个玩家的计时器
    public void AddPlayer(int roomId, int playerId)
    {
        if (!roomTimeSettings.TryGetValue(roomId, out var config))
            throw new Exception($"Room {roomId} not configured. Call AddRoom first.");

        if (!timers.ContainsKey(roomId))
            timers[roomId] = new Dictionary<int, PlayerTimer>();

        if (!timers[roomId].ContainsKey(playerId))
        {
            var timer = new PlayerTimer();
            timer.Configure(config.xTime, config.yTime);
            timers[roomId][playerId] = timer;
        }
    }

    // 删除某个房间中的某个玩家的计时器
    public void RemovePlayer(int roomId, int playerId)
    {
        if (timers.ContainsKey(roomId))
        {
            timers[roomId].Remove(playerId);
            if (timers[roomId].Count == 0)
            {
                timers.Remove(roomId);
                roomTimeSettings.Remove(roomId);
            }
        }
    }

    // 删除整个房间（包括所有玩家）
    public void RemoveRoom(int roomId)
    {
        timers.Remove(roomId);
        roomTimeSettings.Remove(roomId);
    }

    // 重置某个房间所有玩家的长考时间
    public void ResetRoom(int roomId)
    {
        if (!roomTimeSettings.TryGetValue(roomId, out var config)) return;
        if (!timers.TryGetValue(roomId, out var playerMap)) return;

        foreach (var timer in playerMap.Values)
        {
            timer.ResetLongTime(config.yTime);
        }
    }

    // 启动某个玩家的计时器
    public void Start(int roomId, int playerId)
    {
        if (timers.TryGetValue(roomId, out var playerMap) &&
            playerMap.TryGetValue(playerId, out var timer) &&
            roomTimeSettings.TryGetValue(roomId, out var config))
        {
            timer.Start(config.xTime);
        }
    }

    // 停止某个玩家的计时器
    public void Stop(int roomId, int playerId)
    {
        if (timers.TryGetValue(roomId, out var playerMap) &&
            playerMap.TryGetValue(playerId, out var timer))
        {
            timer.Stop();
        }
    }

    // 是否超时
    public bool IsTimeout(int roomId, int playerId)
    {
        return timers.TryGetValue(roomId, out var playerMap)
            && playerMap.TryGetValue(playerId, out var timer)
            && timer.IsTimeout();
    }

    // Tick 所有计时器（服务端每帧调用）
    public void Tick(float currentTime)
    {
        foreach (var playerMap in timers.Values)
        {
            foreach (var timer in playerMap.Values)
            {
                timer.Tick(currentTime);
            }
        }
    }

}
