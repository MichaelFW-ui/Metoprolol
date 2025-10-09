#if !UNITY_SERVER
public interface IInGameView
{
    void AttachMatchService(IMatchService service);
    void ShowTileSelection(string code, int orderIndex);
    void ShowGameStarted(string roomId, string gameId);
}
#endif
