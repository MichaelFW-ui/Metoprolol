using System;
using Newtonsoft.Json;

namespace Networking.Protocol
{
    public enum MsgType
    {
        Request,
        Response,
        Event
    }

    public sealed class ErrObj
    {
        [JsonProperty("code")]
        public string Code { get; set; } = string.Empty;

        [JsonProperty("msg")]
        public string Msg { get; set; } = string.Empty;
    }

    public sealed class Envelope
    {
        [JsonProperty("ver")]
        public int Ver { get; set; } = 1;

        [JsonProperty("type")]
        public MsgType Type { get; set; }
            = MsgType.Request;

        [JsonProperty("route")]
        public string Route { get; set; } = string.Empty;

        [JsonProperty("requestId")]
        public string RequestId { get; set; } = string.Empty;

        [JsonProperty("ts")]
        public long Ts { get; set; }
            = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        [JsonProperty("ok")]
        public bool? Ok { get; set; }
            = null;

        [JsonProperty("err")]
        public ErrObj Err { get; set; }
            = null;

        [JsonProperty("payload")]
        public object Payload { get; set; }
            = null!;
    }
}

