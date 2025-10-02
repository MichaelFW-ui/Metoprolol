using System;
using System.Collections.Generic;

public interface ILobbyView
{
    event Action ReadyButtonClicked;
    event Action LeaveButtonClicked;
    event Action CreateRoomClicked;
    event Action<string> JoinRoomRequested;

    void RenderPlayers(IReadOnlyList<LobbyPlayerInfo> players);
    void SetReadyState(bool isReady);
    void ShowMessage(string message);
}
