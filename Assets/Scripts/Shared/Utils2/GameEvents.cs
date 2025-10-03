using System;
#if !UNITY_SERVER
// Lightweight app-wide event hub for client state transitions
public static class GameEvents
{
    // UI -> Core: user has logged in successfully
    public static event Action LoginSucceeded;

    // Core -> UI: game state updated
    public static event Action<ClientGameState> GameStateChanged;

    public static void RaiseLoginSucceeded()
    {
        // 将事件分发切回主线程
        MainThreadDispatcher.Post(() => LoginSucceeded?.Invoke());
    }

    public static void RaiseGameStateChanged(ClientGameState state)
    {
        // 将事件分发切回主线程
        MainThreadDispatcher.Post(() => GameStateChanged?.Invoke(state));
    }
}
#endif