using System.Collections.Generic;

namespace Networking.Protocol
{
    // 单条事件（可选：作为批内元素的结构体；当前批使用字符串列表以兼容）
    public sealed class MjaiEventDto
    {
        public long Seq { get; set; }
        public string Json { get; set; }
        public long Ts { get; set; }
    }

    // 服务器下行：批量事件（包含起止序号）
    public sealed class MjaiBatchDto
    {
        public string RoomId { get; set; }
        public long FromSeq { get; set; }
        public long ToSeq { get; set; }
        public List<string> JsonEvents { get; set; }
    }

    // 客户端上行：确认已应用到 LastSeq
    public sealed class MjaiAckReq
    {
        public string RoomId { get; set; }
        public long LastSeq { get; set; }
    }

    // 客户端上行：从 FromSeq（含）之后请求增量
    public sealed class MjaiSyncReq
    {
        public string RoomId { get; set; }
        public long FromSeq { get; set; }
    }

    // 客户端上行：玩家动作（必须携带期望序号）
    public sealed class MjaiActionReq
    {
        public string RoomId { get; set; }
        public long ExpectedSeq { get; set; }
        public string ActionJson { get; set; }
    }

    public sealed class MjaiActionResp
    {
        public bool Ok { get; set; }
        public string Msg { get; set; }
        public long NewSeq { get; set; }
    }
}

