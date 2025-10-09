#if !UNITY_SERVER
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Networking.Protocol;
public interface IMatchService
{
    /// <summary>绑定对局 UI 视图；传 null 解除绑定。</summary>
    void BindView(IInGameView view);

    /// <summary>UI 点击手牌时回调。</summary>
    void OnHandTileClicked(string code, int orderIndex);

    /// <summary>操作按钮被确认时回调。</summary>
    void OnActionButtonInvoked(ButtonType type, Tile[] tiles);

    /// <summary>服务器触发对局开始。</summary>
    void OnGameStarted(string roomId, string gameId, IReadOnlyDictionary<string, int> playerInGameIds);

    /// <summary>网络同步 Mjai 批次。</summary>
    void OnMjaiBatchReceived(MjaiBatchDto batch);

    /// <summary>掷骰请求。</summary>
    Task<(bool ok, string err)> DiceRequest(CancellationToken ct = default);
}
#endif
