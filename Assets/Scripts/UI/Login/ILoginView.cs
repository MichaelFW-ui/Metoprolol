using System;

public interface ILoginView
{
    string Username { get; }
    string Password { get; }
    void SetMessage(string message);
    void SetLoginInteractable(bool interactable);
    void SetRegisterInteractable(bool interactable);
}
