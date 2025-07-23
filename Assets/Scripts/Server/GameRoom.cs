using System.Collections.Generic;

public enum GameRoomState
{
    WaitingForPlayers,  // 等待玩家加入
    ReadyToStart,       // 房间已满，准备开始
    InProgress,         // 游戏进行中
    Finished            // 游戏结束
}

public class GameRoom
{
    public int GameId { get; private set; }
    public HashSet<string> Players { get; private set; }
    public HashSet<string> ReadyPlayers { get; private set; }
    public GameRoomState State { get; private set; }

    public GameRoom(int gameId)
    {
        GameId = gameId;
        Players = new HashSet<string>();
        ReadyPlayers = new HashSet<string>();
        State = GameRoomState.WaitingForPlayers;  // 默认状态为等待玩家加入
    }

    public void SetState(GameRoomState state)
    {
        State = state;
    }

    public bool IsFull() => Players.Count == 4;
}
