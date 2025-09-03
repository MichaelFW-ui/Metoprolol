using UnityEngine;

public class ClientLogin : MonoBehaviour
{
    private LoginUIManager loginUIManager;

    void Start()
    {
        loginUIManager = FindFirstObjectByType<LoginUIManager>();
    }

    public bool CanHandle(LobbyMessage msg)
    {
        return msg.Type == LobbyMessage.ServerToClient.OperationSuccess ||
               msg.Type == LobbyMessage.ServerToClient.OperationFailed;
    }

    public void Handle(LobbyMessage msg)
    {
        var result = (OperationResult)msg;
        if (loginUIManager != null && loginUIManager.messageText != null)
        {
            loginUIManager.messageText.text = result.Message;
        }
    }
}
