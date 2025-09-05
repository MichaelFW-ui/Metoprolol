using System;
using UnityEngine;
// using Utils;
// using GamePlay.Client.Model;

using System.Threading;
using System.Threading.Tasks;
using Networking.Protocol;
public class PlayerLobbyState
{
    public string PlayerId { get; private set; }
    public string Nickname { get; private set; }
    public string AvatarId { get; private set; }
    public string IPAddress { get; private set; }

    public string PasswordInput { get; set; } = "123456"; // 测试默认密码

    public void Initialize()
    {
        PlayerId = LocalStorage.GetOrCreate("player_id", () => Guid.NewGuid().ToString());
        Nickname = LocalStorage.GetOrCreate("nickname", () => $"玩家{UnityEngine.Random.Range(1000, 9999)}");
        AvatarId = LocalStorage.GetOrCreate("avatar_id", () => $"avatar_{UnityEngine.Random.Range(1, 5)}");

        IPAddress = NetworkUtil.GetLocalIPAddress(); // 可通过 System.Net 实现
        Debug.Log($"[Lobby] 初始化玩家: {PlayerId}, 昵称: {Nickname}, IP: {IPAddress}");

        // MainThreadDispatcher.Post(async () =>
        // {
        //     try
        //     {
        //         // await SendLoginToServer();
        //     }
        //     catch (Exception ex)
        //     {
        //         Debug.LogException(ex);
        //     }
        // });
    }
    // private async Task SendLoginToServer()
    // {
        // var api = ClientNetworkFacade.Instance.Api;
        // var req = new LoginReq { Account = PlayerId, Password = PasswordInput };
        // await api.RequestAsync<LoginReq, PlayerProfileDto>(RoutesDefs.Lobby.Login, req, TimeSpan.FromSeconds(5), CancellationToken.None);
    // }

}
