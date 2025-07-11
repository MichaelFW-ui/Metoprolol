using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public abstract class LobbyMessage
{
    [JsonProperty("type")]
    public string Type;

    public static LobbyMessage Parse(string json)
    {
        var type = JObject.Parse(json)["type"]?.ToString();

        return type switch
        {
            "login" => JsonConvert.DeserializeObject<PlayerLoginInfo>(json),
            "joined" => JsonConvert.DeserializeObject<PlayerJoinedInfo>(json),
            "ready" => JsonConvert.DeserializeObject<ReadyInfo>(json),
            _ => throw new JsonException($"Unknown lobby message type: {type}")
        };
    }
}
