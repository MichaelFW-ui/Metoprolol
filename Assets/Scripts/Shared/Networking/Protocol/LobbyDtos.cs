namespace Networking.Protocol
{
    // Auth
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

    // Profile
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

    // Room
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

    public sealed class RoomJoinReq
    {
        public string RoomId { get; set; }
    }

    public sealed class RoomJoinResp
    {
        public string RoomId { get; set; }
        public int Seat { get; set; }
    }

    public sealed class RoomLeaveReq
    {
        public string RoomId { get; set; }
    }

    public sealed class RoomLeaveResp
    {
        public bool Ok { get; set; }
        public string Msg { get; set; }
    }

    public sealed class RoomJoinedEvt
    {
        public string RoomId { get; set; }
        public string PlayerId { get; set; }
        public int Seat { get; set; }
    }

    // Events
    public sealed class PlayerStatusDto
    {
        public string PlayerId { get; set; }
        public bool Online { get; set; }
    }
}
