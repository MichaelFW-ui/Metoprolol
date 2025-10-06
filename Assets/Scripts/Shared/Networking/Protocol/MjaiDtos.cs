using System.Collections.Generic;

namespace Networking.Protocol
{
    /// <summary>
    /// 要求From和To是双边包含的。
    /// </summary>
    public sealed class MjaiBatchDto
    {
        public string RoomId { get; set; }
        public long FromSeq { get; set; }
        public long ToSeq { get; set; }
        public List<string> JsonEvents { get; set; }
    }

    public sealed class MjaiSyncReq
    {
        public string RoomId { get; set; }
        public long FromSeq { get; set; }
    }

    public sealed class MjaiActionReq
    {
        public string RoomId { get; set; }
        public long ExpectedSeq { get; set; }
        public string ActionJson { get; set; }
    }
}
