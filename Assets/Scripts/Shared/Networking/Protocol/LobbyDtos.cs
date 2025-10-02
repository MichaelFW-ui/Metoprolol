using System.Collections.Generic;

namespace Networking.Protocol
{
    // ------------------------------------------------------------------
    // Auth: Register / Login
    // ------------------------------------------------------------------
    public sealed class RegisterReq
    {
        public string Username { get; set; }
        public string PasswordMD5 { get; set; }
    }

    public sealed class RegisterResp
    {
        public bool Ok{ get; set; }
        public string Msg { get; set; }
    }

    public sealed class LoginReq
    {
        public string Username { get; set; }
        public string PasswordMD5 { get; set; }
    }

    public sealed class LoginResp
    {
        public bool Ok { get; set; }
        public string Msg { get; set; }
    }

    // ------------------------------------------------------------------
    // Profile: 获取玩家资料
    // ------------------------------------------------------------------
    public sealed class ProfileGetReq { }

    public sealed class PlayerProfileDto
    {
        public string PlayerId { get; set; }
        public string Nickname { get; set; }
        public string AvatarUrl { get; set; }
        public double FirstRate { get; set; }
        public double SecondRate { get; set; }
        public double ThirdRate { get; set; }
        public double ForthRate { get; set; }
    }

    // ------------------------------------------------------------------
    // Room: 创建房间
    // ------------------------------------------------------------------
    public sealed class RoomCreateReq
    {
        public string Name { get; set; }
        public string Settings { get; set; }
    }

    public sealed class RoomCreateResp
    {
        public string RoomId { get; set; }
        public string Name { get; set; }
        public string Settings { get; set; }
        public int OwnerId { get; set; }
    }

    // ------------------------------------------------------------------
    // Room: 加入房间
    // ------------------------------------------------------------------
    public sealed class RoomJoinReq
    {
        public string RoomId { get; set; }
    }

    public sealed class RoomJoinResp
    {
        public string RoomId { get; set; }
        public int Seat { get; set; }
    }

    // ------------------------------------------------------------------
    // Room: 离开房间
    // ------------------------------------------------------------------
    public sealed class RoomLeaveReq
    {
        public string RoomId { get; set; }
    }

    public sealed class RoomLeaveResp
    {
        public bool Ok { get; set; }
        public string Msg { get; set; }
    }

    // ------------------------------------------------------------------
    // Room: 房间广播事件
    // ------------------------------------------------------------------
    public sealed class RoomJoinedEvt
    {
        public string RoomId { get; set; }
        public string PlayerId { get; set; }
        public int Seat { get; set; }
    }

    // ------------------------------------------------------------------
    // Room: 准备状态（请求 / 回复）
    // ------------------------------------------------------------------
    public sealed class RoomReadyReq
    {
        public string RoomId { get; set; }
        public bool Ready { get; set; }
    }

    public sealed class RoomReadyResp
    {
        public bool Ok { get; set; }
        public string Msg { get; set; }
        public bool Ready { get; set; }
        public bool Started { get; set; }
    }

    // ------------------------------------------------------------------
    // Room: 准备状态事件
    // ------------------------------------------------------------------
    public sealed class RoomReadyEvt
    {
        public string RoomId { get; set; }
        public string PlayerId { get; set; }
        public bool Ready { get; set; }
    }

    // ------------------------------------------------------------------
    // Match: 开局事件
    // ------------------------------------------------------------------
    public sealed class GameStartedEvt
    {
        public string RoomId { get; set; }
        public string GameId { get; set; }
        public Dictionary<string, int> PlayerInGameIds { get; set; }
    }

    // ------------------------------------------------------------------
    // Misc Events
    // ------------------------------------------------------------------
    public sealed class PlayerStatusDto
    {
        public string PlayerId { get; set; }
        public bool Online { get; set; }
    }
}
