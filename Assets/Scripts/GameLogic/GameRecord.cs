using System;
using System.Collections.Generic;

public class GameRecord
{
    public string GameId { get; set; } // 游戏ID
    public Dictionary<string, string> PlayerIdToNickname { get; set; } // 玩家ID和昵称的映射
    public List<RoundRecord> Rounds { get; set; } // 该游戏的所有回合记录

    public GameRecord(string gameId, Dictionary<string, string> playerIdToNickname)
    {
        GameId = gameId;
        PlayerIdToNickname = playerIdToNickname;
        Rounds = new List<RoundRecord>();
    }
    // 添加一个回合
    public void AddRound(RoundRecord roundRecord)
    {
        Rounds.Add(roundRecord);
    }

    public void AddLog(MjaiEvent ev)
    {

        // 如果是 StartGame 或 StartKyoku，则创建一个新回合
        if (ev.Type == MjaiEvent.EventTypes.StartGame || ev.Type == MjaiEvent.EventTypes.StartKyoku)
        {
            var roundRecord = new RoundRecord(Rounds.Count + 1, (StartKyokuEvent)ev);
            this.AddRound(roundRecord);  // 将新回合添加到游戏记录中
        }
        else
        {
            // 如果当前已有回合，则添加到最新的回合
            if (Rounds.Count > 0)
            {
                Rounds[^1].AddAction(ev);
            }
            else
            {
                throw new InvalidOperationException("No round exists to add the action.");
            }
        }
    }

    // 添加事件日志
    public void AddLog(string json)
    {
        // 解析事件
        MjaiEvent mjaiEvent = MjaiEvent.Parse(json);
        AddLog(mjaiEvent);

    }
}



public class RoundRecord
{
    public int RoundNumber { get; set; } // 回合号
    public StartKyokuEvent StartEvent { get; set; } // 回合开始事件
    public List<MjaiEvent> Actions { get; set; } // 该回合的所有操作

    public RoundRecord(int roundNumber, StartKyokuEvent startEvent)
    {
        RoundNumber = roundNumber;
        StartEvent = startEvent;
        Actions = new List<MjaiEvent>();
    }

    // 添加操作
    public void AddAction(MjaiEvent mjaiEvent)
    {
        Actions.Add(mjaiEvent);
    }
}
