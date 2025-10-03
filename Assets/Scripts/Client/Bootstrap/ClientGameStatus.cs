using Networking.Protocol;
#if !UNITY_SERVER
public class ClientGameStatus
{

    OnlinePlayer me;    // 单纯记录登录信息
    OnlinePlayer[] friendsOnline; // 其他玩家信息

    PlayerRecord meRecord; // Record是玩家信息和所有历史记录。

    PlayerProfile meProfile; // Profile是从历史记录中计算出来的一位率、铳率等数据。

    ClientGameState clientState;

    public string SelfPlayerId { get; private set; }

    public void SetSelfPlayerId(string playerId)
    {
        SelfPlayerId = playerId;
    }

}
#endif