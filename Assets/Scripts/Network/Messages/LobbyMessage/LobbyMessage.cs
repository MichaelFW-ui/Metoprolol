using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public abstract class LobbyMessage
{
    // 字符串常量类（替代原始字符串）
    public static class MessageTypes
    {
        public const string Login = "login";
        public const string Joined = "joined";
        public const string Ready = "ready";
        public const string Register = "register";
    }

    [JsonProperty("type")]
    public string Type { get; set; } // 保持原始字符串类型

    public static LobbyMessage Parse(string json)
    {
        var type = JObject.Parse(json)["type"]?.ToString();
        return type switch
        {
            MessageTypes.Login => JsonConvert.DeserializeObject<PlayerLoginInfo>(json),
            MessageTypes.Joined => JsonConvert.DeserializeObject<PlayerJoinedInfo>(json),
            MessageTypes.Ready => JsonConvert.DeserializeObject<PlayerReadyInfo>(json),
            MessageTypes.Register => JsonConvert.DeserializeObject<PlayerRegisterInfo>(json),
            _ => throw new JsonException($"Unknown lobby message type: {type}")
        };
    }
}